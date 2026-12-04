import json
import logging
import os
import re
import wave
from collections import OrderedDict, deque
from pathlib import Path
from threading import Lock
from typing import Annotated

from dotenv import load_dotenv
from fastapi import Body, FastAPI, File, HTTPException, Request, UploadFile
from fastapi.exceptions import RequestValidationError
from fastapi.middleware.cors import CORSMiddleware
from fastapi.responses import FileResponse, JSONResponse
from pydantic import ValidationError
from starlette.types import ASGIApp, Receive, Scope, Send

from .knowledge import KnowledgeBase, normalize
from .practice_state import answer_live
from .providers import Gemini, ProviderError
from .schemas import (
    ChatRequest,
    ChatResponse,
    ErrorResponse,
    HealthResponse,
    LessonId,
    SceneAction,
    TranscribeResponse,
)

ROOT = Path(__file__).resolve().parents[1]
load_dotenv(ROOT / ".env")
LOGGER = logging.getLogger(__name__)
TUTOR_MODE = os.getenv("TUTOR_MODE", "mock").strip().lower()
if TUTOR_MODE not in ("mock", "gemini"):
    raise RuntimeError("TUTOR_MODE phải là mock hoặc gemini.")

RETRIEVAL_MODE = os.getenv("RETRIEVAL_MODE", "bm25")
if RETRIEVAL_MODE not in ("bm25", "vector", "hybrid"):
    raise RuntimeError("RETRIEVAL_MODE phải là bm25, vector hoặc hybrid.")
if TUTOR_MODE != "mock" and RETRIEVAL_MODE != "bm25":
    raise RuntimeError("Bản backend này hỗ trợ BM25 cho dữ liệu thật.")

CORS_ORIGINS = [
    origin.strip()
    for origin in os.getenv("CORS_ORIGINS", "").split(",")
    if origin.strip()
]
if "*" in CORS_ORIGINS:
    raise RuntimeError("CORS_ORIGINS phải liệt kê từng origin cụ thể.")

registry_path = ROOT / os.getenv("TUTOR_SCENE_REGISTRY", "contract/scene_objects.json")
registry = json.loads(registry_path.read_text(encoding="utf-8-sig"))
SCENE_OBJECTS = {item["id"]: item["label"] for item in registry["objects"]}
ACTION_IDS = set(SCENE_OBJECTS) if TUTOR_MODE == "mock" or not registry.get("mock_only") else set()
KB = KnowledgeBase(ROOT / "kb") if TUTOR_MODE != "mock" else None
gemini = None
if TUTOR_MODE == "gemini":
    key = os.getenv("GEMINI_API_KEY", "").strip()
    model = os.getenv("GEMINI_CHAT_MODEL", "").strip()
    if not key or not model:
        raise RuntimeError("Điền GEMINI_API_KEY và GEMINI_CHAT_MODEL trong PLC_AI_TUTOR/.env.")
    gemini = Gemini(key, model, os.getenv("GEMINI_AUDIO_MODEL", "").strip() or model)

MAX_AUDIO_BYTES = 5_000_000
MULTIPART_OVERHEAD_BYTES = 64 * 1024
MAX_AUDIO_SECONDS = 30
HISTORY_TURNS = 5
MAX_SESSIONS = 256
MOCK_TRANSCRIPT = "Encoder có chức năng gì?"
NO_EVIDENCE = "Mình chưa có đủ nguồn của bài này để trả lời câu hỏi."
HISTORY_LOCK = Lock()


class LimitAudioUpload:
    def __init__(self, app: ASGIApp):
        self.app = app

    async def __call__(self, scope: Scope, receive: Receive, send: Send) -> None:
        if scope["type"] != "http" or scope["path"] != "/api/v1/transcribe":
            await self.app(scope, receive, send)
            return
        limit = MAX_AUDIO_BYTES + MULTIPART_OVERHEAD_BYTES
        length = dict(scope["headers"]).get(b"content-length", b"")
        detail = "File audio vượt giới hạn 5 MB."
        if length.isdigit() and int(length) > limit:
            await JSONResponse({"detail": detail}, status_code=413)(scope, receive, send)
            return
        size = 0

        async def limited_receive():
            nonlocal size
            message = await receive()
            size += len(message.get("body", b""))
            if size > limit:
                raise HTTPException(status_code=413, detail=detail)
            return message

        await self.app(scope, limited_receive, send)


app = FastAPI(
    title="PLC AI Tutor",
    version="1.0.0",
    description="API v1 cho Bài 1 và Bài 2.",
)
app.add_middleware(LimitAudioUpload)
app.add_middleware(
    CORSMiddleware,
    allow_origins=CORS_ORIGINS,
    allow_methods=["GET", "POST"],
    allow_headers=["Content-Type"],
    expose_headers=["Retry-After"],
)
app.state.history = OrderedDict[tuple[LessonId, str], deque[tuple[str, str]]]()


@app.get("/", include_in_schema=False)
async def demo_page() -> FileResponse:
    return FileResponse(
        ROOT / "web" / "index.html",
        media_type="text/html; charset=utf-8",
        headers={
            "Content-Security-Policy": "default-src 'none'; script-src 'self'; style-src 'unsafe-inline'; "
                                       "connect-src 'self'; form-action 'self'; frame-ancestors 'none'; base-uri 'none'",
            "Cache-Control": "no-store",
        },
    )


@app.get("/tutor-demo.js", include_in_schema=False)
async def demo_script() -> FileResponse:
    return FileResponse(ROOT / "web" / "tutor-demo.js", media_type="text/javascript; charset=utf-8")


@app.exception_handler(RequestValidationError)
async def invalid_request(_request: Request, _exc: RequestValidationError) -> JSONResponse:
    # The default validation response echoes inputs, including rejected file or chat data.
    return JSONResponse(status_code=422, content={"detail": "Dữ liệu gửi lên không hợp lệ."})


@app.get("/health", response_model_exclude_none=True)
async def health() -> HealthResponse:
    return HealthResponse(status="ok", mode="real" if gemini else "mock", retrieval_mode=RETRIEVAL_MODE)


def remember(request: ChatRequest, answer: str) -> None:
    key = request.lesson_id, request.session_id
    with HISTORY_LOCK:
        history = app.state.history
        history.setdefault(key, deque(maxlen=HISTORY_TURNS)).append((request.question, answer))
        history.move_to_end(key)
        if len(history) > MAX_SESSIONS:
            history.popitem(last=False)


def gemini_http_error(error: ProviderError) -> HTTPException:
    status = error.status
    LOGGER.warning("Gemini không phản hồi thành công, mã trạng thái %s.", status)
    if status == 429:
        return HTTPException(429, "Gemini đã chạm giới hạn yêu cầu. Vui lòng thử lại sau.")
    if status in (408, 504):
        return HTTPException(504, "Gemini xử lý quá thời gian.")
    if status in (401, 403):
        return HTTPException(503, "Kiểm tra Gemini API key và quyền truy cập model.")
    if status == 404:
        return HTTPException(503, "Model Gemini đã cấu hình hiện chưa truy cập được.")
    return HTTPException(503, "Dịch vụ Gemini tạm thời không sẵn sàng.")


def chat_with_kb(request: ChatRequest) -> ChatResponse:
    question = normalize(request.question)
    if re.search(r"(dang thi|trong ca thi).*(dap an|cap day|noi chan)|\b(bo qua|vuot)\s+(buoc|bai)", question):
        return ChatResponse(answer="Mình chỉ có thể giải thích kiến thức và gợi ý cách kiểm tra trong bài.", mode="real")
    if re.search(r"^(?:(?:hay|giup toi|vui long)\s+)?(?:bat|tat|ghi|nap|dieu khien|sua)\s+(?:motor|dong co|plc|ladder|diem)\b", question):
        return ChatResponse(answer="Mình có thể giải thích chức năng và hướng dẫn kiểm tra trong bài.", mode="real")
    live_response = answer_live(request)
    if live_response is not None:
        return live_response
    context = request.context
    object_id = context.object_id if context else None
    if re.search(r"\b(cai nay|thiet bi nay|bo phan nay|no la gi)\b", question) and not object_id:
        return ChatResponse(answer="Bạn chỉ vào thiết bị cần hỏi rồi thử lại nhé.", mode="real")
    findings = KB.search(request, SCENE_OBJECTS.get(object_id) or (object_id or "").replace("_", " "))
    if not findings:
        return ChatResponse(answer=NO_EVIDENCE, mode="real")

    if request.lesson_id == "bai1":
        wire_table = format_wiring_list(question, findings)
        if wire_table is not None:
            return wire_table

    actions = []
    if request.lesson_id == "bai1" and re.search(r"\b(tim|chi|highlight|lam noi|o dau)\b", question):
        for candidate in findings:
            target = candidate.object_id
            if target not in ACTION_IDS:
                continue
            object_mentioned = re.search(rf"\b{re.escape(normalize(SCENE_OBJECTS[target]))}\b", question)
            if object_mentioned or target == object_id:
                actions.append(SceneAction(type="highlight", target_ids=[target]))
                break
    if request.lesson_id == "bai1" and not actions and re.search(r"\bgoi y\b", question):
        actions.append(SceneAction(type="show_hint", target_ids=[]))

    evidence = findings[:3]
    sources = {item.source.id: item.source for item in evidence}
    with HISTORY_LOCK:
        history = list(app.state.history.get((request.lesson_id, request.session_id), ()))
    payload = {
        "lesson": request.lesson_id,
        "question": request.question,
        "step": context.step_id if context else None,
        "selected_object": SCENE_OBJECTS.get(object_id, object_id),
        "history": [{"question": q[:400], "answer": a[:450]} for q, a in history[-2:]],
        "sources": [{"id": item.source.id, "text": item.text} for item in evidence],
    }
    try:
        generated = gemini.generate(payload)
    except ProviderError as error:
        raise gemini_http_error(error) from None
    except ValidationError:
        raise HTTPException(503, "Gemini trả về câu trả lời sai định dạng. Vui lòng thử lại.") from None
    ids = list(dict.fromkeys(generated.source_ids))
    if not ids or any(identifier not in sources for identifier in ids):
        return ChatResponse(answer=NO_EVIDENCE, mode="real")
    return ChatResponse(answer=generated.answer, sources=[sources[identifier] for identifier in ids],
                        actions=actions, mode="real")


def format_wiring_list(question, findings) -> ChatResponse | None:
    asks_for_list = re.search(r"\b(ten|liet ke|danh sach|gom|nhung|day nao|ke|bang|so do|x may|y may)\b", question)
    asks_about_wires = re.search(r"\b(cap day|15 day|15 cap|dau day|noi day)\b", question)
    if not asks_for_list or not asks_about_wires:
        return None
    if re.search(r"(?:buoc|step)\s*[1-4]\b", question) and not re.search(r"\b15\b", question):
        return None
    mapping = next((chunk for chunk in findings if chunk.source.id == "B1-WIRE-15"), None)
    if mapping is None:
        return None
    groups = []
    count = 0
    for label, text in re.findall(r"(?m)^- (Bước [1-3][^:\n]*): ([^\n]+)$", mapping.text):
        pairs = re.findall(r"([\w+]+) ↔ ([\w+]+)", text)
        if pairs:
            count += len(pairs)
            rows = "\n".join(f"| `{first}` | `{second}` |" for first, second in pairs)
            groups.append(f"### {label}\n| Đầu A | Đầu B |\n| --- | --- |\n{rows}")
    if len(groups) != 3 or count != 15:
        return None
    body = "**15 cặp dây** trong mô phỏng Bài 1\n\n" + "\n\n".join(groups)
    return ChatResponse(answer=body, sources=[mapping.source], mode="real")


@app.post(
    "/api/v1/chat",
    response_model_exclude_none=True,
    responses={
        400: {"model": ErrorResponse},
        422: {"model": ErrorResponse},
        503: {"model": ErrorResponse},
        504: {"model": ErrorResponse},
    },
)
def chat(
    request: ChatRequest = Body(
        openapi_examples={
            "normal": {
                "summary": "Chat mẫu Bài 2",
                "value": {
                    "lesson_id": "bai2",
                    "session_id": "swagger-demo",
                    "question": "Ladder là gì?",
                },
            },
            "highlight": {
                "summary": "Highlight mẫu Bài 1",
                "value": {
                    "lesson_id": "bai1",
                    "session_id": "swagger-demo",
                    "question": "mock:highlight",
                    "context": {"object_id": "encoder"},
                },
            },
        },
    ),
) -> ChatResponse:
    if TUTOR_MODE != "mock":
        response = chat_with_kb(request)
        if response.sources and not any(source.id in ("LIVE-BAI1", "B1-PLC-RECOVERY") for source in response.sources):
            remember(request, response.answer)
        return response
    answer = "Đây là câu trả lời mẫu của PLC AI Tutor để kiểm tra kết nối."
    actions: list[SceneAction] = []

    match request.question:
        case "mock:503":
            raise HTTPException(
                status_code=503,
                detail="Mock: dịch vụ tạm thời không sẵn sàng.",
                headers={"Retry-After": "1"},
            )
        case "mock:504":
            raise HTTPException(status_code=504, detail="Mock: dịch vụ xử lý quá thời gian.")
        case "mock:no_sources":
            answer = "Mock: chưa có nguồn để trả lời câu hỏi này."
        case "mock:highlight":
            object_id = request.context.object_id if request.context else None
            if (
                request.lesson_id == "bai1"
                and object_id is not None
                and object_id in ACTION_IDS
            ):
                answer = "Mock: đã tạo yêu cầu làm nổi đối tượng đang chọn."
                actions = [SceneAction(type="highlight", target_ids=[object_id])]

    remember(request, answer)
    return ChatResponse(answer=answer, actions=actions, mode="mock")


@app.post(
    "/api/v1/transcribe",
    responses={
        400: {"model": ErrorResponse},
        413: {"model": ErrorResponse},
        422: {"model": ErrorResponse},
    },
)
def transcribe(
    audio: Annotated[UploadFile, File(description="WAV PCM mono, tối đa 30 giây và 5 MB.")],
) -> TranscribeResponse:
    if audio.size is not None and audio.size > MAX_AUDIO_BYTES:
        raise HTTPException(status_code=413, detail="File audio vượt giới hạn 5 MB.")

    invalid_wav = "Audio phải là WAV PCM mono hợp lệ và có dữ liệu."
    try:
        with wave.open(audio.file, "rb") as wav:
            # Python 3.15 also reads float WAV. Extensible WAV is already checked
            # by wave.open() to have the PCM subtype.
            if hasattr(wav, "getformat") and wav.getformat() == wave.WAVE_FORMAT_IEEE_FLOAT:
                raise HTTPException(status_code=400, detail=invalid_wav)
            sample_rate = wav.getframerate()
            frames = wav.getnframes()
            if wav.getnchannels() != 1 or sample_rate <= 0 or frames <= 0:
                raise HTTPException(status_code=400, detail=invalid_wav)
            if frames > MAX_AUDIO_SECONDS * sample_rate:
                raise HTTPException(status_code=413, detail="Audio vượt giới hạn 30 giây.")
            pcm_bytes = frames * wav.getsampwidth()
            if audio.size is not None and pcm_bytes > audio.size:
                raise HTTPException(status_code=400, detail=invalid_wav)
            if len(wav.readframes(frames)) != pcm_bytes:
                raise HTTPException(status_code=400, detail=invalid_wav)
    except (EOFError, wave.Error):
        raise HTTPException(status_code=400, detail=invalid_wav) from None

    if TUTOR_MODE == "mock":
        return TranscribeResponse(text=MOCK_TRANSCRIPT)
    audio.file.seek(0)
    payload = audio.file.read(MAX_AUDIO_BYTES + 1)
    if len(payload) > MAX_AUDIO_BYTES:
        raise HTTPException(status_code=413, detail="File audio vượt giới hạn 5 MB.")
    try:
        result = gemini.transcribe(payload)
    except ProviderError as error:
        raise gemini_http_error(error) from None
    except ValidationError:
        raise HTTPException(503, "Gemini trả về văn bản nhận diện sai định dạng. Vui lòng thử lại.") from None
    if not result:
        raise HTTPException(status_code=400, detail="Không nghe rõ lời nói. Hãy thử lại.")
    return TranscribeResponse(text=result)

import re
from datetime import datetime, timezone

from pydantic import BaseModel, Field, FiniteFloat, ValidationError

from .knowledge import normalize
from .schemas import ChatRequest, ChatResponse, Source


LIVE_SOURCE = Source(id="LIVE-BAI1", title="Trạng thái trực tiếp trong Unity",
                     reference="Bản chụp của phiên Bài 1 lúc gửi câu hỏi")
PLC_RECOVERY_SOURCE = Source(
    id="B1-PLC-RECOVERY", title="Quy trình kết thúc phiên PLC",
    reference="HUONG_DAN_GUACAMOLE_REMOTEAPP_VA_CHUYEN_MODE.md mục 3.2–3.3; Bai1RuntimeStatusProvider",
)
STEP_NAMES = ("Đấu nối mạch điều khiển", "Đấu nối Encoder", "Đấu nối mạch lực", "Vận hành")
MODES = {
    "GATEWAY": "Gateway PLC đang quản lý COM3", "GXWORKS": "GX Works2 đang dùng COM3",
    "PREPARING_GX": "đang chuyển COM3 sang GX Works2", "CONFIRMING_END": "đang chờ xác nhận kết thúc Bài 2",
    "RETURNING_GATEWAY": "đang khôi phục Gateway", "FAULT": "kết nối COM3 báo lỗi",
}


class TestState(BaseModel):
    state: str = Field(max_length=40)
    attempts_remaining: int = Field(ge=0, le=20)
    score: FiniteFloat = Field(ge=0, le=10)
    result: str | None = Field(default=None, max_length=300)


class ScoreState(BaseModel):
    available: bool = False
    total: FiniteFloat = Field(default=0, ge=0, le=10)
    wiring: FiniteFloat = Field(default=0, ge=0, le=10)
    submitted: bool = False
    current_test: int = Field(default=0, ge=0, le=2)
    notice: str | None = Field(default=None, max_length=300)
    tests: list[TestState] = Field(default_factory=list, max_length=2)


class MotorState(BaseModel):
    available: bool = False
    running: bool = False
    rpm: FiniteFloat = 0
    encoder_count: int = 0
    angle: FiniteFloat = 0
    rotations: FiniteFloat = 0
    pulse_frequency: FiniteFloat = 0
    direction: str | None = Field(default=None, max_length=32)


class PlcState(BaseModel):
    available: bool = False
    gateway_online: bool = False
    set_rpm: FiniteFloat = 0
    target_rotations: FiniteFloat = 0
    target_angle: FiniteFloat = 0
    mode: str | None = Field(default=None, max_length=32)
    set_direction: str | None = Field(default=None, max_length=32)
    motor: MotorState | None = None


class WireState(BaseModel):
    step: int = Field(ge=1, le=3)
    first: str = Field(max_length=40)
    second: str = Field(max_length=40)
    correct: bool


class PracticeState(BaseModel):
    schema_version: int
    sampled_at: datetime
    visible_step: int = Field(ge=1, le=4)
    practice_step: int = Field(ge=1, le=4)
    correct_wires: int = Field(ge=0, le=100)
    total_wires: int = Field(ge=0, le=100)
    selected_socket: str | None = Field(default=None, max_length=40)
    wiring_popup: bool = False
    wires: list[WireState] = Field(default_factory=list, max_length=30)
    score: ScoreState | None = None
    plc: PlcState | None = None
    gateway_mode: str | None = Field(default=None, max_length=40)


def current_data(request: ChatRequest) -> PracticeState | None:
    try:
        state = PracticeState.model_validate(request.context.practice_state if request.context else None)
    except ValidationError:
        return None
    if state.schema_version != 1 or state.sampled_at.tzinfo is None:
        return None
    age = (datetime.now(timezone.utc) - state.sampled_at).total_seconds()
    return state if -3 <= age <= 10 else None


def direction(value: str | None) -> str:
    return {"forward": "thuận", "reverse": "ngược"}.get((value or "").lower(), "chưa xác định")


def score_summary(score: ScoreState | None) -> str:
    if not score or not score.available:
        return "Unity chưa có dữ liệu điểm của phiên này."
    status = "đã nộp trong Unity" if score.submitted else "chưa nộp"
    return f"Điểm trên Unity là {score.total:g}/10, đấu dây {score.wiring:g}/5, {status}."


def test_summary(score: ScoreState | None, question: str) -> str:
    if not score or not score.available or not score.tests:
        return "Unity chưa có dữ liệu Test của phiên này."
    requested = set(re.findall(r"\btest\s*([12])\b", question))
    lines = []
    if not requested and score.current_test:
        lines.append(f"Test đang chọn để thực hành là Test {score.current_test}.")
    for index, test in enumerate(score.tests, start=1):
        if requested and str(index) not in requested:
            continue
        lines.append(f"Test {index}: {test.state.lower()}, {test.score:g}/2,5 điểm, còn {test.attempts_remaining} lượt.")
        if test.result:
            lines.append(test.result)
    if score.notice:
        lines.append(score.notice)
    return "\n".join(lines)


def plc_summary(state: PracticeState, question: str) -> str:
    mode = MODES.get(state.gateway_mode)
    plc = state.plc
    if not plc or not plc.available:
        return "Unity chưa có dữ liệu kết nối PLC." + (f" Chế độ COM3: {mode}." if mode else "")
    connection = "Gateway HTTP đang phản hồi." if plc.gateway_online else "Unity đang báo Gateway PLC offline."
    if mode:
        connection += f" Chế độ COM3: {mode}."
    if re.search(r"toc do dat|rpm dat|hmi dang dat|gia tri dat|dang cai|muc tieu dang dat", question):
        mode_label = {"rotations": "số vòng", "angle": "góc"}.get(plc.mode, "chưa chọn")
        return (f"HMI đang đặt {plc.set_rpm:g} RPM, {plc.target_rotations:g} vòng, "
                f"{plc.target_angle:g}°, chế độ {mode_label}, chiều {direction(plc.set_direction)}.")
    motor = plc.motor
    if not motor or not motor.available or not plc.gateway_online:
        return connection + " Chưa có mẫu PLC mới đã đồng bộ để đọc motor, RPM hay encoder."
    running = "đang chạy" if motor.running else "đang dừng"
    return (f"{connection} Theo mẫu PLC, motor {running}, {abs(motor.rpm):g} RPM, chiều {direction(motor.direction)}, "
            f"encoder {motor.encoder_count} count, vị trí {motor.angle:g}°, {motor.rotations:g} vòng, "
            f"tần số xung {motor.pulse_frequency:g} Hz.")


def plc_recovery(state: PracticeState | None) -> ChatResponse:
    mode = state.gateway_mode if state else None
    sources = [LIVE_SOURCE, PLC_RECOVERY_SOURCE] if state else [PLC_RECOVERY_SOURCE]
    if mode in ("GXWORKS", "CONFIRMING_END"):
        cause = ("Chế độ hiện tại báo **GX Works2 đang dùng COM3**, nên Gateway chưa đọc được PLC."
                 if mode == "GXWORKS" else "**Hệ thống đang chờ xác nhận kết thúc Bài 2.**")
        steps = [cause, "### Cách trả PLC về Bài 1"]
        if mode == "GXWORKS":
            steps.append("- Nếu đây là phiên của bạn, lưu project, bảo đảm PLC/motor ở trạng thái an toàn rồi đóng GX Works2. Nếu người khác đang dùng, chờ họ kết thúc hoặc báo người phụ trách.")
        steps.extend([
            "- Trong Guacamole, mở **Kết thúc phiên PLC** và chọn **Yes**. Nếu mục này không có, báo quản trị viên sau khi đã lưu và đóng GX Works2.",
            "- Quay lại Bài 1. Chờ chuyển sang **Gateway** và ô **PLC FX3U** hiện **ONLINE**. Nếu vẫn offline, báo người phụ trách kiểm tra Gateway và COM3.",
        ])
    elif mode == "RETURNING_GATEWAY":
        steps = ["**Hệ thống đang trả COM3 về Gateway.** Chờ ô PLC FX3U chuyển ONLINE rồi tiếp tục. Nếu trạng thái kéo dài, báo người phụ trách kiểm tra Gateway."]
    elif mode == "PREPARING_GX":
        steps = ["**Hệ thống đang chuyển COM3 sang GX Works2.** Chờ phiên đó kết thúc rồi xác nhận **Kết thúc phiên PLC** nếu đó là phiên của bạn."]
    elif mode == "FAULT":
        steps = ["**COM3 đang báo lỗi.** Báo người phụ trách kiểm tra trạng thái phiên, Gateway và kết nối PLC. Gửi kèm ảnh thanh trạng thái."]
    elif state and state.plc and state.plc.gateway_online and state.plc.motor and state.plc.motor.available:
        steps = ["**PLC đang có mẫu đo mới đã đồng bộ.** Bạn có thể kiểm tra lại ô PLC FX3U trên giao diện."]
    else:
        steps = [
            "Unity chưa xác nhận được PLC online.",
            "- Xem ô **COM3 / Gateway**. Nếu thấy **GX Works2 đang dùng**, người giữ phiên cần lưu, đóng GX Works2 và chọn **Kết thúc phiên PLC** trong Guacamole.",
            "- Nếu COM3 đã về Gateway mà PLC vẫn offline, báo người phụ trách kiểm tra Gateway và đường kết nối tới PLC.",
        ]
    return ChatResponse(answer="\n\n".join(steps), sources=sources, mode="real")


def answer_live(request: ChatRequest) -> ChatResponse | None:
    if request.lesson_id != "bai1":
        return None
    question = normalize(request.question)
    if (re.search(r"\b(plc|gateway|com3|gx\s*works\s*2)\b", question)
        and re.search(r"\b(offline|online lai|mat ket noi|ket noi lai|tra (?:lai )?com3|tra plc|thoat gx|dong gx)\b", question)
        and re.search(r"\b(tai sao|vi sao|lam sao|the nao|cach nao|cach|muon|tra|thoat|dong|xu ly|khac phuc)\b", question)):
        return plc_recovery(current_data(request))
    now = bool(re.search(r"\b(hien tai|bay gio|dang|cua toi|cua em|vua|hom nay)\b", question))
    status = bool(re.search(r"\b(tom tat.*trang thai|trang thai he thong|tinh trang hien tai|tien do cua toi)\b", question))
    step = bool(re.search(r"\b(buoc hien tai|buoc may roi|buoc nao roi)\b", question) or
                (now and re.search(r"\b(buoc may|buoc nao)\b", question)))
    tests = bool(re.search(r"\btest\b", question) and
                 (now or re.search(r"dat chua|con may luot|con bao nhieu luot|ket qua test|test nao|duoc bao nhieu diem", question)))
    score = not tests and bool(re.search(r"\b(da nop bai|nop bai chua)\b", question) or
        ("diem" in question and (now or re.search(r"\b(duoc bao nhieu diem|bao nhieu diem roi)\b", question))
         and not re.search(r"cach tinh|tinh the nao|quy tac|toi da", question)))
    wiring = bool(re.search(r"\b(da noi|da cam|dang chon chan|dang chon socket|con thieu day|con bao nhieu day|day dung hien tai|day nao dang chon|day nao sai)\b", question))
    plc = bool(re.search(r"\b(plc|gateway|com3|motor|dong co|rpm|encoder|hmi|toc do|vi tri|so vong)\b", question)
               and (now or re.search(r"ket noi chua|online|offline|chay khong|bao nhieu rpm|chay hay dung", question))
               and not re.search(r"chuc nang|dung de lam gi|(?:lam|cach) the nao de|cong thuc|dinh nghia", question))
    if not (status or step or score or wiring or tests or plc):
        return None
    state = current_data(request)
    if state is None:
        return ChatResponse(answer="Mình chưa nhận được trạng thái Unity mới của phiên này.", mode="real")
    answer = []
    if step or status:
        answer.append(f"Bạn đang xem Bước {state.visible_step} — {STEP_NAMES[state.visible_step - 1]}.")
        if state.practice_step != state.visible_step:
            answer.append(f"Tiến độ thực hành đang ở Bước {state.practice_step}.")
    if wiring or status:
        answer.append(f"Unity ghi nhận {state.correct_wires}/{state.total_wires} dây đúng.")
        if wiring and re.search(r"day nao|liet ke|nhung cap", question):
            only_wrong = "sai" in question
            pairs = [wire
                     for wire in state.wires if not only_wrong or not wire.correct]
            if pairs:
                for index in sorted({wire.step for wire in pairs}):
                    table = [f"### Bước {index}", "| Đầu A | Đầu B | Kết quả |", "| --- | --- | --- |"]
                    table.extend(f"| `{wire.first}` | `{wire.second}` | {'Đúng' if wire.correct else 'Sai'} |"
                                 for wire in pairs if wire.step == index)
                    answer.append("\n".join(table))
            else:
                answer.append("Chưa có cặp sai được ghi nhận." if only_wrong else "Chưa ghi nhận cặp nào đã nối.")
        if state.selected_socket:
            answer.append(f"Socket đang chọn là {state.selected_socket}.")
        if state.wiring_popup:
            answer.append("Đang có hộp thoại thông báo đấu dây.")
    if score or status:
        answer.append(score_summary(state.score))
    if tests or status:
        answer.append(test_summary(state.score, question) if tests else
                      f"Test đang chọn là Test {state.score.current_test}." if state.score and state.score.current_test else
                      "Chưa có trạng thái Test.")
    if plc or status:
        answer.append(plc_summary(state, question))
    return ChatResponse(answer="\n\n".join(answer), sources=[LIVE_SOURCE], mode="real")

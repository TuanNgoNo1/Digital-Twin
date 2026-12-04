import math
import re
import unicodedata
from collections import Counter
from dataclasses import dataclass
from pathlib import Path

from .schemas import ChatRequest, Source


STOP_WORDS = set("a ai anh ban bao bay bi bo cai can cao cau chi cho co con cua cung da dang day de den do duoc em gi gio hay hieu hien hop hoi khac khi kho khong lai lam la luc minh mot nao nay nay neu nhat nhieu no nua o phai ra roi sao se su tai tap the thi thay thi theo toi trong tu tung vao van ve vi va voi xong yeu".split())
ALIASES = {
    "en co der": "encoder", "en co do": "encoder", "encoder": "encoder",
    "xi vo": "servo", "se vo": "servo", "hat em ai": "hmi",
    "bom dong co": "motor", "dong co": "motor", "bo dieu khien lap trinh": "plc",
    "dat lai": "reset", "khoi phuc": "reset", "khong dat": "that bai",
}
SECTION = re.compile(r"^## ([A-Z0-9-]+)\s+—\s+(.+)$", re.M)
DEVICE_CODE = re.compile(r"\b(?:[mdxyc]\d+|pin\d+)\b")


def normalize(text: str) -> str:
    text = unicodedata.normalize("NFD", text.casefold().replace("đ", "d"))
    text = "".join(char for char in text if unicodedata.category(char) != "Mn")
    return re.sub(r"\b(pin|x|y)\s+(\d+)\b", r"\1\2", text)


def exam_context(request: ChatRequest) -> bool:
    state = (request.context.practice_state or {}) if request.context else {}
    return (
        state.get("is_exam") is True
        or state.get("mode") == "exam"
        or bool(re.search(r"\b(dang thi|trong ca thi|dang lam bai thi)\b", normalize(request.question)))
    )


def tokens(text: str) -> list[str]:
    normalized = normalize(text)
    for phrase, alias in ALIASES.items():
        normalized = re.sub(rf"\b{phrase}\b", alias, normalized)
    return [word for word in re.findall(r"[a-z0-9]+", normalized) if word not in STOP_WORDS]


@dataclass(frozen=True)
class Chunk:
    lesson: str
    source: Source
    text: str
    keywords: str
    object_id: str | None = None
    practice_only: bool = False


def read_chunks(root: Path) -> list[Chunk]:
    chunks = []
    seen = set()
    for lesson in ("bai1", "bai2", "shared"):
        for file in sorted((root / lesson).rglob("*.md")):
            text = file.read_text(encoding="utf-8-sig")
            headings = list(SECTION.finditer(text))
            for index, heading in enumerate(headings):
                end = headings[index + 1].start() if index + 1 < len(headings) else len(text)
                block = text[heading.end():end]
                fields = dict(re.findall(r"^(Nguồn|Trạng thái|Từ khóa|Phạm vi):[ \t]*(.+)$", block, re.M))
                if fields.get("Trạng thái") != "verified":
                    continue
                content = re.search(r"^Nội dung:[ \t]*\n(.*?)(?=^Liên quan:|\Z)", block, re.M | re.S)
                target = re.search(r"^Liên quan:\s*object_id=([\w-]+)\s*$", block, re.M)
                identifier, title = heading.groups()
                if identifier in seen or not content or not content[1].strip() or not fields.get("Nguồn"):
                    raise ValueError(f"Mục KB trùng ID hoặc thiếu nội dung/nguồn: {identifier}")
                seen.add(identifier)
                chunks.append(Chunk(lesson, Source(id=identifier, title=title, reference=fields["Nguồn"]),
                                    content[1].strip(), fields.get("Từ khóa", ""), target[1] if target else None,
                                    fields.get("Phạm vi") == "practice_only"))
    return chunks


class KnowledgeBase:
    def __init__(self, root: Path):
        chunks = read_chunks(root)
        if not chunks:
            raise ValueError("Kho kiến thức thiếu mục verified.")
        self.indexes = {}
        for lesson in ("bai1", "bai2"):
            relevant = [chunk for chunk in chunks if chunk.lesson in (lesson, "shared")]
            rows = []
            for chunk in relevant:
                title = tokens(chunk.source.title)
                keywords = tokens(chunk.keywords)
                words = Counter(tokens(chunk.text) + title * 3 + keywords * 2)
                rows.append((chunk, words, sum(words.values()), set(title + keywords)))
            frequency = Counter(word for _, words, _, _ in rows for word in words)
            average = sum(size for _, _, size, _ in rows) / max(len(rows), 1)
            self.indexes[lesson] = rows, frequency, average

    def search(self, request: ChatRequest, object_label: str | None = None, limit: int = 4) -> list[Chunk]:
        rows, frequency, average = self.indexes[request.lesson_id]
        normalized = normalize(request.question)
        exact_codes = set(DEVICE_CODE.findall(normalized))
        question_words = set(tokens(request.question))
        context_words = set()
        if object_label:
            context_words.update(tokens(object_label))
        if request.context and request.context.selected_text and request.lesson_id == "bai2":
            context_words.update(tokens(request.context.selected_text[:400]))
        uses_context = bool(re.search(r"\b(cai nay|thiet bi nay|bo phan nay|no la gi)\b", normalized))
        if uses_context and object_label:
            question_words -= {"thiet", "bi", "phan", "dung"}
            question_words |= context_words
        if not question_words:
            return []

        scores = []
        in_exam = exam_context(request)
        for chunk, words, size, heading_words in rows:
            if in_exam and chunk.practice_only:
                continue
            if exact_codes - words.keys() or not (question_words & words.keys()):
                continue
            score = 0.0
            for word in question_words | context_words:
                count = words[word]
                if not count:
                    continue
                matches = frequency[word]
                inverse_frequency = math.log1p((len(rows) - matches + .5) / (matches + .5))
                weight = 1.0 if word in question_words else .25
                length_weight = 1.2 * (.25 + .75 * size / max(average, 1))
                score += weight * inverse_frequency * count * 2.2 / (count + length_weight)
            score += .55 * len(question_words & heading_words)
            if chunk.object_id and request.context and chunk.object_id == request.context.object_id:
                score += 1.5 if uses_context else .25
            if score >= .75:
                scores.append((score, chunk))
        scores.sort(key=lambda item: (-item[0], item[1].source.id))
        return [chunk for _, chunk in scores[:limit]]

from typing import Annotated, Any, Literal

from pydantic import BaseModel, Field, StringConstraints

LessonId = Literal["bai1", "bai2"]
Mode = Literal["mock", "real"]
RetrievalMode = Literal["bm25", "vector", "hybrid"]
SessionId = Annotated[str, StringConstraints(strip_whitespace=True, min_length=1, max_length=128)]
Question = Annotated[str, StringConstraints(strip_whitespace=True, min_length=1, max_length=1200)]


class ChatContext(BaseModel):
    step_id: str | None = None
    module_id: str | None = None
    object_id: str | None = None
    selected_text: str | None = None
    practice_state: dict[str, Any] | None = None


class ChatRequest(BaseModel):
    lesson_id: LessonId
    session_id: SessionId
    question: Question
    context: ChatContext | None = None


class Source(BaseModel):
    id: str
    title: str
    reference: str


class SceneAction(BaseModel):
    type: Literal["highlight", "show_hint"]
    target_ids: list[str]


class ChatResponse(BaseModel):
    answer: str
    sources: list[Source] = Field(default_factory=list)
    actions: list[SceneAction] = Field(default_factory=list)
    mode: Mode


class HealthResponse(BaseModel):
    status: Literal["ok"]
    mode: Mode
    retrieval_mode: RetrievalMode


class TranscribeResponse(BaseModel):
    text: str


class ErrorResponse(BaseModel):
    detail: str

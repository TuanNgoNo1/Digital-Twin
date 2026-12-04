"use strict";

const form = document.querySelector("#chat-form");
const question = document.querySelector("#question");
const history = document.querySelector("#history");
const connection = document.querySelector("#connection");
const notice = document.querySelector("#notice");
const progress = document.querySelector("#progress");
const error = document.querySelector("#error");
const reset = document.querySelector("#reset-session");
const examples = document.querySelectorAll(".example");
const controls = [document.querySelector("#send"), reset, ...examples];
let sessionId = crypto.randomUUID();
let busy = false;

function element(tag, className, value) {
  const node = document.createElement(tag);
  if (className) node.className = className;
  if (value) node.textContent = value;
  return node;
}

async function refreshStatus() {
  try {
    const response = await fetch("/health", { signal: AbortSignal.timeout(5000) });
    if (!response.ok) throw new Error();
    const health = await response.json();
    connection.textContent = health.mode === "real" ? `Gemini · ${health.retrieval_mode.toUpperCase()}` : "Mock";
    notice.hidden = health.mode === "mock";
  } catch {
    connection.textContent = "Mất kết nối backend";
  }
}

function displayAnswer(prompt, result) {
  const article = element("article", "panel");
  article.append(element("h2", "question", prompt), element("p", "answer", result.answer));
  const sources = element("section", "sources");
  sources.append(element("h2", "", "Nguồn KB"));
  if (result.sources.length) {
    const list = document.createElement("ul");
    for (const source of result.sources) {
      const row = document.createElement("li");
      row.append(element("strong", "", `${source.id} · ${source.title}`),
        element("p", "reference", source.reference));
      list.append(row);
    }
    sources.append(list);
  } else {
    sources.append(element("p", "reference", "Không có nguồn đi kèm."));
  }
  article.append(sources);
  for (const action of result.actions) {
    const label = action.type === "highlight" ? `Làm nổi: ${action.target_ids.join(", ")}` : "Hiện gợi ý";
    article.append(element("p", "action", label));
  }
  history.prepend(article);
}

form.addEventListener("submit", async (event) => {
  event.preventDefault();
  const prompt = question.value.trim();
  if (!prompt || busy) return;
  const step = document.querySelector("#step").value;
  const object = document.querySelector("#object").value;
  const request = { lesson_id: "bai1", session_id: sessionId, question: prompt };
  if (step || object) request.context = { step_id: step || null, object_id: object || null };
  busy = true;
  controls.forEach((button) => { button.disabled = true; });
  error.hidden = true;
  progress.textContent = "Đang tìm nguồn và trả lời…";
  try {
    const response = await fetch("/api/v1/chat", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(request),
      signal: AbortSignal.timeout(45000),
    });
    const result = await response.json();
    if (!response.ok) {
      error.textContent = result.detail || `Không gửi được câu hỏi (HTTP ${response.status}).`;
      error.hidden = false;
      return;
    }
    displayAnswer(prompt, result);
    if (question.value.trim() === prompt) question.value = "";
  } catch (failure) {
    error.textContent = failure.name === "TimeoutError"
      ? "Backend trả lời quá lâu. Hãy thử lại."
      : "Không nhận được phản hồi từ backend. Hãy thử lại.";
    error.hidden = false;
  } finally {
    progress.textContent = "";
    controls.forEach((button) => { button.disabled = false; });
    busy = false;
  }
});

for (const button of examples) {
  button.addEventListener("click", () => {
    question.value = button.textContent.trim();
    form.requestSubmit();
  });
}

reset.addEventListener("click", () => {
  sessionId = crypto.randomUUID();
  history.replaceChildren();
  form.reset();
  error.hidden = true;
  question.focus();
});

refreshStatus();

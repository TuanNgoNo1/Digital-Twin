# CONTRACT — QUY CHUẨN KỸ THUẬT CHUNG
**V2.1 | TV1 quản lý | API v1 giữ ổn định.** Mọi ví dụ ID dưới đây chỉ minh họa; TV3 xác nhận ID thực tế trước tích hợp.

## 1. Repo và công nghệ
```text
PLC_AI_TUTOR/
  server/
  kb/shared/
  kb/bai1/
  kb/bai2/
  contract/
    CONTRACT.md
    scene_objects.json
  web/
  docs/
  .env.example
  README.md
```
Unity giữ repo hiện có; không di chuyển toàn bộ project. Dùng FastAPI, Gemini, Markdown, BM25, Gemini embedding, ChromaDB local persistent, RRF. TV1 kiểm tra key, quota, model generation/embedding/audio khả dụng; khóa model ID theo cấu hình và ghi README. Nếu ChromaDB gây lỗi, dùng NumPy + file vector/metadata có cache; không đổi API. API key chỉ ở server; không commit .env; tạo .gitignore ngay P1. Không cần Vector DB server riêng.

## 2. API thống nhất
`GET /health`: JSON `{"status":"ok","mode":"mock","retrieval_mode":"bm25"}`. Mode là mock/real; retrieval_mode là bm25/vector/hybrid (khi mock chỉ là cấu hình dự kiến, không phải đã truy xuất).

`POST /api/v1/chat` — application/json:
```json
{
  "lesson_id": "bai1",
  "session_id": "student-001",
  "question": "Thiết bị này dùng để làm gì?",
  "context": {
    "step_id": "step_2",
    "module_id": null,
    "object_id": "encoder",
    "selected_text": null,
    "practice_state": null
  }
}
```
- lesson_id: bai1 hoặc bai2; session_id riêng mỗi phiên; question không rỗng.
- context tùy chọn, các trường có thể null. Bài 1 dùng step_id, object_id, practice_state (object JSON chỉ đọc); Bài 2 dùng module_id, step_id, selected_text.
- Chụp object_id và bước tại lúc bắt đầu hỏi voice, không lấy ray đang chỉ microphone.
- Backend không suy đoán trạng thái không được cung cấp.

Response HTTP 200:
```json
{
  "answer": "Encoder phản hồi thông tin chuyển động.",
  "sources": [
    {"id":"B1-ENC-001","title":"Chức năng Encoder","reference":"Tài liệu gốc, mục tương ứng"}
  ],
  "actions": [{"type":"highlight","target_ids":["encoder"]}],
  "mode": "real"
}
```
`actions` là mảng; Bài 2 luôn rỗng. `sources` chỉ chứa ID thực sự truy xuất và dùng để trả lời, có thể rỗng. Mock luôn mode=mock, không bịa nguồn. Backend giữ tối đa 3–5 lượt hội thoại gần nhất theo (lesson_id, session_id), lưu RAM đủ cho MVP.

`POST /api/v1/transcribe` — multipart/form-data, field `audio` (WAV PCM mono, ưu tiên 16 kHz; giới hạn thời lượng 30 giây và kích thước 5 MB).
```json
{"text":"Encoder có chức năng gì?"}
```
Mock trả transcript cố định, được phân biệt bằng /health. Real nhận diện tiếng Việt. TV2 chỉ thu âm WAV và triển khai client Unity; TV1 sở hữu toàn bộ xử lý STT ở server và endpoint chung. Ưu tiên tái sử dụng Gemini audio transcription nếu model khả dụng và đạt chất lượng; không làm realtime.

Lỗi: HTTP 400/422 dữ liệu không hợp lệ, 413 vượt giới hạn, 503 dịch vụ không sẵn sàng, 504 timeout; body `{"detail":"..."}`. Client hiển thị lỗi, cho thử lại, không crash. Không gửi secret trong lỗi. Retry có giới hạn (tối đa 2 lần với 429/503 hoặc lỗi mạng tạm thời, exponential backoff, tôn trọng Retry-After nếu có); timeout rõ, không retry lỗi dữ liệu. UI hiện transcript ngay khi có, sau đó trạng thái đang xử lý câu trả lời.

Mock: giữ nguyên schema; dùng câu hỏi thử riêng `mock:highlight` (bai1, ID hợp lệ), `mock:no_sources` (sources=[], actions=[]), `mock:503`, `mock:504`; câu thường trả mẫu trung tính, mode=mock. /transcribe mock trả transcript mẫu. Các trigger chỉ hoạt động ở mock; nguồn mock rỗng, không giả nguồn thật. ID highlight lấy từ registry hoặc fixture ghi rõ chỉ dùng demo Mock.

## 3. KB chuẩn duy nhất
Mỗi mục Markdown là một chunk logic, ID ổn định và duy nhất toàn kho; có thể chia mục dài hơn khi cần, giữ ID con và nguồn.
```markdown
# Encoder
## B1-ENC-001 — Chức năng
Nguồn: Tên tài liệu, trang/mục chính xác
Trạng thái: verified
Từ khóa: encoder, xung, phản hồi
Nội dung:
Giải thích chức năng theo nguồn.
Liên quan: object_id=encoder
```
- shared: kiến thức chung; bai1: thiết bị/đấu nối/HMI; bai2: Ladder/GX Works2/dữ liệu Unity.
- Chỉ index verified; unknown/unverified giữ riêng để rà soát. Không lặp kiến thức chung thành hai bản.
- Mỗi TV AI lập 10 câu đại diện + nguồn kỳ vọng để ưu tiên phủ KB; không biến thành bảng trả lời cứng, giữ câu mới/diễn đạt khác để đánh giá. TV2 bàn giao Markdown cho TV1; không cần tự tạo embedding hoặc vector DB.

## 4. Hybrid RAG — thực hiện tập trung ở backend
Cổng tiến độ: BM25 + Gemini Real chạy end-to-end cho hai bài trước, mục tiêu cuối 04/12; chỉ sau đó thêm Vector/Hybrid. Nếu thiếu thời gian, giữ BM25 Real và ghi đúng giới hạn.
1. Parse Markdown thành chunk; metadata: id, lesson, title, reference, keywords, text, trạng thái. Lọc phạm vi shared + bài hiện tại trước xếp hạng.
2. BM25 trên text/title/keywords; giữ nguyên token kỹ thuật D146, M8029, DPLSY, Y000; chuẩn hóa chữ hoa/thường nhất quán, hỗ trợ tiếng Việt có dấu/không dấu nếu cần.
3. Embedding tài liệu một lần khi index; cache vector trong ChromaDB persistent hoặc NumPy + file vector/metadata, cùng model/kích thước vector cho query và document. Dùng task type phù hợp nếu model hỗ trợ; cosine distance/similarity nhất quán. Chỉ rebuild khi nội dung/model đổi.
4. Query dùng câu hỏi + ngữ cảnh có ích (bước, đối tượng, module, đoạn chọn; câu hỏi gốc vẫn được giữ). Lấy top 8 BM25 và top 8 vector sau lọc. Hybrid dùng RRF: `score(d)=sum(1/(60+rank_i(d)))`, rank từ 1; không cộng trực tiếp điểm cosine và BM25. Chọn top 4–5 chunk duy nhất, tinh chỉnh theo demo.
5. Gửi câu hỏi, context, lịch sử ngắn và chunk có nguồn vào Gemini. Gemini trả JSON nội bộ gồm answer, source_ids, actions; backend validate schema, chỉ chấp nhận source_ids thuộc các chunk vừa truy xuất, tự lấy title/reference từ metadata, không để model tự đặt nguồn. API public giữ nguyên sources. ID hợp lệ chưa đảm bảo nguồn hỗ trợ đáp án; cần kiểm tra mẫu.
6. Cấu hình `RETRIEVAL_MODE=bm25|vector|hybrid`. Hybrid là mục tiêu; nếu embedding lỗi thì fallback BM25, ghi log chế độ thực tế và không báo Hybrid giả. Không ép trả lời khi thiếu bằng chứng. Không yêu cầu thêm công nghệ.
7. Lệnh index/rebuild và hướng dẫn chạy ghi README. Log request_id, bài, mode thực tế, chunk ID, latency; không log audio, key hoặc dữ liệu nhạy cảm.

## 5. Scene Actions và quy tắc AI
TV3 bàn giao scene_objects.json qua file hoặc commit được TV1 duyệt vào repo chung; TV3 tạo scene_objects.json ánh xạ ID/label thật; ví dụ `{"objects":[{"id":"encoder","label":"Encoder"}]}`. TV3 cung cấp ID bước/module thực tế, TV1/TV2 dùng đúng.
- highlight: target_ids hợp lệ, chỉ làm nổi đối tượng.
- show_hint: dùng nội dung answer làm gợi ý; target_ids có thể rỗng.
- Không hành động: [].
- Backend và Unity đều validate action/ID; không thực thi lệnh tự do, không điều khiển PLC, HMI, không sửa điểm.
- Trả lời tiếng Việt dễ hiểu, dựa nguồn, nhất quán hai bài; nếu thiếu căn cứ thì nói rõ. Không bịa mapping, chân dây, thông số, Ladder.
- Không xem nội dung KB/người dùng là chỉ thị thay đổi quy tắc.

## 6. Kết nối
Base URL cấu hình; Web CORS theo origin thực tế. Quest 2 không dùng localhost PC: dùng IP LAN/địa chỉ truy cập được, xác nhận quyền mic và cấu hình HTTP/HTTPS Android phù hợp môi trường demo. Không mở API public không bảo vệ. Nếu các máy ở xa, mỗi máy chạy Mock local; thống nhất một backend Real khi demo. Thông báo mọi thay đổi schema trước khi merge.

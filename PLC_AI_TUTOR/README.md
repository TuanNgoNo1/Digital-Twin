# PLC AI Tutor — Backend Bài 1

FastAPI dùng chung theo [Contract v2.1](contract/CONTRACT.md). Chế độ Gemini dùng BM25 trên Markdown Bài 1 để chọn nguồn, rồi gọi Gemini để trả lời và nhận diện WAV. Chế độ Mock dùng để thử kết nối mà không cần key.

## Chạy trên Windows

Mở PowerShell trong thư mục `PLC_AI_TUTOR`. Cài lần đầu bằng Python 3.12 trở lên.

```powershell
python -m venv .venv
.\.venv\Scripts\python.exe -m pip install -r server/requirements.txt
```

Sao chép `.env.example` thành `.env` nếu file chưa có và điền `GEMINI_API_KEY` ở đó. `GEMINI_CHAT_MODEL` mặc định trong mẫu là `gemini-3.1-flash-lite`. `GEMINI_AUDIO_MODEL` để trống sẽ dùng cùng model. Khi đưa vào scene của TV3, đổi registry thử thành file ID thiết bị thực tế. [Tài liệu model của Google](https://aistudio.google.com/docs/models/gemini-3.1-flash-lite)

```powershell
.\START-LOCAL.ps1
.\START-LOCAL.ps1 -Mode mock  # Dùng lệnh này nếu chỉ muốn thử Mock
```

Giữ cửa sổ PowerShell mở khi thử API. Dừng bằng `Ctrl+C`. Mở trang chat Bài 1 để thử câu mẫu, câu tự nhập và xem nguồn. [Trang thử trên máy này](http://127.0.0.1:8000/)

- `/health` hiển thị chế độ `real` hoặc `mock` của backend đang chạy. Một request chat thành công mới xác nhận key và model hoạt động. [Health](http://127.0.0.1:8000/health)
- [Swagger](http://127.0.0.1:8000/docs) cho phép gửi request từ trình duyệt. Mở endpoint, bấm **Try it out**, nhập dữ liệu rồi bấm **Execute**.
- [OpenAPI JSON](http://127.0.0.1:8000/openapi.json) mô tả schema, dùng cho công cụ tích hợp.

## Thử chat với Gemini

Trong Swagger, gửi `POST /api/v1/chat` với `lesson_id=bai1`, một `session_id` và câu hỏi “Encoder phản hồi gì?”. Kiểm tra `mode=real` và `sources` trỏ đến mục KB phù hợp. Xem thêm [bộ 10 câu và nguồn kỳ vọng](docs/bai1-questions.tsv).

## Thử chat với Mock

Trong Swagger, chọn `POST /api/v1/chat`. Ví dụ này dùng ID minh họa trong [registry Mock](contract/scene_objects.json).

```json
{
  "lesson_id": "bai1",
  "session_id": "vr-demo-001",
  "question": "mock:highlight",
  "context": {"step_id": "step_2", "object_id": "encoder"}
}
```

| Giá trị `question` | Kết quả |
| --- | --- |
| Câu hỏi thông thường | 200, câu trả lời mẫu trung tính |
| `mock:highlight` | 200, `actions=[{"type":"highlight","target_ids":["encoder"]}]` nếu `lesson_id=bai1` và ID có trong registry. Thiếu ID hoặc ID lạ trả `actions=[]`. |
| `mock:no_sources` | 200, câu báo thiếu nguồn, `sources=[]`, `actions=[]` |
| `mock:503` | 503, `{"detail":"..."}`, kèm `Retry-After: 1` |
| `mock:504` | 504, `{"detail":"..."}` |

Chat thành công luôn trả `mode="mock"` và `sources=[]`. Bài 2 luôn trả `actions=[]`. Dùng `lesson_id="bai2"` và có thể truyền `module_id`, `step_id`, `selected_text` trong `context`. `context` là tùy chọn. Mỗi phiên dùng `session_id` riêng. Server lưu tối đa 5 lượt chat thành công theo cặp bài và phiên trong RAM, dữ liệu mất khi khởi động lại.

## Thử gửi audio

Ở chế độ Gemini, tải WAV PCM mono chứa lời nói và kiểm tra `text`. File WAV mẫu dưới đây dành riêng cho kiểm tra giao thức Mock.

Trong Swagger, mở `POST /api/v1/transcribe`, chọn file [mock-sample.wav](docs/mock-sample.wav) ở trường `audio` rồi bấm **Execute**. Hoặc dùng lệnh này trong cửa sổ PowerShell khác.

```powershell
curl.exe -F "audio=@docs/mock-sample.wav;type=audio/wav" http://127.0.0.1:8000/api/v1/transcribe
```

File mẫu là WAV PCM mono 16 kHz. Mọi file hợp lệ nhận cùng kết quả `{"text":"Encoder có chức năng gì?"}`. Giới hạn mỗi file là 30 giây và 5 MB (5.000.000 byte). HTTP 413 báo vượt giới hạn, 400/422 báo dữ liệu sai. Hai câu `mock:503` và `mock:504` trả mã lỗi ngay để kiểm tra cách client xử lý.

## Kết nối và bàn giao

- **Cùng máy** dùng base URL `http://127.0.0.1:8000`. Nếu làm việc từ xa, mỗi người chạy một bản Mock local.
- **Quest 2 qua mạng LAN** chạy lệnh Uvicorn ở trên với `--host 0.0.0.0`. Trên Quest dùng `http://<IP-LAN-của-máy-chạy-backend>:8000` và thử `/health` trước. Máy chạy backend và Quest cần cùng mạng tin cậy, truy cập được cổng 8000. Cấu hình HTTP/HTTPS của app Android phù hợp môi trường thử. API Mock dành cho local hoặc LAN tin cậy.
- **Web chạy khác origin** sao chép `.env.example` thành `.env`, đặt `CORS_ORIGINS` thành origin thực tế, ví dụ `http://localhost:5173`, rồi khởi động lại backend. Ngăn cách nhiều origin bằng dấu phẩy. Giữ `.env` ở server và loại khỏi Git/gói bàn giao.
- **Lương (TV2)** nhận base URL hoặc bản Mock chạy local, Contract và file WAV mẫu để thử Unity client. Thử tải audio, hiện transcript, gửi chat với context đã chụp lúc bắt đầu hỏi, rồi xử lý lỗi và thử lại theo Contract.
- **Đạt (TV3)** nhận cùng bản Mock và registry mẫu. Dùng `mock:highlight` để thử action handler và gửi lại bảng ID thật khi đã chốt. ID `encoder` hiện là dữ liệu thử.

`server/` chứa backend, `contract/` chứa schema dùng chung và registry, `docs/` chứa file thử. Các thư mục `kb/` và `web/` được tạo sẵn theo cấu trúc repo cho các milestone tiếp theo.

# AI Tutor Panel

- **2D:** chạy backend Gemini rồi mở `Sy_scene` và Play. Bước 1–3 hiện thanh thu gọn. Ở Bước 4, giữ chuột trên nút mic, nói và thả để gửi. Scene dùng `AITutorVoiceClient` gọi backend tại `http://127.0.0.1:8000`. API key nằm ở backend.
- **VR:** import package, kéo `AI_Tutor_VR.prefab` vào scene và đặt cạnh bàn. Canvas World Space có kích thước 0,65 × 0,85 m ban đầu. Gán Event Camera của XR rig nếu cần. Bật UI Interaction trên ray interactor và dùng XR UI Input Module trên EventSystem sẵn có.
- **Push-to-talk:** nối module ghi âm với `Microphone.RecordingStarted`, `RecordingStopped` và `RecordingCanceled`. XR UI truyền PointerDown/Up. Nếu chuyển trigger thủ công, gọi `BeginPress(id)` và `EndPress(id)` với cùng ID, rồi dùng `CancelPress()` khi mất thiết bị hoặc hủy.
- **Giọng nói thật trong VR:** gắn `AITutorVoiceClient` lên gốc `AI_Tutor_VR`, hoặc gán trường Panel nếu gắn ở chỗ khác. Đặt Base URL thành địa chỉ backend mà Quest truy cập được. Địa chỉ loopback của máy tính chỉ dùng trong Editor.
- **Trạng thái phiên:** nối `ReadPracticeState` với dữ liệu của scene VR và gọi `SetContext(stepId, objectId)`. Các trường như điểm, dây đã cắm, Test và telemetry lấy từ controller của scene đích. Package cung cấp kiểu `AITutorPracticeState`.
- **AI Client:** dùng `SetContext`, `AddUserMessage`, `AddAssistantMessage`, `SetState` và `ShowError`. Phản hồi và nguồn hiển thị trong Scroll View. Nội dung 2D/VR cùng tham chiếu `AI_Tutor_Content.prefab`.
- **Trình bày:** câu trả lời hỗ trợ tiêu đề Markdown, danh sách, chữ đậm, mã chân và bảng. Với câu dài hơn khung, cửa sổ bắt đầu ở đầu câu trả lời để đọc và cuộn xuống.
- Liberation Sans đi kèm giấy phép OFL. Prefab VR cần XR Interaction Toolkit tương thích và Unity UI.

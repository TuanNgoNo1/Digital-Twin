# T1 — Guidance Foundation

Ngày kiểm tra 26/11/2026. Phạm vi T1, một chế độ hướng dẫn cơ bản.

## Kiến trúc đã kiểm tra

Unity MCP xác nhận Sy_scene đang mở, scene sạch và không có lỗi biên dịch. VRComponentAdapter có hoverEntered/hoverExited cùng highlight riêng. VRPracticeInput sử dụng XRUIInputModule và TrackedDeviceGraphicRaycaster. SceneUiBinding tái gắn UI theo scene và xóa cache khi unload. VRPracticeLayout bố trí bảng đấu nối bên trái, HMI bên phải và kết quả ở giữa. CircuitManager lưu tiến độ khi quay về StartScene. PointRuntimePanel tạo drawer điểm và modal xác nhận nộp.

Popup nghiệp vụ gắn chặt với kết quả và nộp bài. Guidance dùng prefab riêng, một instance cho phiên VR, tái sử dụng TMP và font hiện có.

## Đối chiếu nghiệp vụ

- PLCController_v2.ResetHmiInputsAndPlc đưa số vòng, góc, tốc độ về 0, xóa chế độ và lệnh RUN chờ, gửi ERR_RESET.
- ResetHmiData còn xóa running, speed, pulseFrequency, count, rotations, angle, encoderCount, rotationsExact, pulsesPerSample và speedRawD164 rồi gửi RESET_COUNTER. Phạm vi rộng hơn mô tả chỉ xóa encoder. Chưa xác nhận phản hồi PLC thật.
- PointRuntimePanel có thanh điểm, drawer với Test 1/Test 2, bước thực hiện, trạng thái, hành động chấm/làm lại và xác nhận nộp. VRPracticeLayout đặt thanh điểm phía trên. Vị trí cảm nhận trong kính chưa kiểm tra.
- Bai1PointController yêu cầu 15 dây đúng. Test 1 quay thuận một vòng ở 10 RPM. Test 2 quay +180 rồi -180 độ ở 5 RPM. PointCore lưu mục tiêu, trạng thái lượt chấm, đo lường và điểm thành phần.

## Thành phần mới

Tất cả nằm dưới Assets/VR/Guidance, kèm meta do Unity tạo.

- Scripts/GuidanceContent.cs — ScriptableObject với ID, tiêu đề, nội dung, mode và AudioClip tùy chọn.
- Scripts/GuidancePopup.cs — chuyển Introduction/Hover, cập nhật nội dung và nút trên cùng instance.
- Scripts/TutorialManager.cs — trạng thái phiên, tập ID hoàn thành, bỏ qua, điều phối hover và ưu tiên.
- Scripts/GuidanceHoverTarget.cs — nhận pointer enter/exit và sự kiện XR hiện có.
- Scripts/GuidancePriorityBlocker.cs — đăng ký ưu tiên theo enable/disable.
- Scripts/GuidanceRuntime.cs — khởi tạo khi VRPracticeLayout xuất hiện tại Sy_scene, gắn vào PLC và GuideCard. Bật raycastTarget trên nền GuideCard trong phiên VR để nhận pointer, khôi phục khi hủy.
- Resources/Guidance/GuidancePopup.prefab cùng Welcome.asset, PLC.asset, WiringBoard.asset.

Prefab nằm trong Resources để tích hợp runtime mà không cần lưu lại scene. Không sửa scene hoặc script nghiệp vụ. Introduction được cung cấp qua API Introduce, Complete, Close, Skip, IsCompleted và SetBlocked. T2 sẽ gọi API để chạy onboarding. Nội dung welcome chưa tự mở trong T1.

## Quy tắc

Hover dùng thời gian unscaled một giây. Đối tượng nhận lượt enter mới nhất được ưu tiên. Mỗi đối tượng giữ tập nguồn độc lập. Một tay rời đi vẫn giữ hover nếu tay kia còn trỏ. Khi quay về đối tượng đang được tay còn lại giữ, delay bắt đầu lại. Disable target xóa yêu cầu. Manager và instance thuộc scene nên unload dọn trạng thái. Bỏ qua chỉ đóng introduction. Trạng thái hoàn thành lưu trong manager của phiên scene hiện tại.

StepResultPopup_Canvas, ScoreDrawerOverlay và SubmitConfirmation chặn guidance qua observer. SetBlocked hỗ trợ cảnh báo bổ sung trong tương lai. Introduction có thể cho phép hover tạm thay thế và tự khôi phục. Hover dùng CanvasGroup.blocksRaycasts=false. Popup đặt cố định phía dưới giữa, HMI ở bên phải. Cần nghiệm thu vị trí trên kính.

## Kiểm tra

PASS — Roslyn/Unity biên dịch các script mới, Editor báo compilationFailed=false.

PASS — Mô phỏng Edit Mode qua MCP với prefab thật và ba content asset, 16 kiểm tra đạt. Bao gồm delay chưa đủ thời gian, hủy sớm, hover không chặn raycast, giữ hover với hai tay, chuyển mục tiêu tính lại delay, ưu tiên lượt enter mới nhất, quay về mục tiêu còn lại, hover trong giới thiệu, khôi phục giới thiệu, ưu tiên nghiệp vụ và khôi phục, hoàn thành, bỏ qua vẫn hover, callback cleanup, không missing script, đủ glyph tiếng Việt.

Mô phỏng đặt mốc thời gian qua reflection và gọi Update/OnDisable trực tiếp. Đây là kiểm tra logic trong Editor. Lần thử đầu dùng overload TMP sai đã sửa ở mã kiểm tra. Lần thử cleanup bằng enabled=false trong Edit Mode không gọi callback như Play Mode, đã chuyển sang gọi callback trực tiếp.

PASS — Prefab tải được qua Resources, GuideCard hiện hữu được đối chiếu trong Editor, scene vẫn sạch sau kiểm tra.

NOT TESTED — Chạy tích hợp Play Mode với XR thật, sự kiện hai controller vật lý, chuyển scene thực, vị trí/độ dễ đọc popup, thao tác nút bằng Quest 2 và che khuất STOP. Kiểm tra glyph không thay thế nghiệm thu hiển thị trong kính.

Console có sẵn hai lỗi trước triển khai, không tăng trong các kiểm tra cuối. Chưa điều tra nguyên nhân hai lỗi này trong T1.

## Kiểm tra tối thiểu trên Quest 2 và mức sẵn sàng T2

1. Vào Sy_scene VR, trỏ PLC và bảng đấu nối dưới/trên một giây, chuyển qua lại và rời mục tiêu.
2. Dùng hai tay trỏ cùng đối tượng rồi hai đối tượng khác nhau, kiểm tra quy tắc ưu tiên.
3. Kiểm tra popup không che PLC, bảng đấu nối, STOP và không hút tia ở Hover Mode.
4. Mở kết quả hoặc bảng điểm để xác nhận guidance ẩn. Kiểm tra quay lại scene không nhân đôi popup.
5. T2 cần thử introduction bằng ray controller, Bỏ qua và khôi phục sau hover bằng API đã có.

Nền tảng API và prefab sẵn sàng cho T2. Nghiệm thu tích hợp VR và vị trí popup vẫn đang chờ. Các observer hiện gắn vào ba UI nghiệp vụ đã xác định, UI cảnh báo bổ sung cần đăng ký SetBlocked. Nội dung chính thức, trình tự onboarding, voice và âm thanh chưa thuộc T1.

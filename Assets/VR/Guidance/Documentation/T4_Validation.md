# T4 – VR HMI & Test Guidance

Ngày: 2026-11-28. Triển khai trong nền tảng T1–T3; chưa nghiệm thu Quest 2.

## Triển khai

Tái sử dụng GuidanceContent, một GuidancePopup, TutorialManager, hover delay 1 giây, cơ chế ưu tiên target con, priority blocker và khóa tương tác của T3. HmiHoverBindings quét lại UI mỗi 0,25 giây, cập nhật nội dung PrimaryAction theo nhãn hiện tại. Không tạo popup riêng, state manager, camera hoặc XR Origin mới.

Lần đầu bước 4: HMI_INTRO → HMI_PARAMETERS → HMI_CONTROLS → HMI_FEEDBACK → TEST_PANEL_INTRO → HMI_READY → Bắt đầu vận hành. Bỏ qua vẫn giữ hover; cờ phiên ngăn phát lại khi làm lại test hoặc trở lại scene. Viền vàng làm nổi bật ScoreSummaryButton ở phần giới thiệu bảng test. Không xoay camera hoặc XR Origin.

Trong giới thiệu, tạm disable Selectable (giữ nguyên trạng thái interactable do nghiệp vụ cập nhật) và lọc XR select. STOP được miễn khóa. Kết thúc/bỏ qua khôi phục component; popup nghiệp vụ giữ ưu tiên. ScoreDrawerOverlay được bỏ khỏi danh sách blocker để tooltip trong bảng test hoạt động; SubmitConfirmation vẫn chặn hướng dẫn.

## Nghiệp vụ đã đối chiếu mã nguồn

- RST: ResetHmiInputsAndPlc đưa ô nhập số vòng, góc, RPM về 0, xóa chế độ mục tiêu và lệnh RUN chờ; gửi ERR_RESET. Không mô tả là reset encoder.
- Reset dữ liệu: ResetHmiData còn xóa các dữ liệu phản hồi cục bộ (encoder, vòng, góc, tốc độ và các giá trị pulse), cập nhật UI và gửi RESET_COUNTER. Phạm vi thực tế rộng hơn riêng encoder; tooltip không khẳng định PLC đã xác nhận thành công.
- Test 1: quay thuận 1 vòng ở 10 RPM. Test 2: +180° rồi −180° ở 5 RPM. Người dùng đọc yêu cầu và tự vận hành; hướng dẫn không điền thông số.
- Bắt đầu chấm cần 15/15 dây, PLC online, backend đồng bộ, telemetry mới/hợp lệ và motor dừng. Kiểm tra điều kiện thất bại không trừ lượt. Có tối đa 3 lượt thất bại mỗi test; lỗi hạ tầng không tiêu hao lượt theo logic hiện có. Test đạt không chấm lại; giữ điểm tốt nhất.
- PrimaryAction đổi giữa bắt đầu, chấm lại, sang Test 2, quay lại Test 2 và các trạng thái bị khóa/đang chấm. Không có nút làm lại độc lập luôn hiển thị.
- Nộp bài qua popup xác nhận; chỉ sẵn sàng khi Test 2 đã đạt hoặc hết lượt và không đang chấm. Nộp xong khóa bài. Overview Test 1/2 tuân theo giới hạn xem lại của controller.

## File và đối tượng thay đổi

- Thêm Scripts/TutorialManager.HmiIntroduction.cs và Scripts/HmiHoverBindings.cs (+ meta).
- Sửa Scripts/GuidanceRuntime.cs, Scripts/WiringHoverBindings.cs, Scripts/TutorialManager.WiringIntroduction.cs.
- Thêm Resources/Guidance/T4: 38 GuidanceContent (6 introduction, 32 hover) và meta.
- Báo cáo này. Không sửa/lưu scene hoặc prefab cho T4. Không sửa thuật toán PLCController_v2, CircuitManager, Bai1PointController hoặc PointCore.
- Runtime: thêm binding trên CircuitManager, GuidanceHoverTarget trên UI tương ứng, raycaster nếu thiếu và Outline tạm trên ScoreSummaryButton. Dọn thành phần do binding sở hữu theo cơ chế T3.

Hover: HMI và ba nhóm chức năng; ô vòng/độ/RPM; SET; tăng/giảm tốc độ; thuận/ngược; START/STOP; RST; Reset dữ liệu; vị trí/vòng/RPM phản hồi; trạng thái kết nối. Bảng test: bảng, điểm, Test 1/2, yêu cầu, trạng thái, số lượt, hành động động và Nộp bài. Nút xem điểm ở Heading dùng hover T3 hiện có.

## Kiểm tra khả thi

PASS qua Unity CLI/Editor:

- Biên dịch thành công; 38 asset có ID duy nhất, font popup có glyph tiếng Việt cho toàn bộ nội dung.
- Mô phỏng preview scene: vào bước 4, đủ 6 màn, nút cuối, đóng và khôi phục; không phát lại; bỏ qua vẫn giữ hover không chặn raycast.
- STOP component vẫn enabled trong khi START và PrimaryAction disabled; không phát sinh callback điều khiển/chấm điểm trong phép thử.
- Ánh xạ nhãn bắt đầu/chấm lại/sang test/trạng thái đúng.
- Sy_scene preview: 17 target trên UI lưu sẵn, không duplicate hoặc thiếu content/manager sau hai lần Bind.
- Gọi riêng hàm dựng HMI hiện tại trong scene tạm: 23 target, đủ các nhóm điều khiển và trạng thái PLC, không duplicate hoặc thiếu content/manager sau hai lần Bind. Scene tạm đã đóng, không nhấn nút PLC.
- Đọc mã xác nhận thay đổi T4 nằm trong guidance, không thêm lệnh PLC, test hoặc nộp bài.

FAIL: không có trong các kiểm tra trên.

NOT TESTED: toàn bộ quy trình thực hành thật; chuyển scene và tạo lại UI trong Play Mode với headset; PLC/motor/test/nộp bài thật; APK; khả năng đọc, highlight và ray hai tay trên Quest 2; bảo đảm popup không che STOP tại mọi tư thế đầu; hồi quy trải nghiệm đầy đủ T1–T3/Desktop. Kiểm tra binding trong Editor không thay thế nghiệm thu tương tác XR.

## Kiểm tra tối thiểu trên Quest 2 / sẵn sàng T5

1. Vào bước 4 lần đầu: 6 màn đúng hướng nhìn, highlight nút xem điểm rõ, luôn trỏ và bấm STOP được.
2. Hover bằng từng tay và chuyển cha/con: sau 1 giây đúng tooltip, không kích hoạt hành động; rời target/UI đóng thì tooltip biến mất.
3. Bỏ qua từ onboarding hoặc giữa T4; hover vẫn hoạt động. Thử trở lại scene và làm lại test: không phát lại giới thiệu.
4. Đọc hover khi PrimaryAction đổi nhãn; kiểm tra bảng test mở/đóng và popup xác nhận/kết quả được ưu tiên.

Sẵn sàng đưa vào T5 để tích hợp và nghiệm thu thực tế; chưa tuyên bố hoàn tất nghiệm thu VR. Không voice hoặc âm thanh.

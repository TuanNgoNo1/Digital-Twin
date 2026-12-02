# T3 — VR Wiring Guidance

Ngày kiểm tra 28/11/2026.

## Nền tảng và triển khai

Đã đọc báo cáo T1, T2.1, T2.2 và đối chiếu TutorialManager, GuidanceRuntime, GuidancePopup, VRComponentAdapter, VRPracticeInput/Layout, CircuitManager, SceneUiBinding, BoardStepHeading và PDTwinStatusBar. Sử dụng Unity CLI kết nối Pipeline vì phiên hiện tại không cung cấp tool Unity MCP trực tiếp.

Tái sử dụng một popup, hover một giây, tooltip theo đối tượng và state phiên. T3 thêm phần mở rộng TutorialManager.WiringIntroduction, không có manager trạng thái thứ hai.

## File và object thay đổi

- Scripts/TutorialManager.WiringIntroduction.cs mới — luồng giới thiệu và IXRSelectFilter khóa Select nhưng giữ hover.
- Scripts/WiringHoverBindings.cs mới — quét binding theo scene mỗi 0,5 giây, hỗ trợ UI runtime, cập nhật nội dung và tránh target trùng.
- TutorialManager.cs — nối Skip/cleanup T3, ghi nhận hover thật đã hiển thị, ưu tiên target con.
- GuidanceHoverTarget.cs — filter tùy chọn cho Board chỉ hover.
- GuidanceRuntime.cs — gắn WiringHoverBindings trong Sy_scene sau khi XR sẵn sàng.
- Resources/Guidance/T3 chứa 22 GuidanceContent, ID duy nhất, tiếng Việt, có trường AudioClip của T1.

Không lưu lại scene, không sửa thuật toán CircuitManager, PLCController_v2 hoặc chấm điểm. Runtime thêm component hover trên object hiện có. Nếu Board có MeshFilter và chưa có collider, thêm MeshCollider đúng sharedMesh, không thay đổi hình học hay tọa độ. Đây là quyết định triển khai cần kiểm tra ray trên kính. Canvas UI thiếu raycaster XR được bổ sung một TrackedDeviceGraphicRaycaster.

## Đối tượng hover

- PLC, HMI, động cơ, Encoder, Aptomat được gắn theo Index của VRComponentAdapter hiện có, đối chiếu danh sách PageTwoPartsController.
- Board được gắn khi tìm thấy mesh Board, chỉ hover và chặn Select. Không thêm collider hộp bao lớn.
- Heading/PTITStatusBar, Status_COM3, Status_PLC, ScoreSummaryButton, StepNavigationBar.
- GuideCard, WireGuide, ResetStepButton, GuideReturnButton, StepTitle/Heading nếu tồn tại.
- Tên socket dùng VRWiringSocket hiện có, không biến nhãn nổi thành vùng chặn tia.
- Không gắn hover vào WireBody, dây tự render hoặc tạo hướng dẫn từng cặp dây. WireGuide được giải thích như một vùng danh sách, không tạo từng hàng tương tác.

Không tìm thấy thành phần tiến độ nối dây riêng phù hợp trong lần kiểm tra này nên không tạo mới. Nội dung Heading và thanh tiến trình dùng thành phần hiện có.

## Luồng và trạng thái

Sau T2 hoàn thành, chỉ mở T3 khi CircuitManager.currentStepIndex và VisiblePracticeStepIndex đều bằng 0, chưa Skip và chưa xem T3 trong phiên. Thứ tự gồm HOVER_INTRO → HOVER_DEVICE_INTRO → HOVER_HEADING_INTRO → HOVER_GUIDE_INTRO → WIRING_READY.

Nhiệm vụ thiết bị chờ popup hover hiển thị sau một giây trên VRComponentAdapter. Khi rời thiết bị, Introduction được khôi phục và mở nút Tiếp tục. Heading và bảng hướng dẫn cho phép thử hover, không bắt buộc nhấn nút nghiệp vụ. Kết thúc dùng Bắt đầu nối dây. Sau đó không phát thêm hướng dẫn ở bước 2/3/4. Cờ T3 giữ qua tải scene và không bị ReplayOnboarding T2 đặt lại, reset khi khởi động phiên Play/ứng dụng mới.

Trong giới thiệu, selectFilters chặn XR Select; các Selectable bài chính tạm không interactable, vẫn nhận pointer hover. Popup hướng dẫn và vùng popup nghiệp vụ được loại khỏi khóa UI. Khi kết thúc, Skip hoặc disable, filter được gỡ và trạng thái Selectable khôi phục. Popup nghiệp vụ và ModeTransitionBanner đăng ký ưu tiên, guidance tạm ẩn khi chúng hiện.

## Làm lại và Quay lại

ResetVisibleStep xóa kết nối bước hiện tại khi đang xem đúng bước đang làm, giữ dây đã hoàn thành ở các bước trước và tính lại số dây hoàn thành. ReturnToGuidePage lưu tiến độ rồi tải StartScene. Khi tiếp tục, RestoreProgressIfNeeded khôi phục tiến độ đấu nối. Mô tả hover phản ánh phạm vi này, không cam kết lưu toàn bộ kết quả vận hành qua scene.

## Kết quả

PASS — CLI xác nhận Editor ready và không lỗi biên dịch. Sau lần sửa cuối, test preview vẫn biên dịch/chạy thành công.

PASS — 14 assertion mô phỏng preview scene với popup thật và nội dung T3. Kiểm tra điều kiện T2 tới bước 1, chặn Select, bắt buộc hover thiết bị, delay, tooltip không chặn raycast, khôi phục introduction, Heading, bảng hướng dẫn, nút bắt đầu, mở khóa, không phát lại, Skip vẫn hover, 22 ID duy nhất và glyph tiếng Việt.

PASS — Bind hai lần trên bản preview Sy_scene tạo chín target UI với nội dung phù hợp, không trùng component, không thiếu content/manager. Các ID quan sát gồm UI_HEADING, UI_GATEWAY, UI_TELEMETRY, UI_SCORE, UI_PROGRESS, UI_BACK, UI_GUIDE_PANEL, UI_SOCKET_PAIR, UI_REDO.

NOT TESTED — Gắn thiết bị/Board/socket được tạo runtime khi XR chạy, khả năng tia ưu tiên socket trước mesh Board, sự kiện hai tay và UI cha/con thực tế, nội dung ở từng bước 2/3/4 trong Play Mode, chuyển scene bằng headset và hình ảnh trên Quest 2. Test callback sử dụng reflection để đặt mốc thời gian, không thay thế test phần cứng.

Trong preview, SceneAuthoredWiringBoard.boardRenderer chưa được gán. Binding không phụ thuộc trường này. Board hover được gắn có điều kiện theo mesh thực tế và chưa có bằng chứng runtime trong phiên này. Lần inspect đầu gặp UnassignedReferenceException do đọc trường chưa gán, đã sửa mã kiểm tra null. Không sửa cấu hình nghiệp vụ vì lỗi inspect này.

## Nghiệm thu tối thiểu và T4

1. Hoàn thành T2, xác nhận T3 chỉ mở ở bước 1. Thử Skip từ T2 và từ T3.
2. Hover một thiết bị đủ một giây, rời thiết bị, tiếp tục Heading/bảng hướng dẫn.
3. Thử bấm socket, Làm lại và Quay lại trong giới thiệu, xác nhận chỉ hover hoạt động; sau kết thúc các thao tác được khôi phục.
4. Thử cả hai tay, UI con/cha, Board và socket sát nhau. Kiểm tra tooltip không che vùng đang chọn.
5. Chuyển bước 2/3, làm lại, quay về StartScene rồi tiếp tục. Hover phải còn và T3 không tự phát lại.
6. Mở popup nghiệp vụ để kiểm tra ưu tiên.

T4 có thể bổ sung nội dung HMI/test trong cùng kho và binding. T3 chỉ giải thích tổng quan HMI/điểm, không chạy hướng dẫn vận hành hay chấm test.

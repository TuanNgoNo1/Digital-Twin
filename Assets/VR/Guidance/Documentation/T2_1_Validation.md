# T2.1 — VR Onboarding & Controller Tutorial

Ngày kiểm tra 26/11/2026.

## T1 được kiểm tra và tái sử dụng

Đã đọc T1_Validation.md, GuidanceRuntime, TutorialManager, GuidancePopup và nguồn input của XR_PlayerRig. Tái sử dụng prefab popup duy nhất, GuidanceContent, delay hover và ưu tiên nghiệp vụ. T1 chưa được nghiệm thu Quest 2.

Sửa trực tiếp các điểm cần cho onboarding gồm ẩn nút Tiếp tục khi nhiệm vụ chờ sự kiện, nhãn Bỏ qua hướng dẫn, kết thúc onboarding khi Skip hoặc manager disable, và khôi phục tương tác đã tạm khóa.

## Thành phần thay đổi

- Scripts/TutorialManager.cs chuyển sang partial, kết nối Skip và OnDisable với cleanup onboarding.
- Scripts/TutorialManager.Onboarding.cs bổ sung trình tự vào cùng TutorialManager, mục tiêu XR mẫu, nhận diện tay và khóa/khôi phục tương tác.
- Scripts/GuidancePopup.cs hỗ trợ bước chỉ có Bỏ qua và nhãn hành động dài.
- Scripts/GuidanceRuntime.cs gọi BeginControllerTutorial sau khi tạo popup, gắn hover và priority observer.
- Resources/Guidance/Onboarding chứa bảy GuidanceContent có ID riêng, toàn bộ nội dung tiếng Việt theo kịch bản.

Prefab GuidancePopup của T1 được dùng nguyên bản. Các scene, CircuitManager, PLCController_v2 và hệ thống chấm điểm không có chỉnh sửa từ T2.1. Editor xác nhận Sy_scene sạch sau kiểm tra.

## Trình tự và tương tác

Welcome → Environment → ControllerIntroduction → Aim → Trigger → SecondController → Completed. Welcome có Bắt đầu hướng dẫn và Bỏ qua hướng dẫn. Environment và ControllerIntroduction dùng Tiếp tục. Aim/Trigger/SecondController chỉ có Bỏ qua, tiến trình dựa trên sự kiện mục tiêu. Completed có Tiếp tục.

Một vòng tròn dùng LineRenderer và SphereCollider, bán kính vùng tương tác 0,17 m, XRSimpleInteractable sử dụng XRInteractionManager hiện có. Mục tiêu không có callback nghiệp vụ. Hover hợp lệ chỉ đưa Aim tới Trigger. Select hợp lệ mới hoàn thành tay đầu tiên. Tay còn lại xác định từ interactor phát sự kiện, đối chiếu InputActionMap XRI Left Interaction/XRI Right Interaction của selectInput. Thứ tự tay tự do. Chặn chuyển qua Select trong cùng frame vừa đổi bước.

Popup và mục tiêu được đặt một lần theo hướng nhìn lúc bắt đầu, lần lượt lệch trái và phải, cách người học 1,3 m. Camera và XR Origin không bị di chuyển. Khi hoàn thành hoặc bỏ qua, popup trở về vị trí T1 và mục tiêu bị vô hiệu hóa rồi hủy.

Trong onboarding, snapshot trạng thái enabled của XRBaseInteractable và BaseRaycaster thuộc scene, tạm tắt các đối tượng bài thực hành, giữ raycaster popup và mục tiêu mẫu. LateUpdate nhận cả thành phần mới xuất hiện trong phiên. Khi kết thúc, bỏ qua hoặc disable manager, khôi phục đúng trạng thái snapshot. Hover bài thực hành hoạt động lại sau bỏ qua. Các lệnh PLC, điểm, dây và tiến độ không được gọi hoặc đặt lại trong mã onboarding.

Skip giữ TutorialManager.Skipped cho phần hướng dẫn chủ động tiếp theo trong phiên scene, bao gồm HMI khi triển khai sau. Bài mới tiếp tục tại bước 1 do CircuitManager hiện tại khởi tạo. Nếu scene được mở để tiếp tục bài đã lưu, onboarding không đặt lại tiến độ. Trạng thái hiện lưu theo vòng đời scene của T1, chưa có lưu qua lần tải lại scene.

## Kết quả kiểm tra

PASS — Unity Editor báo scriptCompilationFailed=false sau thay đổi cuối.

PASS — Mô phỏng trong preview scene qua Unity MCP, dùng prefab rig và popup thật. Chạy 15 kiểm tra mỗi lượt cho cả trái trước và phải trước, tổng cộng 30 assertion đạt.

- Welcome mở và probe tương tác thực hành bị khóa.
- Nút chuyển sang Environment và Aim đúng trình tự.
- Aim ẩn nút Tiếp tục, chờ hover.
- Hover chỉ đưa tới Trigger.
- Select cùng frame bị từ chối.
- Select tay đầu đưa tới nhiệm vụ tay còn lại.
- Select lặp cùng tay bị từ chối.
- Hover tay thứ hai không đủ hoàn thành.
- Select tay thứ hai hoàn thành.
- Tiếp tục cuối phát handoff và khôi phục probe.
- Popup giữ nguyên instance.
- Bỏ qua đặt Skipped và khôi phục tương tác.
- Sau bỏ qua, hover đủ thời gian mở popup không chặn raycast.
- Bảy content có ID duy nhất.
- Font hiện tại đủ glyph của nội dung và nhãn nút mới.

Kiểm tra đầu tiên trong preview scene phát hiện truy vấn FindObjectsByType không trả về các đối tượng preview. Đã đổi truy vấn khóa tương tác sang root của scene sở hữu manager và chạy lại thành công. Các lần mất kết nối MCP trùng domain reload đã hồi phục.

PASS — Rà soát mã mục tiêu mẫu không gọi đấu dây, SendControl hoặc chấm điểm. Đây là kiểm tra tĩnh, chưa phải quan sát PLC thật.

NOT TESTED — Play Mode tích hợp với Quest, độ dễ đọc và vị trí popup, raycast thực xuyên suốt các bước, nhả/nhấn cò thực tế, toàn bộ trạng thái nghiệp vụ trong bài thực hành và chuyển scene bằng kính. Mô phỏng gọi callback và thay mốc frame/thời gian bằng reflection, không giả định tương đương nghiệm thu phần cứng.

## Giới hạn và T2.2

T2.2 chưa tồn tại. Sau Completed → Tiếp tục, mục tiêu được dọn, tương tác bài thực hành khôi phục, WiringDemoReady=true và sự kiện WiringDemoRequested được phát. Chưa có subscriber thì người học vào bài thực hành hiện tại. Đây là điểm kết thúc tạm thời. T2.2 có thể đăng ký sự kiện trước khi bắt đầu hoặc đọc WiringDemoReady khi gắn muộn.

Khi thiếu nội dung hoặc không nhận diện được đủ hai nguồn input, onboarding ghi lỗi và thoát trước khi khóa tương tác. Bộ ánh xạ đang hỗ trợ action map thực tế của rig hiện tại. Nếu thay rig/input map cần cập nhật và xác nhận lại.

Người dùng cần nghiệm thu kết hợp T1 và T2 trên Quest 2, đặc biệt bỏ qua ở từng bước, thao tác cùng tay lặp lại, đổi tay, giữ Trigger khi chuyển bước, và khôi phục bấm UI/đấu dây sau khi đóng hướng dẫn.

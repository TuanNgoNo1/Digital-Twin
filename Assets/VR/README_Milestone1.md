# Milestone 1 — XR Foundation

Ngày: 16/11/2026. Target chính: Meta Quest 2 qua PC Quest Link.

## Kiến trúc

- `Prefabs/XR_PlayerRig.prefab`: prefab riêng, lấy tracked-pose configuration và controller visuals từ XRI 3.3.1 Starter Assets.
- `Resources/XRM1Config.asset`: tham chiếu prefab cho runtime; không tạo bản sao prefab trong Resources.
- `Scripts/XRM1Session.cs`: khởi tạo theo lần nạp Sy_scene, chỉ bật rig sau khi XR loader và display subsystem hoạt động. Không DontDestroyOnLoad. Hủy rig và subsystem do nó sở hữu khi rời scene.
- `Scripts/XRM1Config.cs`: dữ liệu prefab.
- `Editor/XRM1Builder.cs`: công cụ tạo prefab trong preview scene riêng, không mở/dựng/lưu scene bài học. Nếu prefab đã tồn tại, không ghi đè. Có menu bật VR/desktop.

## Hierarchy prefab

XR_PlayerRig (XROrigin, InputActionManager, XRInteractionManager)
- Camera Offset
  - Main Camera (Camera, AudioListener, TrackedPoseDriver)
  - Left Controller (TrackedPoseDriver)
    - Left Controller Visual (mesh từ Starter Assets)
    - XR Ray Interactor (XRRayInteractor, LineRenderer, XRInteractorLineVisual)
  - Right Controller (TrackedPoseDriver)
    - Right Controller Visual
    - XR Ray Interactor

Floor tracking, CameraYOffset = 0. Không có CharacterController, joystick locomotion, teleport, snap turn, continuous turn hoặc grab move. Controller visuals là model universal của sample, không phải model Quest 2 chính xác.

## Input

Tái sử dụng `Assets/Samples/XR Interaction Toolkit/3.3.1/Starter Assets/XRI Default Input Actions.inputactions` và InputActionManager của sample. Không tạo action asset thứ hai. TrackedPoseDriver của head/left/right sao chép cấu hình prefab sample.

Select của mỗi ray dùng `XRI Left Interaction/UI Press` hoặc `XRI Right Interaction/UI Press`, giá trị analog từ `UI Press Value`. Binding controller là TriggerButton, độc lập hai tay. Ray thẳng, tối đa 10 m, line visual bật. `enableUIInteraction=false` trong M1: chưa nối sự kiện UI hoặc socket; không thêm interactable vào model.

Active Input Handling đã là Both và được giữ nguyên.

## OpenXR

Windows đã có một OpenXR loader và Oculus Touch Controller Profile được bật từ trước. Runtime Windows registry trỏ tới Meta Oculus runtime. Không bật thêm hand tracking, eye tracking hoặc passthrough.

Đổi `InitManagerOnStart` Windows thành false để session chủ động khởi tạo khi chọn VR, giữ desktop khi không bật VR hoặc XR không khả dụng.

Android: đã tạo XR General/Manager Settings, gán OpenXR loader, tắt tự khởi tạo. **Android Build Support chưa có**, OpenXR settings/profile Android chưa cấu hình được qua API trên máy hiện tại. Cần hoàn tất Oculus Touch profile và cấu hình Quest sau khi người phát triển cài module. Không build APK, không cài module.

## Tích hợp scene và camera

Sy_scene được tích hợp bằng sceneLoaded callback; không chỉnh file scene. Camera desktop vẫn tồn tại để các script bố cục hiện có sử dụng, nhưng Camera.enabled và AudioListener bị tắt khi rig XR hoạt động. Tag MainCamera chuyển sang camera rig. Rig được tạo sau khi bố cục ban đầu hoàn tất; môi trường không được parent vào camera.

StartScene **chưa tích hợp XR** ở M1 này. Preview camera/RenderTexture vẫn giữ nguyên. Khi rời Sy_scene, rig không tồn tại xuyên scene. Muốn kiểm tra VR, mở Sy_scene trực tiếp hoặc vào Sy_scene từ menu desktop. Trong StartScene, dùng laptop để điều hướng.

Điểm đứng ban đầu hiện lấy XZ từ camera desktop, yaw từ hướng camera; Y của root đặt thấp hơn camera desktop 1.65 m làm mốc sàn tạm. Đây là hiệu chỉnh vị trí root theo scene hiện tại, không thêm height offset lên camera Floor tracking. **Cần hiệu chỉnh mốc sàn/điểm đứng với phần cứng**: kích thước và cao độ model hiện được thiết kế cho desktop, chưa xác nhận công thái học VR.

Các script desktop hiện vẫn có thể bố trí lại Canvas khi đổi bước/độ phân giải. Chúng giữ tham chiếu camera desktop cũ; không dùng pose đầu để kéo môi trường theo người xem. Tuy nhiên thay đổi bố cục trong VR cần kiểm tra thực tế và sẽ cần cải thiện ở mốc tiếp theo.

## Cách kiểm tra Windows Quest Link

1. Lưu chỉnh sửa thủ công trước khi tự chuyển scene.
2. Mở Meta Quest Link trên PC, đặt Meta làm active OpenXR runtime, kết nối Quest 2 và vào Quest Link trong kính.
3. Chọn Build Profile Windows để thử PC VR; không dùng bản WebGL để đánh giá XR native. Không cần build để thử Play trong Editor tương thích.
4. Chọn `Tools > Digital Twin > VR Milestone 1 > Enable VR for next Play`.
5. Mở Sy_scene rồi Play. Menu này lưu lựa chọn qua các lần Play; dùng menu Desktop mode để tắt. Với standalone Windows player có thể truyền `-vr`.
6. Kiểm tra log `[XR M1]`: active hoặc desktop retained. Chỉ có loader không đủ; script còn chờ display subsystem chạy tối đa 5 giây.
7. Nhìn trái/phải/lên/xuống: môi trường phải đứng yên, hướng nhìn thay đổi tự nhiên.
8. Di chuyển hai controller riêng rẽ, kiểm tra model và hai laser. Không có dịch chuyển/đổi hướng nhân tạo khi dùng joystick.
9. Chuyển scene và quay lại; kiểm tra tối đa một rig, một camera người dùng và một AudioListener đang bật.
10. Thoát Play, chọn `Desktop mode` để trở lại thao tác laptop.

UI click và nối socket bằng trigger chưa có ở M1. Không thử nghiệm lệnh điều khiển PLC thật như một phần của kiểm tra tracking.

## Desktop compatibility

Mặc định không bật XR trên PC. Không headset hoặc initialization thất bại: giữ desktop. Đã kiểm tra Play StartScene rồi nạp Sy_scene trong desktop mode: không tạo rig, Sy_scene có một camera render và một listener. Chưa kiểm thử toàn bộ 15 dây/HMI/chấm điểm trong lượt này.

## Thay đổi và hoàn tác

Thêm `Assets/VR` và import duy nhất sample Starter Assets (sample chứa cả demo assets nhưng không đưa demo/locomotion vào prefab dự án). Thay đổi `Assets/XR/XRGeneralSettingsPerBuildTarget.asset`. Không sửa scene, socket, CircuitManager, PLCController_v2, điểm hoặc UI.

Bản sao cấu hình trước thao tác tại `Temp/XRM1Backup` chỉ là backup tạm, không phải bản lưu bền vững. Để gỡ tích hợp runtime, bỏ/disable bootstrap XRM1Session; dùng Desktop mode để tắt thử nghiệm mà không xóa asset. Không chạy lại các script setup scene cũ.

## Giới hạn và mốc kế tiếp

Hardware tracking, laser visibility, desktop fallback khi runtime thất bại và chuyển scene khi XR đang hoạt động chưa được nghiệm thu trên kính. Android chưa hoàn tất. Không tuyên bố Milestone 1 đã đạt đầy đủ acceptance hardware.

Milestone 2 có thể nối ray vào World Space UI bằng XR UI input module/raycaster, phân tách input desktop/XR, thiết kế điểm đứng và UI VR cố định. Milestone 3 có thể tích hợp socket theo logic hiện có. Không nối ray trực tiếp với lệnh PLC trước khi xác định luồng xác nhận và trạng thái kết nối.

## Calibration correction (2026-11-16)
The fixed 1.65 m root offset described above is superseded. XRM1Session now waits for a tracked head pose and calls MoveCameraToWorldLocation once to align the eyes with the desktop viewing point. Floor mode and CameraYOffset=0 are preserved. Input Actions are enabled before loader initialization. Per-hand valid/tracked diagnostics are logged. Hardware retest remains pending.

## VR spatial layout update (2026-11-16)
VRPracticeLayout places scene-fixed panels around the centered model after head calibration. Back distance is now 0.3 m (0.2 m closer than before). Guide/HMI widths are 0.68/0.70 m at 1.30/1.35 m, yaw -30/+30 degrees. Shared headers are 1.8 m wide at 1.7 m, elevations 17/23 degrees. Popup is centered separately. PracticalWorldSpace desktop reframing is bypassed while this VR layout is active. Desktop mode retains the existing layout. Compilation passed; visual comfort and occlusion still require headset acceptance. No scene file was saved.

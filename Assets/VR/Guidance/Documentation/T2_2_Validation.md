# T2.2 — Wiring Demo & Practice Introduction

## Sửa đăng ký collider socket mẫu — 02/12/2026

Kiểm tra trực tiếp khi kính VR kết nối: SocketA/B active, collider trigger enabled, ray dùng Collide, nhưng XRInteractionManager.TryGetInteractableForCollider trả false cho cả hai. XRBaseInteractable.Awake tự bỏ trigger khỏi danh sách tự tìm; CreateDemoSocket thêm component khi object active nên OnEnable đăng ký trước khi code điền danh sách collider tường minh. Điền danh sách sau đó không cập nhật collider map của manager.

Sửa TutorialManager.WiringDemo.CreateDemoSocket: tắt socket trước AddComponent, gán interactionManager/colliders, sau đó bật socket để đăng ký đúng ngay lần đầu. Không thay model, vị trí/kích thước collider hoặc socket bài chính.

PASS runtime: bật lại component của hai socket trong phiên cũ làm collider map trả true. Người dùng xác nhận đã trỏ và nối được A → B bằng kính. PASS bản mã đã import: gọi chính CreateDemoSocket trong fixture runtime tạm, cả A/B mới tạo đều được manager đăng ký; không dùng thao tác sửa tạm trong kiểm tra này. Editor compilationFailed=false. Phiên khởi động lại không xuất hiện GuidanceRuntime sẵn sàng với XR, nên kiểm tra factory cô lập thay vì tuyên bố đã chạy lại toàn bộ onboarding bằng kính. Đã dừng phiên thử, không lưu scene.

## Sửa socket mẫu và chuyển scene VR

Đối chiếu nhóm Sockets cho thấy vị trí hiện tại khác operationPositions trong SceneAuthoredWiringBoard. Demo trên model 3D đã đổi sang operationPositions/operationRotations, chuyển tọa độ qua transform model để giữ đúng sau scale. Hai collider gốc là Trigger. Đã bật QueryTriggerInteraction.Collide cho ray StartScene và cả hai ray trong XR_PlayerRig.prefab, khai báo collider rõ ràng cho XRSimpleInteractable mẫu.

PASS — Sai số tọa độ local so với operation pose của model nguồn là 2.1e-8 cho 5VDC và 0 cho +V0. Collider.Raycast chạm được cả hai collider enabled. 14 kiểm tra logic demo tiếp tục đạt. Đây là kiểm tra collider/mô phỏng, chưa phải thao tác tay thật.

XRM1Session giữ loader OpenXR qua chuyển scene, dừng/hủy khi ứng dụng kết thúc. Camera scene hiển thị nền đen từ sceneLoaded trong lúc chờ khởi tạo, khôi phục hình Desktop khi khởi tạo thất bại. XR rig vẫn được tạo theo scene để giữ tương thích các bridge/layout hiện có. Bỏ WaitForEndOfFrame khi căn pose để tránh phụ thuộc Game View render. Chưa build hoặc đo thời gian chuyển scene trên Quest, chưa nghiệm thu phần cứng. Không cam kết loại bỏ thời gian khởi tạo runtime lần đầu.

## Cập nhật căn hướng nhìn và model demo

UI chào mừng và các phần giới thiệu được căn theo hướng camera khi xuất hiện, giữ cố định sau đó. Phần bài tập đặt mục tiêu/model phía dưới và popup phía trên cùng trục nhìn. Model demo lấy từ 3D_Thay_Tien_1 cùng bản sao collider/transform socket 5VDC và +V0 trong Sy_scene, lưu thành Resources/Guidance/WiringDemoModel.prefab. Loại các script nghiệp vụ và collider model khỏi bản sao, giữ collider của hai socket để nối mẫu. Nhãn A/B đi cùng tên cổng thật. Dây mẫu nối theo vị trí hai socket, highlight bằng vòng màu.

Prefab có 12 MeshFilter và đủ hai collider socket. Kiểm tra mô phỏng đạt 16 assertion gồm 14 kiểm tra demo, UI Welcome nằm đúng trục nhìn khi camera xoay yaw 72 độ/pitch 12 độ, và không lỗi biên dịch. StartScene có thay đổi chưa lưu từ trước lượt sửa, được giữ nguyên, không lưu đè. Cần nghiệm thu độ dễ đọc, kích thước và vị trí thực trên Quest 2.

## Cập nhật điều hướng theo phương án StartScene

Onboarding controller và nối dây mẫu hiện chạy ở StartScene. XRM1Session hỗ trợ khởi tạo XR tại cả StartScene và Sy_scene theo điều kiện VR hiện có. StartScene sử dụng ray và VRPracticeInput của rig hiện có. GuidanceRuntime tạm ẩn Renderer/Canvas cũ của StartScene khi XR sẵn sàng, giữ hiển thị controller và popup. Sy_scene chỉ khởi tạo hover và khôi phục tùy chọn bỏ qua, không tự chạy onboarding.

Hoàn thành hoặc bỏ qua tại StartScene đặt ContinuePracticeFromGuide=true rồi tải Sy_scene. CircuitManager sử dụng cơ chế RestoreProgressIfNeeded hiện có. Nút Quay lại vẫn lưu tiến độ và tải StartScene như trước. Mỗi lần vào StartScene VR chủ động mở lại onboarding bằng ReplayOnboarding, nên cờ đã xem của T2.2 không chặn việc học lại. Người học có thể chọn Bỏ qua để trở về bài ngay. Việc mở lại chủ động cũng đặt lại lựa chọn bỏ qua của lượt hướng dẫn mới.

Các script bổ sung thay đổi gồm XRM1Session, GuidanceRuntime, TutorialManager và TutorialManager.WiringDemo. Không lưu lại scene. Không thay đổi logic lưu/khôi phục tiến độ trong CircuitManager.

PASS — Editor báo không lỗi biên dịch, StartScene và Sy_scene đều enabled trong Build Settings, scene người dùng không dirty. Chạy lại 14 assertion demo đạt. Thêm bốn kiểm tra Edit Mode trong scene tạm gồm StartScene mở Welcome, ẩn phần hiển thị cũ, Skip và ReplayOnboarding mở lại sau Skip. Callback tải scene được tháo trong mô phỏng để bảo vệ scene đang mở.

NOT TESTED — Tải StartScene ↔ Sy_scene thực tế với headset, khởi động lại OpenXR qua scene và khôi phục dây/điểm qua luồng giao diện thật. Cần nghiệm thu trên Quest 2. Các mô tả bên dưới về không tự phát lại được thay thế bởi quy tắc mở lại chủ động tại StartScene ở mục này.

## Kiến trúc và phạm vi

Đã đối chiếu T1/T2.1 và đọc VRWiringSocket, SocketPoint, WirePlug, WireBody, ProceduralConnectedWire cùng các điểm truy vấn socket của CircuitManager. Tái sử dụng TutorialManager, một GuidancePopup, GuidanceContent, hai ray và XRInteractionManager hiện có. T1/T2 chưa được nghiệm thu Quest 2.

VRWiringSocket gọi CircuitManager trực tiếp. ProceduralConnectedWire cần WireBody và WirePlug, có tham chiếu socket/bảng thật. CircuitManager truy vấn toàn cục SocketPoint ở nhiều luồng. Vì vậy demo dùng XRSimpleInteractable riêng, hai collider sphere, nhãn TMP A/B, màu xanh và vàng tương đồng highlight socket, cùng LineRenderer vẽ dây võng. Không thêm SocketPoint, WireBody, WirePlug hoặc VRWiringSocket vào demo. Bảng nhỏ có nền, collider nền tắt, không cần canvas mới.

## File thay đổi

- Scripts/TutorialManager.WiringDemo.cs mới, phần mở rộng cùng manager, quản lý trạng thái demo và phiên ứng dụng.
- Scripts/TutorialManager.Onboarding.cs nối Completed sang demo, giữ khóa tương tác và loại trừ socket mẫu khỏi khóa.
- Scripts/TutorialManager.cs cập nhật Skip để ghi nhận phiên đã bỏ qua.
- Resources/Guidance/WiringDemo có Introduction, SelectA, SelectB, Connected, Retry, PracticeIntroduction và meta do Unity tạo.

Không sửa scene, prefab popup, CircuitManager, PLCController_v2 hoặc mã chấm điểm. Demo không được đăng ký vào socket/dây bài chính, không gọi lệnh PLC, cập nhật điểm hoặc tiến độ.

## Trình tự hoàn chỉnh

Controller Completed → Wiring Introduction → SelectA → SelectB → Connected → PracticeIntroduction → PracticeStarted.

Introduction hiển thị bảng A/B, nút Tiếp tục mở nhiệm vụ A. A/B chờ Select từ một ray đã nhận diện của rig. Chọn sai chỉ thay thông báo thử lại, không đổi trạng thái. Thành công A đổi highlight sang B. Thành công B vẽ một dây và khóa tiến trình lựa chọn bằng trạng thái Connected. Có chặn Select cùng frame vừa chuyển trạng thái.

Tiếp tục sau kết nối dọn bảng, dây, vật liệu và listener trước khi giới thiệu bài. Bắt đầu thực hành đóng giới thiệu, khôi phục trạng thái enabled của các tương tác đã khóa. Demo không reset CircuitManager, nên bài mới dùng bước 1 vốn có, bài được khôi phục giữ nguyên tiến độ.

Bỏ qua ở bất kỳ bước nào dùng Skip của manager, dọn demo và khôi phục tương tác, vẫn cho phép hover. Cờ phiên ghi nhận đã xem/bỏ qua/hoàn thành giữ qua tải lại scene trong cùng phiên ứng dụng. Phiên mới khi khởi động ứng dụng hoặc Play Mode đặt lại cờ. Rời scene giữa onboarding cũng không tự phát lại khi quay về. Không lưu cờ vào PlayerPrefs.

## Kiểm thử

PASS — Sau thay đổi cuối, Editor báo scriptCompilationFailed=false, Sy_scene không dirty. PointCore xác nhận phần đấu dây tối đa 5 điểm.

PASS — 14 assertion mô phỏng trong preview scene qua Unity MCP với rig/popup thật. Kiểm tra handoff T2.1 giữ khóa bài chính, chờ A, chọn B sai, nhận A, lặp A không tiến, nhận B, chỉ một dây, Select lặp không nhân dây, không có component nghiệp vụ trong demo, dọn demo trước giới thiệu, bắt đầu thực hành khôi phục tương tác, manager mới không phát lại, Skip dọn demo và hover tiếp tục sau Skip.

Mô phỏng gọi callback bằng reflection và đặt mốc frame/thời gian, không phải nghiệm thu raycast vật lý. Mã kiểm tra chạy trong preview scene được dọn sau khi kết thúc và reset cờ tĩnh để không ảnh hưởng phiên người dùng.

PASS — Kiểm tra tĩnh không có đường gọi cập nhật số dây, điểm, lỗi, bước hoặc SendControl trong mã demo. Không có sửa đổi nghiệp vụ phục vụ bài mẫu.

NOT TESTED — Quest 2, toàn bộ Play Mode tích hợp, vị trí và độ dễ đọc bảng/popup, thao tác thực khi giữ cò, quan sát điểm và telemetry trong bài thật, quay về scene qua giao diện thật, và Desktop runtime. Desktop chỉ có đường khởi tạo sau VRPracticeLayout theo T1, đã rà soát mã.

## Giới hạn và điểm tích hợp T3

WiringDemoRequested hiện phát khi vào demo. PracticeStarted là sự kiện T3 có thể đăng ký trước khi người dùng chọn Bắt đầu thực hành. DemoStage.PracticeStarted cho biết đã chuyển vào bài. T3 chưa tồn tại thì bài hiện có hoạt động bình thường. Skipped vẫn chặn introduction chủ động về sau.

Popup vẫn dùng bố cục T1/T2.1, văn bản giới thiệu bài dài và cần kiểm tra trực tiếp trên kính. Dây mẫu dùng renderer đơn giản độc lập, không có hover. Phần này chưa được người dùng nghiệm thu phần cứng.

## Checklist Quest 2 kết hợp T1/T2

1. Welcome, quay đầu, quan sát tia và thao tác lần lượt hai tay, thử lặp cùng tay.
2. Nối mẫu A rồi B, thử B trước A, thử A hai lần và giữ cò khi chuyển bước.
3. Kiểm tra highlight, chỉ một dây, bảng/popup không che nhau.
4. Bỏ qua ở Welcome, nhiệm vụ tay, chờ A, chờ B và giới thiệu bài. Xác nhận không còn đối tượng mẫu tương tác được.
5. Bắt đầu thực hành, kiểm tra bảng 15 dây, điểm và trạng thái bài chính, thử hover một giây với hai tay.
6. Quay về hướng dẫn rồi trở lại bài, kiểm tra onboarding không tự phát và tiến độ được giữ.
7. Kiểm tra popup nghiệp vụ, STOP và khả năng thao tác sau khi đóng onboarding.

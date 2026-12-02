# T5 – VR Guidance Integration & Validation

Ngày kiểm tra: 01/12/2026. Unity 6000.3.11f1, CLI 1.1.0 (đã kiểm tra bản mới nhất). Đã đọc báo cáo T1–T4 và đối chiếu code hiện tại; các báo cáo trước là lịch sử triển khai, không phải nghiệm thu Quest 2.

## A. Trạng thái tích hợp

| Thành phần | Kết quả trong phạm vi T5 |
|---|---|
| T1 | Một popup; delay 1 giây; hai nguồn hover; target con; ưu tiên nghiệp vụ; khôi phục Introduction được mô phỏng lại. |
| T2.1 | Welcome → Environment → Controller Introduction → Aim → Trigger → Second Controller → Completed; từ chối select cùng frame và lặp cùng tay. |
| T2.2 | Handoff sang nối A/B; chọn sai không tiến; chỉ một dây mẫu; dọn demo trước Practice Introduction; khôi phục input khi bắt đầu bài. |
| T3 | Sau T2, mở ở bước 1; chờ hover thiết bị; kết thúc mở khóa. Bước 2 và 3 không mở hướng dẫn chủ động. |
| T4 | Sáu màn ở bước 4, highlight điểm/test, giữ STOP, mở khóa khi kết thúc; không tự phát lại. |

Không chạy PLC, motor, test thật hoặc nộp bài thật. Không mở Play Mode, build APK hay lưu scene. StartScene đang mở trước kiểm tra; kiểm tra sử dụng preview scene rồi đóng và khôi phục cờ phiên.

## B. Lỗi phát hiện và sửa

| Lỗi / nguyên nhân | Sửa và file ảnh hưởng | Bằng chứng |
|---|---|---|
| Quay lại StartScene gọi ReplayOnboarding vô điều kiện, xóa lựa chọn Skip và phát lại T2. | GuidanceRuntime dùng HasSeenOnboarding; TutorialManager.WiringDemo cung cấp màn điều hướng quay lại bằng popup có sẵn. Navigation/Return.asset chỉ có Tiếp tục thực hành, không phải chuỗi tutorial mới; Skip của phiên được giữ. UI_BACK.asset được sửa mô tả. | Mô phỏng sau Skip ở Welcome/controller/demo/practice: không vào lại onboarding; tiếp tục phát đúng một callback. Source kiểm tra nhánh runtime không gọi ReplayOnboarding. Chuyển scene thật chưa thử. |
| Hai nút dùng cùng GuidanceContent có thể giữ tooltip ở đối tượng cũ vì cache chỉ so sánh content/mode. | TutorialManager.cs bổ sung target vào điều kiện cache. | Hai target dùng cùng nội dung SET: hết delay, vị trí tooltip đổi theo target. |
| Căn Introduction trong lúc đang hover có thể khôi phục pose cũ hoặc để tooltip ở vị trí giới thiệu. | TutorialManager.Onboarding.cs khôi phục pose popup trước khi căn và vô hiệu hóa cache hiển thị; TutorialManager.cs khôi phục pose khi ẩn popup. | Mô phỏng recenter khi hover, nghiệp vụ che/khôi phục và quay về Introduction. |
| Nền GuidancePopup nhận raycast toàn khung trong Introduction, có thể chắn UI phía sau. | GuidancePopup.prefab: tắt raycastTarget của nền; giữ nút Advance/Skip nhận raycast. | Kiểm tra Graphic của prefab: chỉ Graphic thuộc Button nhận tia; Hover vẫn blocksRaycasts=false. Khả năng nhìn thấy STOP trong kính chưa được chứng minh. |

T5 thay đổi bốn script runtime nêu trên, prefab popup, UI_BACK, thêm asset điều hướng, Editor/GuidanceVoiceExport.cs, CSV được sinh, báo cáo này và script kiểm tra Tools/Guidance/T5Validation.cs (kèm meta cho asset Unity). Không sửa SceneUiBinding, VRPracticeInput/Layout, tọa độ socket, scene, thuật toán CircuitManager, PLCController_v2, Bai1PointController hoặc PointCore.

Quy tắc không tự phát lại của T5 thay thế quy tắc “mỗi lần StartScene chủ động mở lại onboarding” trong cập nhật T2.2. ReplayOnboarding vẫn là API tường minh, không được tự gọi bởi điều hướng hiện tại.

## C. Kết quả kiểm tra khả thi

| Hạng mục | Phương pháp | Kết quả | Ghi chú |
|---|---|---|---|
| Biên dịch | Unity Editor / CLI | PASS | scriptCompilationFailed=false trên bản cuối. |
| Luồng T1–T4 và Skip | Mô phỏng callback trong preview scene | PASS | Tổng cộng 62 assertion ở bản cuối; có skip bước 1/4, không thay đổi current/visible step, giữ trạng thái interactable nghiệp vụ. |
| Hover | Mô phỏng thời gian/nguồn enter-exit | PASS | Chờ 1 giây, hủy sớm, đổi target tính lại delay, hai nguồn cùng/khác target, ưu tiên con, disable/remove và khôi phục intro. |
| UI đổi nhãn | Binding trên Canvas/PrimaryAction dựng cô lập | PASS | START → RETRY đổi đúng nội dung trong cùng popup; Bind lặp/re-enable không nhân target. |
| Khóa/khôi phục | Mô phỏng Selectable và filter | PASS | START/test bị khóa; STOP enabled; đóng/bỏ qua khôi phục, không gọi callback nghiệp vụ. |
| Demo độc lập | Prefab + mô phỏng | PASS | Không có SocketPoint, VRWiringSocket hoặc CircuitManager trong demo; chỉ một dây; cleanup trước giới thiệu bài. |
| Tài nguyên | AssetDatabase/Resources và kiểm tra prefab | PASS | 77 content có ID duy nhất, body không rỗng; popup/demo không missing script; font đủ glyph nội dung tiếng Việt. |
| Voice CSV | Export từ asset, đọc CSV UTF-8 | PASS | 24 mục chủ động; không có hover, navigation hoặc Welcome mẫu cũ của T1. |
| Tính toàn vẹn nghiệp vụ | Source inspection | PASS | Guidance không gọi PLC/chấm/nộp, không sửa thuật toán nghiệp vụ. Không đồng nghĩa toàn bộ bài thực hành đã chạy thử. |
| Console toàn project sạch | Console baseline và sau kiểm tra | FAIL | Lỗi có sẵn PageTwoSceneSetup tìm không thấy Trang 2 trong StartScene; lỗi này tái xuất hiện khi reload script. Không có lỗi Guidance mới trong log đã đọc. |
| Chuyển StartScene ↔ Sy_scene thật, khôi phục tiến độ thật | Runtime với headset | NOT TESTED | Chỉ xác minh nhánh callback/cờ và đọc cơ chế lưu/khôi phục sẵn có. |
| UI dựng lại đầy đủ trong Play, hai tay thật, ray Board/socket | Runtime XR | NOT TESTED | Test UI runtime ở đây là mô phỏng cô lập, không thay cho XRUIInputModule thật. |
| Bố cục, kích thước chữ, che khuất STOP/socket, comfort | Quest 2 | NOT TESTED | Chỉ kiểm tra cấu hình raycast và logic; cần người dùng thử. |
| Hồi quy Desktop, đủ 15 dây, test/PLC/motor/nộp bài, hiệu năng/APK | End-to-end/phần cứng | NOT TESTED | Không thực hiện theo phạm vi T5. |

Script có thể chạy lại ngoài Play Mode:

```powershell
unity command script eval --file Tools/Guidance/T5Validation.cs --project-path 'D:\Unity\Digital-Twin' --format json
```

Test gọi callback và đặt mốc frame/thời gian bằng reflection; không chứng minh raycast vật lý hoặc latency. Lần kiểm tra raycast đầu không đạt do helper không tìm Button đang inactive; đã sửa helper dùng includeInactive và chạy lại đạt. Một lệnh eval inline lỗi dấu nháy PowerShell được thay bằng file C#; không phải lỗi biên dịch project.

## Đối chiếu nghiệp vụ và nội dung

- Đấu nối chính giữ 15 dây chia 6–6–3. Guidance chỉ giải thích bảng yêu cầu; không thêm hướng dẫn từng cặp dây hoặc hover trên dây tự render. Source của demo dùng LineRenderer độc lập, không đăng ký vào bài chính.
- ReturnToGuidePage lưu tiến độ đấu nối, đặt cờ điều hướng và tải StartScene. LoadPractice tiếp tục đặt ContinuePracticeFromGuide để RestoreProgressIfNeeded hiện có xử lý. T5 không cam kết lưu điểm/test qua scene ngoài cơ chế hiện hữu.
- RST: đưa vòng/góc/RPM nhập về 0, xóa chế độ và RUN chờ, gửi ERR_RESET. Reset dữ liệu còn xóa phản hồi cục bộ về encoder/vòng/góc/tốc độ/pulse rồi gửi RESET_COUNTER; rộng hơn mô tả chỉ encoder. Nội dung T4 phù hợp, không khẳng định PLC đã xác nhận.
- Bai1PointController: đủ 15 dây đúng, telemetry hợp lệ/mới, backend đồng bộ và motor dừng trước chấm. Tối đa 3 lượt thất bại; lỗi hạ tầng không trừ lượt. Test 1 thuận 1 vòng/10 RPM, Test 2 +180°/−180° ở 5 RPM. Không đổi ngưỡng/công thức.
- PrimaryAction thay đổi theo trạng thái; test đạt không chạy lại; giữ điểm tốt nhất. Nộp qua xác nhận khi Test 2 đạt hoặc hết lượt và không đang chấm. Xem lại Test 1 có thể khả dụng khi đã chuyển sang Test 2; đây khác với nút “Xem lại và nộp”. Hover hiện tại không hứa mọi test luôn xem lại được.
- Đã đọc toàn bộ 77 content: không thêm nút Gợi ý/Hướng dẫn không tồn tại, không có chỉ dẫn từng thao tác HMI trong vận hành; giữ ID cũ. Ba asset mẫu T1 vẫn giữ để tránh phá tham chiếu cũ, nhưng không đưa Welcome T1 vào danh sách voice đang dùng.

## D. Checklist Quest 2

- [ ] Phiên mới: Welcome đúng hướng nhìn; quay đầu, dùng cả hai tay theo thứ tự tùy chọn; giữ cò không tự vượt nhiệm vụ.
- [ ] Demo: socket khớp model; tia tới được A/B; chọn sai/lặp không tiến; chỉ một dây; sau hoàn thành/Skip không còn mẫu tương tác.
- [ ] Skip lần lượt ở Welcome/controller/demo/practice/T3/T4: giữ đúng bước, điểm/lượt không đổi, input được mở, hover vẫn dùng được.
- [ ] Hover cả hai tay, đổi target nhanh, target UI cha/con, các nút SET dùng chung nội dung; đủ 1 giây mới hiện, rời/tắt UI thì ẩn.
- [ ] Bước 1 mở T3; bước 2/3 không thêm hướng dẫn. Làm lại giữ phạm vi hiện có; Quay lại hiện Tiếp tục thực hành, không tự chạy onboarding.
- [ ] Bước 4: đủ 6 màn; thấy highlight mục điểm; STOP luôn nhìn thấy và trỏ được; sau kết thúc HMI/test thao tác bình thường.
- [ ] Bảng test cập nhật nhãn/trạng thái vẫn có hover; popup xác nhận/kết quả/cảnh báo ưu tiên hơn guidance; không cần nộp thật chỉ để thử guidance.
- [ ] Kiểm tra chữ, khoảng cách, popup không che socket/STOP, head tracking và chuyển scene; kiểm tra riêng Desktop sau khi tắt VR.

## E. Chuẩn bị voice

Nguồn duy nhất: GuidanceContent trong Resources/Guidance. Danh sách ID, tiêu đề, lời, giai đoạn và tên file .wav đề xuất nằm tại **GuidanceVoice.csv** cùng thư mục. CSV UTF-8 có BOM, được sinh tự động; không sửa CSV làm nguồn nội dung.

Tạo lại qua **Tools → Digital Twin → Guidance → Export active guidance voice CSV**. Có 7 mục Onboarding, 6 WiringDemo (bao gồm Retry có điều kiện), 5 T3, 6 T4. Không phát sinh file âm thanh, AudioSource hoặc TTS.

Điểm tích hợp dự kiến: chuyển nội dung Introduction của TutorialManager/GuidancePopup; dùng trường GuidanceContent.voice hiện có. Khi Skip/chuyển scene/ưu tiên nghiệp vụ cần dừng hoặc tạm dừng voice; hover chỉ tạm thay hình ảnh, không tự phát voice hoặc phát lại introduction khi rời hover. Retry demo hiện cập nhật body trực tiếp: giai đoạn voice cần xử lý điểm này theo ID wiring-demo-retry. GUIDANCE_RETURN là điều hướng, không tự đọc như tutorial.

## F. Vấn đề còn lại và kết luận

Guidance UI/UX đã triển khai và các lỗi tích hợp nêu trên đã được xử lý. Có bằng chứng source, cấu hình và 62 kiểm tra mô phỏng; chưa có nghiệm thu end-to-end trên Quest 2.

PageTwoSceneSetup là lỗi Editor có sẵn, ngoài phạm vi guidance: InitializeOnLoad tự tìm trang 2D đã không còn trong StartScene VR rồi gọi BuildAndSave. Không gọi menu rebuild hay sửa script này trong T5; cần xử lý riêng cơ chế tự dựng giao diện cũ. Buffer CLI ghi nhận hai lần lỗi cùng nguyên nhân (trước và trong phiên), dù Console UI cuối lần đọc đã không còn dòng lỗi hiển thị.

Sẵn sàng chuẩn bị bản thu Vietnamese Voice từ CSV. Trước khi tích hợp phát tự động, cần hoàn tất checklist Quest 2, đặc biệt đọc chữ, che khuất STOP, socket và chuyển scene; chưa tuyên bố Guidance VR đã được nghiệm thu hoàn chỉnh.

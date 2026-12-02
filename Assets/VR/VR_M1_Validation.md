# VR M1 — Validation

Ngày: 16/11/2026. PASS bên dưới chỉ áp dụng đúng phạm vi ghi rõ.

| Kiểm tra | Kết quả | Bằng chứng / phần còn thiếu |
|---|---|---|
| Project/Editor đúng | PASS | MCP: Digital-Twin, Unity 6000.3.11f1, StartScene sạch |
| Package versions | PASS | Manifest khớp yêu cầu |
| Input Both | PASS | activeInputHandler=2, không đổi |
| Windows OpenXR + Touch | PASS | Asset hiện có, một loader, Touch enabled |
| Windows active runtime | PASS | Registry trỏ Meta Oculus runtime; chưa chứng minh thiết bị đang đeo |
| Android OpenXR profile | NOT TESTED | Loader đã gán; thiếu Android Build Support, profile chưa hoàn tất |
| Rig prefab | PASS | XROrigin Floor, camera offset 0, một head camera/listener |
| Controller tracking configuration | PASS | Hai TrackedPoseDriver, cấu hình từ Starter Assets |
| Ray configuration | PASS | Hai XRRayInteractor thẳng 10m, action Trigger riêng, line visual enabled |
| Locomotion absent | PASS | Prefab không có locomotion providers |
| Không missing script trong prefab | PASS | Kiểm tra component tree sau tạo |
| Biên dịch | PASS | Recompile failed=false, errors=[], compilationFailed=false |
| Desktop StartScene Play | PASS | Một camera render, không XR Origin |
| Desktop Sy_scene Play | PASS | Một camera render, một listener, không XR Origin |
| Bảo toàn scene | PASS | Không save scene; StartScene không dirty |
| Toàn bộ bài nối dây/HMI/điểm | NOT TESTED | Không kiểm thử hồi quy nghiệp vụ trong M1 |
| XR init thành công trên Quest Link | NOT TESTED | Cần kính/runtime khả dụng và log runtime |
| Fallback khi XR init thất bại | NOT TESTED | Có nhánh xử lý, chưa chạy kiểm thử nhánh này |
| Head tracking trên kính | NOT TESTED | Cần nghiệm thu phần cứng |
| Controller trái/phải trên kính | NOT TESTED | Cần nghiệm thu phần cứng |
| Hai laser nhìn thấy trên kính | NOT TESTED | Có cấu hình, chưa kiểm tra hình ảnh VR |
| Camera/rig uniqueness trong XR | NOT TESTED | Cần kiểm tra runtime VR và chuyển scene |
| StartScene VR | NOT TESTED | Hoãn tích hợp để bảo toàn hệ preview |
| Android APK | NOT TESTED | Ngoài phạm vi, không build |

## Checklist nghiệm thu với kính

- [ ] Link kết nối, Meta là runtime đang hoạt động.
- [ ] Log báo XR M1 active, không có initialization error.
- [ ] Head tracking đúng, không lật hướng hoặc drift bất thường.
- [ ] Môi trường đứng yên khi xoay đầu.
- [ ] Mốc sàn/chiều cao và khoảng cách tới model phù hợp.
- [ ] Tay trái theo controller trái; tay phải theo controller phải.
- [ ] Hai model controller và laser nhìn rõ.
- [ ] Joystick không locomotion, teleport hoặc artificial turn.
- [ ] Một active user-view camera, một AudioListener, một origin.
- [ ] Rời Sy_scene hủy rig; quay lại không sinh bản trùng.
- [ ] Tắt VR về desktop vẫn dùng chuột bình thường.
- [ ] Không có headset: desktop retained và không bị màn hình đen.

Ghi kết quả phần cứng cùng ngày kiểm thử, cấu hình Link, ảnh/log và lỗi quan sát được; không chuyển NOT TESTED thành PASS chỉ vì biên dịch thành công.

# PLC và hệ servo

## SH-PLC-01 — Vai trò của PLC
Nguồn: Bao_cao_de_tai.docx, §1.7 P0387–0448, T006–007 (KB-0003, CLM-000184).
Trạng thái: verified
Từ khóa: plc, bộ điều khiển lập trình, fx3u, phát lệnh, servo
Nội dung:
PLC phát tín hiệu điều khiển chuyển động đến driver. Driver cấp công suất cho motor, còn encoder cung cấp phản hồi để hệ thống theo dõi vị trí. PLC và driver đảm nhiệm hai chức năng khác nhau.
Liên quan: object_id=plc

## SH-SERVO-01 — Driver, motor và tín hiệu Pulse/Direction
Nguồn: Bao_cao_de_tai.docx, §1.7 P0387–0448, T006–007; 2. Hướng dẫn thí nghiệm thực hành.docx, P0140–0152 (KB-0003, CLM-000184/000227).
Trạng thái: verified
Từ khóa: driver, điều khiển servo, pulse, direction, xung, chiều, công suất
Nội dung:
Trong chế độ Pulse/Direction, tần số xung lệnh xác định tốc độ đặt, còn tín hiệu Direction xác định chiều đặt. Driver nhận lệnh và cấp công suất cho motor. Tốc độ đặt và tốc độ đo từ phản hồi có thể khác nhau.
Liên quan: object_id=driver

## SH-MOTOR-01 — Chức năng của motor servo
Nguồn: Bao_cao_de_tai.docx, §1.7 P0387–0448 (KB-0003, CLM-000184).
Trạng thái: verified
Từ khóa: motor, động cơ, servo, trục, truyền động, tốc độ đặt
Nội dung:
Motor servo tạo chuyển động quay ở trục. Driver điều khiển và cấp công suất cho motor. Encoder phản hồi chuyển động, nên có thể dùng tín hiệu phản hồi để kiểm tra chiều, vị trí và tốc độ thay vì suy ra từ lệnh đặt.
Liên quan: object_id=motor

## SH-ENC-01 — Encoder phản hồi vị trí và chiều
Nguồn: Bao_cao_de_tai.docx, §1.7 P0387–0448; 2. Hướng dẫn thí nghiệm thực hành.docx, P0140–0152 (KB-0003, CLM-000184/000227).
Trạng thái: verified
Từ khóa: encoder, phản hồi, đo vị trí, hai pha, pha A B, lệch pha, chiều quay, góc
Nội dung:
Encoder phản hồi vị trí của trục dưới dạng xung. Encoder tương đối có hai kênh A và B lệch pha; thứ tự hai tín hiệu giúp xác định chiều. Có thể suy ra tốc độ từ độ thay đổi số đếm trong một khoảng thời gian.
Liên quan: object_id=encoder

## SH-ENC-02 — Quy đổi vòng và góc theo số đếm
Nguồn: Bao_cao_de_tai.docx, §1.7 T007 P0426 và §1.8 P0449–0480 (KB-0003, CLM-000185/000186).
Trạng thái: verified
Từ khóa: quy đổi, 5000, count, xung, vòng, góc, độ, 180, 90, ppr, rpm
Nội dung:
Hệ quy đổi trong bài dùng 5000 xung lệnh/vòng và 5000 count phản hồi/vòng. Đây là hai đại lượng khác nhau. Góc dịch chuyển phản hồi bằng chênh lệch count × 360° / 5000; ví dụ 2500 count tương ứng 180° và 1250 count tương ứng 90°. Hệ số của bài không xác nhận PPR trên tem encoder.

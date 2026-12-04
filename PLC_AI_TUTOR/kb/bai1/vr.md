# Bài 1 — Thực hành VR

## B1-VR-01 — Trình tự thực hành Bài 1
Nguồn: Bao_cao_de_tai.docx, §2.1 P0656, §2.3 T017 (KB-0005, CLM-000188/000291); Assets/Scripts/CircuitManager.cs, ShowOnlyStep.
Trạng thái: verified
Từ khóa: bài 1, các bước, thứ tự, quy trình, bắt đầu, ba bước đấu dây, HMI, hai test
Nội dung:
Bài 1 có ba nhóm đấu dây. Hoàn thành các cặp của bước hiện tại để chuyển sang bước kế tiếp. Sau khi hoàn thành đấu dây, chuyển sang bước vận hành HMI và thực hiện hai test. Trong VR, làm theo hướng dẫn của bước đang hoạt động.

## B1-WIRE-01 — Chọn hai socket và sửa lựa chọn
Nguồn: Assets/Scripts/CircuitManager.cs, HandleSocketClicked và ShowStepFromNavigation (KB-0004/0005, CLM-000292/000296).
Trạng thái: verified
Từ khóa: hai socket, đầu dây, kết nối, nối nhầm, nối sai, hủy chọn, chọn lại, chưa qua bước
Nội dung:
Chọn socket đầu, sau đó chọn socket còn lại trong cặp. Chọn lại socket đầu để hủy lựa chọn. Cặp không thuộc bước có thể bị từ chối. Kiểm tra bạn đang ở bước có thể thao tác trước khi thử nối lại.

## B1-WIRE-02 — Dây hiển thị và kết quả đấu dây
Nguồn: Assets/Scripts/CircuitManager.cs, HandleSocketClicked và EvaluateCircuit (KB-0005, CLM-000295/000296).
Trạng thái: verified
Từ khóa: dây hiển thị, dây logic, có dây trên hình, chưa đạt, kết quả bước, trạng thái kết nối, không thấy dây
Nội dung:
Đường dây hiển thị giúp quan sát kết nối giữa các socket. Kết quả của bước dựa trên các cặp được logic đấu nối ghi nhận. Nếu hình và kết quả có vẻ lệch nhau, xem bước hiện tại và trạng thái kết nối trước khi kết luận.

## B1-HMI-01 — Đặt mục tiêu theo vòng hoặc góc
Nguồn: Assets/PLCController_v2.cs, luồng SET và START (KB-0005, CLM-000120); Bao_cao_de_tai.docx, §2.4 P0928–0929 (CLM-000191).
Trạng thái: verified
Từ khóa: hmi, start, set, mục tiêu, vòng, góc, tốc độ, rpm, không chạy
Nội dung:
Trên HMI, chọn một trong hai mục tiêu chuyển động: số vòng hoặc góc. Nhập mục tiêu lớn hơn 0, dùng SET cho mục tiêu đã chọn rồi mới START. Nếu START không phản hồi, kiểm tra mục tiêu đã SET hợp lệ và chế độ tương ứng.
Liên quan: object_id=hmi

## B1-HMI-02 — Phân biệt reset lỗi, dữ liệu và dây
Nguồn: Assets/PLCController_v2.cs, ERR_RESET và RESET_COUNTER; Assets/Scripts/CircuitManager.cs, luồng làm lại bước (KB-0005, CLM-000121/000297).
Trạng thái: verified
Từ khóa: hmi, reset, rst, reset dữ liệu, counter, lỗi, làm lại bước, vị trí ban đầu
Nội dung:
Reset lỗi và reset dữ liệu bộ đếm là hai chức năng khác nhau. Xác định chức năng theo vị trí và nhãn điều khiển trên HMI, vì có giao diện có nhiều nút RST. Làm lại bước đấu dây chỉ thay đổi kết nối của bước. Không suy ra trục đã về vị trí cơ khí ban đầu từ thao tác reset bộ đếm.
Liên quan: object_id=hmi

## B1-TEST-01 — Chẩn đoán khi bài test không đạt
Nguồn: Assets/Scripts/Point/Bai1PointController.cs, kiểm tra dây, dữ liệu và trạng thái lượt lấy mẫu (KB-0012, CLM-000115); Bao_cao_de_tai.docx, §2.4 và §2.6 (CLM-000192).
Trạng thái: verified
Từ khóa: test, kiểm tra, chấm, không đạt, thất bại, mẫu, timeout, rpm, chiều, vị trí, dữ liệu, kết quả
Nội dung:
Xác định test chưa bắt đầu, đang lấy mẫu, hay đã trả kết quả không đạt. Nếu chưa bắt đầu, kiểm tra trạng thái bước đấu dây và thông báo điều kiện chấm. Nếu đã trả kết quả, xem tiêu chí nào lệch giữa mục tiêu và phản hồi, chẳng hạn tốc độ, chiều hoặc vị trí. Nếu thiếu mẫu, kiểm tra thông báo dữ liệu trước khi kết luận lỗi do dây hay motor.

## B1-TEST-02 — Điểm và trạng thái của lượt hiện tại
Nguồn: Assets/Scripts/Point/Bai1PointController.cs, dữ liệu phiên Bài 1 (KB-0012, CLM-000115); 01_CONTRACT.md, mục 2 và 5.
Trạng thái: verified
Từ khóa: điểm, hiện tại, kết quả phiên, trạng thái, nộp bài
Nội dung:
Điểm và trạng thái chấm phụ thuộc dữ liệu của phiên đang chạy. Chỉ kết luận khi có dữ liệu xác thực từ hệ thống; nếu không có, người học có thể xem bảng kết quả của bài thực hành.

## B1-WIRE-15 — Bảng 15 cặp dây X/Y và chân đấu trong bài mô phỏng
Nguồn: KB-0004, BAI1_MAPPING_15_DAY_CANONICAL.md và Assets/Prefabs/Steps/{Buoc1_MachDieuKhien,Buoc_2,Buoc_3}.prefab, trường correctSocketA/B.
Trạng thái: verified
Phạm vi: practice_only
Từ khóa: 15 dây, 15 cặp dây, tên dây, x mấy, y mấy, chân nào, đấu vào đâu, bảng nối dây, sơ đồ, đầu cắm, 3 bước, chân đích
Nội dung:
Bảng dành cho luyện tập trong mô phỏng Bài 1. Mỗi cặp có thể chọn theo cả hai thứ tự.

- Bước 1, điều khiển (6 cặp): 5VDC ↔ +V0, 5VDC ↔ +V1, Y0 ↔ Pin11 (xung), Y1 ↔ Pin9 (chiều), GND_5V ↔ Pin10, GND_5V ↔ Pin12.
- Bước 2, phản hồi (6 cặp): 24VDC ↔ SS, Enc_A ↔ X3, Enc_B ↔ X4, Pin13 ↔ X1, Pin15 ↔ X0, Pin14 ↔ GND_5V.
- Bước 3, mạch lực mô phỏng (3 cặp): oA ↔ Motor_A, oB ↔ Motor_B, oC ↔ Motor_C.

Danh sách là mapping trong scene mô phỏng. Điện áp thực, chân thiết bị thay thế và quy trình điện thật phụ thuộc manual và thiết bị cụ thể.

## B1-PLC-IO — X, Y, M, D, C có nghĩa gì trên PLC?
Nguồn: KB-0002, mục Đọc tên thiết bị; KB-0011, câu 4; BAI1_MAPPING_15_DAY_CANONICAL.md, bước 1–2.
Trạng thái: verified
Từ khóa: x y m d c là gì, ngõ vào, ngõ ra, đầu vào, đầu ra, plc, ký hiệu thiết bị, thanh ghi, bộ đếm
Nội dung:
X là ngõ vào PLC, nhận tín hiệu phản hồi. Y là ngõ ra PLC, phát tín hiệu điều khiển. M là bit phụ trợ, D là thanh ghi dữ liệu, C là bộ đếm. Trong Bài 1, nhóm dây điều khiển phía PLC dùng ngõ Y và nhóm phản hồi dùng ngõ X.

## B1-WIRE-03 — Đấu đủ dây nhưng chưa chuyển bước
Nguồn: Assets/Scripts/CircuitManager.cs, EvaluateCircuit, HandleSocketClicked và ResetVisibleStep; KB-0005, mục Nối, sửa và chuyển bước.
Trạng thái: verified
Từ khóa: đủ dây chưa qua bước, không chuyển bước, sai cặp, chọn nhầm chân, làm lại bước, xem lại bước
Nội dung:
Chỉ bước đang thực hành nhận thao tác đấu nối. Khi xem lại một bước cũ, quay về bước đang thực hành để nối tiếp. Nếu vẫn chưa chuyển bước, kiểm tra thông báo cặp sai và xem dây đã bám đủ hai đầu socket đúng chưa. Bấm lại socket đang chọn để hủy lựa chọn. Làm lại bước chỉ xử lý các dây trong bước đó.

## B1-TEST-03 — Test 1 và Test 2 khác nhau thế nào?
Nguồn: Assets/Scripts/Point/Bai1PointController.cs, ConfigureTestCard và ConfigureStatus; KB-0011, câu 18.
Trạng thái: verified
Từ khóa: test 1 test 2, hai bài chấm, khác nhau, kiểm tra, số vòng, chế độ góc, thuận ngược, test 2 chưa mở
Nội dung:
Test 1 kiểm tra chế độ số vòng theo chiều quay, tốc độ và thay đổi encoder. Test 2 kiểm tra chế độ góc qua hai pha thuận và ngược, rồi so vị trí cuối với mốc ban đầu. Nếu Test 2 báo chưa mở, xem tiến độ Test 1 trên bảng chấm.

## B1-TEST-04 — Bắt đầu chấm và đọc phản hồi encoder
Nguồn: Assets/Scripts/Point/Bai1PointController.cs, collector và xử lý trạng thái hạ tầng; KB-0011, câu 19–20 và 24; KB-0012, mục Khi test không đạt.
Trạng thái: verified
Từ khóa: không bắt đầu chấm, chờ run, motor stop, encoder không về 0, e0, không có mẫu, thiếu dữ liệu, lỗi mạng, model quay, mất lượt
Nội dung:
Trước khi bấm bắt đầu chấm, kiểm tra đã đấu xong và motor đang dừng. Bộ chấm ghi giá trị encoder lúc bắt đầu làm mốc E0, rồi so sánh mức thay đổi qua lượt chạy. Nếu bảng báo thiếu dữ liệu hoặc hủy lượt vì hạ tầng, làm theo thông báo để kiểm tra kết nối và dữ liệu trước khi thử lại. Hình ảnh model 3D chỉ để quan sát, kết quả chấm dùng mẫu phản hồi.

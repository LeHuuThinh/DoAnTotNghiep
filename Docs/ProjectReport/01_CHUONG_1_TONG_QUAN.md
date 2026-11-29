# CHƯƠNG 1: TỔNG QUAN

Chương này trình bày bức tranh tổng quan về hai trụ cột kỹ thuật của đồ án trong phát triển trò chơi nhập vai (RPG): các phương pháp sinh nội dung tự động (PCG) và các kỹ thuật trí tuệ nhân tạo trò chơi từ kịch bản truyền thống đến Học tăng cường sâu (DRL). Trên cơ sở đối chiếu ưu nhược điểm của các hướng tiếp cận hiện hành, chương làm rõ những tồn tại thực tiễn trong thiết kế hầm ngục ba chiều, cân bằng trang bị và điều khiển AI Trùm thời gian thực, từ đó xác định chính xác các vấn đề trọng tâm mà sản phẩm **Infinite Labyrinth** tập trung giải quyết.

---

## 1.1. Tổng quan về thuật toán sinh nội dung tự động (PCG) trong trò chơi nhập vai

### 1.1.1. Khái niệm, phân loại PCG và vai trò trong trò chơi nhập vai

Sinh nội dung tự động (*Procedural Content Generation – PCG*) được định nghĩa là việc ứng dụng các thuật toán và quy trình tính toán để tạo ra nội dung trò chơi một cách tự động hoặc bán tự động thông qua mã nguồn, thay vì phụ thuộc hoàn toàn vào thao tác thiết kế thủ công của con người [7]. Nội dung được sinh có thể bao gồm địa hình, kiến trúc màn chơi, hệ thống nhiệm vụ, phân bố kẻ thù, hiệu ứng vật liệu, cho đến các thuộc tính và chỉ số của vật phẩm trang bị.

Theo hệ thống phân loại học thuật của Shaker, Togelius và Nelson [7], các phương pháp PCG thường được chia thành bốn nhóm tiếp cận chính dựa trên cơ chế vận hành và đánh giá kết quả:

1. **PCG kiến tạo (*Constructive PCG*):** Tạo nội dung qua một chuỗi bước xác định dựa trên các luật hình học hoặc toán học (chẳng hạn chia vùng không gian hoặc lấy mẫu nhiễu liên tục), bảo đảm đầu ra hợp lệ ngay trong quá trình sinh mà không cần bước kiểm định lại tốn kém.
2. **PCG sinh và kiểm thử (*Generate-and-Test*):** Sinh ra các ứng viên nội dung ngẫu nhiên rồi áp dụng bộ kiểm tra ràng buộc (ví dụ kiểm tra tính liên thông đường đi); những ứng viên không đạt chuẩn sẽ bị loại bỏ hoặc sửa chữa trước khi đưa vào trò chơi.
3. **PCG dựa trên tìm kiếm (*Search-based PCG*):** Mô hình hóa bài toán tạo nội dung thành bài toán tối ưu hóa sử dụng giải thuật di truyền hoặc tìm kiếm heuristic nhằm cực đại hóa một hàm đánh giá chất lượng (*fitness function*).
4. **PCG dựa trên học máy (*PCGML*):** Huấn luyện các mô hình học máy trên tập dữ liệu màn chơi có sẵn để học phân bố cấu trúc và sinh nội dung mới tương đồng về phong cách.

Trong thể loại trò chơi nhập vai (RPG) và đặc biệt là nhánh **Action RPG Roguelite**, PCG đóng vai trò quyết định đối với cả chi phí sản xuất lẫn trải nghiệm người chơi. Các sản phẩm thương mại tiêu biểu như *Diablo*, *Hades*, *Dead Cells* hay *Enter the Gungeon* đã chứng minh rằng việc tái cấu trúc bố cục hầm ngục, thay đổi trật tự phòng chiến đấu và biến thiên phần thưởng qua mỗi lượt chơi (*run*) giúp mở rộng đáng kể giá trị chơi lại (*replayability*) mà không cần đội ngũ thiết kế tạo hàng trăm bản đồ tĩnh. Ở khía cạnh kỹ thuật, một hệ thống PCG hiệu quả phải giải quyết đồng thời bài toán cân bằng giữa **tính ngẫu nhiên** (tránh cảm giác lặp lại) và **tính kiểm soát cấu trúc** (bảo đảm khả năng điều hướng, nhịp độ chiến đấu hợp lý và tính toàn vẹn mỹ thuật).

### 1.1.2. Các hướng tiếp cận sinh hầm ngục và thế giới ba chiều

Bài toán sinh hầm ngục (*Dungeon Generation*) là một trong những ứng dụng điển hình nhất của PCG không gian. Trong thực tiễn nghiên cứu và phát triển trò chơi, bốn nhóm thuật toán thường được cân nhắc cho việc tạo lập cấu trúc phòng và hành lang gồm *Cellular Automata*, *Random Walk*, *Wave Function Collapse (WFC)* và *Binary Space Partitioning (BSP)* [7].

* **Cellular Automata (Ô tự động tế bào):** Khởi tạo một lưới ô ngẫu nhiên giữa tường và sàn, sau đó áp dụng lặp lại các luật đếm lân cận để làm mượt ranh giới. Thuật toán này rất phù hợp để mô phỏng hang động tự nhiên có đường nét hữu cơ, nhưng lại khó kiểm soát hình dạng phòng vuông vắn, khó đặt cửa chuẩn xác hoặc bảo đảm tính liên thông nếu không bổ sung thuật toán nối vùng rời rạc.
* **Random Walk / Drunkard's Walk (Bước đi ngẫu nhiên):** Cho một hoặc nhiều tác tử di chuyển ngẫu nhiên trên lưới ô để đục rỗng không gian hành lang và phòng. Phương pháp này đơn giản và nhanh chóng, song cấu trúc đầu ra dễ xuất hiện các khoảng trống không mong muốn, các hành lang chồng chéo thiếu chủ đích và khó áp đặt các phòng có kích thước cố định như đấu trường Trùm quy mô lớn.
* **Wave Function Collapse (WFC):** Dựa trên các mẫu ghép (*tileset*) và ràng buộc tiếp giáp cục bộ để sụp đổ trạng thái từng ô trên lưới. WFC cho chất lượng thẩm mỹ cao khi các mẫu được thiết kế công phu, nhưng chi phí tính toán tăng nhanh trên không gian ba chiều lớn, dễ rơi vào trạng thái mâu thuẫn (*contradiction*) phải quay lui, và đòi hỏi hệ thống tài nguyên mẫu ghép đồng bộ chặt chẽ.
* **Binary Space Partitioning (BSP – Phân chia không gian nhị phân):** Phân tách đệ quy không gian bản đồ ban đầu thành các vùng con không giao nhau dưới dạng cây nhị phân, đặt phòng bên trong từng nút lá và nối các cặp anh em thông qua hành lang [7]. Nhờ tính chất phân vùng không chồng lấn tuyệt đối, BSP cho phép kiểm soát chính xác kích thước tối thiểu – tối đa của phòng, dễ dàng tách biệt các khu vực đặc biệt (như phòng khởi đầu hay đấu trường Trùm) và thuận tiện cho việc áp đặt tầng kiến trúc tiếp theo.

**Bảng 1.1:** *So sánh các hướng tiếp cận sinh hầm ngục phổ biến trong phát triển trò chơi.*

| Tiêu chí so sánh | Cellular Automata | Random Walk | Wave Function Collapse (WFC) | Binary Space Partitioning (BSP) |
| :--- | :--- | :--- | :--- | :--- |
| **Hình thái kiến trúc đặc trưng** | Hang động tự nhiên, đường biên cong hữu cơ | Mê cung đường hầm tự do, ngõ ngách bất định | Cấu trúc mô-đun theo mẫu ghép định sẵn | Hệ thống phòng ốc và hành lang vuông vắn, phân khu rõ ràng |
| **Khả năng kiểm soát kích thước phòng** | Thấp; phụ thuộc mật độ khởi tạo | Thấp; dễ tạo phòng méo hoặc thông nhau ngoài ý muốn | Trung bình; phụ thuộc bộ luật mẫu ghép | Cao; kiểm soát chặt giới hạn kích thước từng phòng |
| **Nguy cơ chồng lấn hình học** | Không (vận hành trực tiếp trên lưới) | Cao nếu không kiểm tra vùng đã đục | Thấp, nhưng dễ xảy ra mâu thuẫn ràng buộc | Không chồng lấn nhờ cây phân hoạch không gian rời rạc |
| **Độ thuận lợi để đặt phòng đặc biệt (Start/Boss)** | Khó neo kích thước chuẩn và đại lộ dẫn vào | Khó bảo đảm vị trí cực biên và kích thước lớn | Phức tạp khi ép ràng buộc toàn cục cho phòng cỡ lớn | Rất cao; dễ cô lập vùng riêng trước khi chia nhánh còn lại |
| **Chi phí tính toán thời gian thực** | Thấp đến trung bình | Rất thấp | Trung bình đến cao (tăng mạnh khi có quay lui 3D) | Rất thấp ($O(N \log N)$ theo số vùng lá), dễ chạy bất đồng bộ |

Từ sự phân tích ở Bảng 1.1, đề tài lựa chọn hướng tiếp cận **kết hợp BSP với phân tích đồ thị BFS** làm xương sống cho phân hệ tạo hầm ngục của *Infinite Labyrinth*. Trong khi BSP bảo đảm cấu trúc phòng không chồng lấn và cho phép khoanh vùng riêng Đấu trường Trùm quy mô lớn cùng vùng đệm an toàn quanh khu vực khởi đầu, việc chuyển hóa tập phòng và hành lang thành đồ thị vô hướng để duyệt **BFS** giúp xác định chính xác độ sâu đường đi ngắn nhất từ điểm xuất phát. Nhờ đó, hệ thống phân bổ hợp lý các phòng chức năng quan trọng (như phòng lấy Chìa khóa, phòng Kho báu ở các nhánh cụt và phòng tiền sảnh trước Đấu trường Trùm) thay vì chọn ngẫu nhiên thuần túy. Đối với chi tiết bề mặt và phân bố đạo cụ trên sàn, các thuật toán cổ điển như nhiễu liên tục của Perlin [5] và lấy mẫu đĩa Poisson của Bridson [1] cung cấp cơ sở toán học tin cậy để duy trì sự tự nhiên và khoảng cách an toàn giữa các cụm vật thể.

### 1.1.3. Sinh nội dung phi không gian trong trò chơi nhập vai

Bên cạnh cấu trúc kiến trúc không gian, giá trị cốt lõi của một trò chơi nhập vai hành động còn nằm ở hệ thống nội dung phi không gian, đặc biệt là **trang bị ngẫu nhiên (*Procedural Loot & Affixes*)** và **cân bằng độ khó (*Difficulty Scaling*)**. Nếu mọi vũ khí hay áo giáp đều sở hữu bộ chỉ số tĩnh cố định, người chơi sẽ không có động lực tiếp tục chinh phục các tầng hầm ngục sâu hơn sau khi đã sở hữu món đồ mạnh nhất.

Trong thiết kế RPG hiện đại, hệ thống trang bị thường tách biệt giữa phần khung cơ sở (loại vũ khí, phẩm cấp độ hiếm) và phần thuộc tính phát sinh theo thủ tục (*Procedural Affixes*) bao gồm chỉ số chính có biên độ dao động, các dòng chỉ số phụ được rút thăm theo **lấy mẫu ngẫu nhiên có trọng số (*Weighted Random Sampling*)**, cùng các hiệu ứng bị động hoặc phù phép mở khóa theo cấp cường hóa. Kỹ thuật trọng số cho phép kiểm soát xác suất xuất hiện của các chỉ số giá trị cao (như tỷ lệ bạo kích, sát thương bạo kích, hút máu) thấp hơn so với các chỉ số phổ thông (như máu, phòng thủ), tạo nên cấu trúc kinh tế khan hiếm lành mạnh.

Đồng thời, khi người chơi tiến sâu qua nhiều tầng hầm ngục, hệ thống phải kết hợp chặt chẽ hai cơ chế: (1) **phân tầng tỷ lệ rơi đồ và nguyên liệu** theo độ sâu tầng chơi và cấp độ nguồn rơi (quái thường, quái tinh nhuệ, thùng gỗ, rương báu, rương Trùm), và (2) **tăng tiến thông số kẻ thù và phân bổ đội hình sinh quái** theo tầng nhằm duy trì đường cong thử thách tương xứng với sức mạnh trang bị mà người chơi tích lũy được.

---

## 1.2. Tổng quan về học máy và học tăng cường trong phát triển trí tuệ nhân tạo trò chơi

### 1.2.1. Từ AI kịch bản truyền thống đến Học tăng cường sâu (DRL)

Trong lịch sử phát triển trò chơi điện tử, trí tuệ nhân tạo cho nhân vật không phải người chơi (NPC) và đối thủ chiến đấu chủ yếu được xây dựng dựa trên các mô hình AI kịch bản tường minh, tiêu biểu gồm:

* **Máy trạng thái hữu hạn (*Finite State Machine – FSM*):** Mô hình hóa hành vi thành tập trạng thái rời rạc (như Tuần tra, Truy đuổi, Tấn công, Rút lui) cùng các điều kiện chuyển trạng thái tường minh. FSM đơn giản, dễ gỡ lỗi và phù hợp cho quái vật phổ thông, nhưng số lượng nhánh chuyển trạng thái tăng bùng nổ theo cấp số nhân khi đối thủ có nhiều kỹ năng và điều kiện ngữ cảnh phức tạp.
* **Cây hành vi (*Behavior Tree – BT*):** Tổ chức logic ra quyết định theo cấu trúc cây phân cấp gồm các nút tuần tự, nút lựa chọn và nút điều kiện. Cây hành vi cải thiện đáng kể tính mô-đun và khả năng tái sử dụng so với FSM, song mọi chiến thuật phối hợp vẫn phải được lập trình viên dự đoán và viết cứng trước toàn bộ kịch bản.
* **Hoạch định hành động hướng mục tiêu (*Goal-Oriented Action Planning – GOAP*):** Cho phép tác tử tự tìm chuỗi hành động đạt tới mục tiêu dựa trên trạng thái thế giới và chi phí tiền điều kiện. Dù linh hoạt hơn FSM và BT trong các bài toán chiến thuật dài hạn, GOAP đòi hỏi định nghĩa tập tiền điều kiện – hậu điều kiện phức tạp và khó tạo ra phản xạ vi mô theo từng phần mười giây trong giao tranh hành động tốc độ cao.

Trái ngược với các phương pháp lập trình luật tường minh, **Học tăng cường (*Reinforcement Learning – RL*)** tiếp cận bài toán ra quyết định thông qua mô hình tương tác liên tục giữa **Tác tử (*Agent*)** và **Môi trường (*Environment*)** [8]. Tại mỗi bước thời gian, tác tử quan sát trạng thái hiện tại, chọn một hành động và nhận về tín hiệu phần thưởng (*Reward*) phản ánh mức độ phù hợp của kết quả. Khi kết hợp với mạng nơ-ron sâu để xấp xỉ hàm giá trị và chính sách hành động, **Học tăng cường sâu (*Deep Reinforcement Learning – DRL*)** cho phép đối thủ tự học cách phối hợp di chuyển, giữ khoảng cách và lựa chọn chiêu thức trước nhiều tình huống liên tục của người chơi mà không cần viết hàng trăm nhánh rẽ điều kiện thủ công [3, 8]. Trong số các thuật toán DRL hiện nay, **Proximal Policy Optimization (PPO)** do Schulman và cộng sự đề xuất [6] được xem là chuẩn mực phổ biến cho bài toán điều khiển hành vi trong game nhờ sự cân bằng giữa hiệu quả mẫu, tính ổn định khi cập nhật chính sách thông qua cơ chế cắt (*clipping*) và khả năng xử lý đồng thời không gian hành động rời rạc đa nhánh.

**Bảng 1.2:** *Đối chiếu trí tuệ nhân tạo kịch bản truyền thống và Học tăng cường sâu (PPO) cho AI Trùm.*

| Tiêu chí so sánh | AI Kịch bản truyền thống (FSM / Behavior Tree / GOAP) | Học tăng cường sâu (DRL – PPO) |
| :--- | :--- | :--- |
| **Cơ chế hình thành hành vi** | Lập trình viên viết cứng tập luật, ngưỡng khoảng cách và cây điều kiện | Tác tử tự tối ưu chính sách qua hàng chục nghìn đến hàng trăm nghìn bước tương tác |
| **Khả năng thích nghi ngữ cảnh** | Giới hạn trong các kịch bản đã dự liệu; dễ bị người chơi khai thác quy luật cố định | Cao; phản ứng linh hoạt theo tổ hợp vị trí, vận tốc, hồi chiêu và trạng thái đối thủ |
| **Khả năng kiểm soát và gỡ lỗi** | Rất cao; hành vi tất định, dễ tái hiện và chỉnh sửa trực tiếp từng nhánh | Trung bình; cần kiểm soát qua thiết kế Vector Observations, Action Masking và Reward Shaping |
| **Chi phí chuẩn bị & triển khai** | Không cần giai đoạn huấn luyện; tốn công sức tinh chỉnh cây luật khi tăng số kỹ năng | Cần môi trường huấn luyện (Simulator/Bot) và tài nguyên tính toán; chạy suy luận ONNX nhẹ |
| **Độ tự nhiên & biến hóa chiến thuật** | Có xu hướng lặp mẫu sau vài lượt giao tranh nếu không viết thêm nhiều tầng ngẫu nhiên | Cao; tự hình thành nhịp vờn, dạt sườn, chọn chiêu phù hợp cự ly và trừng phạt sơ hở |

### 1.2.2. Các nghiên cứu và ứng dụng tiêu biểu của Học tăng cường trong trò chơi hành động

Trên thế giới, Học tăng cường đã được ứng dụng rộng rãi vừa làm môi trường kiểm chuẩn thuật toán vừa phục vụ sản xuất trí tuệ nhân tạo trong trò chơi. Nền tảng **Unity ML-Agents Toolkit** do Juliani và cộng sự công bố [3] đã thiết lập cầu nối chuẩn hóa giữa bộ máy vật lý – đồ họa thời gian thực của Unity và các bộ huấn luyện học sâu trên Python/PyTorch, cho phép tạo môi trường huấn luyện nhiều tác tử song song với hệ số tăng tốc thời gian cao.

Trong thể loại trò chơi đối kháng và hành động thời gian thực, nhiều hướng nghiên cứu đã khai thác DRL để giải quyết ba bài toán chính:

1. **Tối ưu hóa chiến thuật giao tranh:** Tác tử học cách kết hợp di chuyển, né tránh, giữ cự ly an toàn và tung đòn phản công dựa trên quan sát trạng thái đối thủ thay vì chỉ chạy thẳng tới mục tiêu và tấn công theo hồi chiêu.
2. **Kiểm thử tự động và cân bằng màn chơi:** Dùng tác tử RL hoặc bot thông minh đóng vai người chơi để phát hiện điểm nghẽn hình học, lỗi kẹt va chạm hoặc sự mất cân bằng sức mạnh giữa các lớp nhân vật.
3. **Điều chỉnh hành vi theo mục tiêu thiết kế (*Style-Oriented RL*):** Thay vì huấn luyện một AI "bất khả chiến bại" dựa trên phản xạ siêu phàm không thể vượt qua, các nghiên cứu hiện đại tập trung dùng định hình phần thưởng (*Reward Shaping*) [4, 8] để hướng AI tới những phong cách chiến đấu có tính giải trí cao, biết chừa khoảng trống phản công và tạo nhịp độ kịch tính phù hợp cho người chơi.

### 1.2.3. Thách thức khi đưa DRL vào trò chơi hành động thời gian thực

Dù mang lại khả năng thích nghi vượt trội, việc tích hợp DRL vào một trò chơi hành động ba chiều hoàn chỉnh vẫn đối diện ba thách thức kỹ thuật lớn:

* **Bùng nổ không gian trạng thái – hành động và chi phí huấn luyện:** Một Trùm hành động sở hữu nhiều kỹ năng với tầm đánh, thời gian hồi chiêu và điều kiện kích hoạt khác nhau, kết hợp cùng các hướng di chuyển 3D và trạng thái của người chơi (tấn công, đỡ đòn, lăn né, hồi máu). Nếu để tác tử tự do thử nghiệm các hành động vô nghĩa (chẳng hạn tung đòn cận chiến khi đang cách mục tiêu hàng chục mét, hoặc kích hoạt kỹ năng khi chưa hồi chiêu), quá trình hội tụ sẽ rất chậm và phát sinh nhiều hành vi nhiễu loạn [2].
* **Độ trễ suy luận và phụ thuộc môi trường chạy trên thiết bị người dùng cuối:** Người chơi cài đặt trò chơi trên máy tính Windows hoặc điện thoại Android không thể thiết lập môi trường Python/PyTorch đi kèm. Do đó, mô hình mạng nơ-ron sau huấn luyện bắt buộc phải được đóng gói sang định dạng chuẩn hóa như **ONNX** và thực thi suy luận cục bộ trực tiếp trong engine trò chơi (qua **Unity AI Inference** [10]) với chi phí CPU tối thiểu để không làm sụt giảm tốc độ khung hình chung.
* **Bài toán kiểm soát tính công bằng và cảm giác chiến đấu (*Game Feel*):** Một tác tử RL nếu chỉ tối ưu hóa hàm thưởng thắng/thua thuần túy rất dễ nảy sinh các hành vi phản cảm đối với trải nghiệm người chơi, chẳng hạn như lùi chạy liên tục ra rìa đấu trường để kéo giãn cự ly thụ động (*kiting*), đổi hướng di chuyển trái/phải mỗi khung hình khiến hoạt ảnh nhân vật bị giật khựng (*jittering*), hoặc lặp lại liên hoàn một chiêu tầm xa duy nhất. Việc thiết kế AI cho trò chơi hành động phong cách Souls-like đòi hỏi phải dung hòa giữa **tính thông minh thích nghi** và **tính đọc vị công bằng** (*telegraphing* và cửa sổ phản công).

---

## 1.3. Những vấn đề còn tồn tại và mục tiêu giải quyết của đề tài

Từ việc khảo sát các công trình liên quan và phân tích yêu cầu thực tế của thể loại Action RPG Roguelite, đồ án nhận diện rõ những khoảng trống kỹ thuật của các hệ thống thông thường và xác định các mục tiêu giải quyết cụ thể như sau.

### 1.3.1. Hạn chế của các hệ thống sinh nội dung tự động thông thường

Qua thực tiễn triển khai các hệ thống PCG truyền thống trong môi trường 3D, ba nhóm hạn chế phổ biến thường xuất hiện:

1. **Không gian hầm ngục phẳng một tầng đơn điệu:** Nhiều bộ sinh hầm ngục chỉ tạo các phòng hộp phẳng ở cùng một cao độ, thiếu cấu trúc phân tầng theo chiều cao (như gác lửng, ban công, cầu thang liên thông), dẫn đến trải nghiệm thị giác và chiến thuật di chuyển bị phẳng hóa.
2. **Xung đột hình học, lỗi đồng bộ lưới điều hướng (NavMesh) và suy giảm hiệu năng:** Trong quá trình sinh ngẫu nhiên, phòng thường có thể sinh quá sát hoặc đè lên khu vực cửa khởi đầu; đạo cụ trang trí đặt tụ cụm hoặc chắn ngang cửa ra vào; đặc biệt nếu lưới điều hướng **NavMesh** được nướng trước hoặc thiếu đánh dấu vật cản cho đạo cụ sinh động, quái vật sẽ đi xuyên qua bàn ghế, thùng gỗ hoặc mắc kẹt tại chân cầu thang. Bên cạnh đó, một hầm ngục quy mô lớn chứa hàng trăm nguồn sáng thời gian thực, hàng trăm mảnh đạo cụ rời rạc và gần hai trăm quái vật nếu thiếu cơ chế gộp lưới tĩnh và cắt tỉa theo cự ly sẽ gây quá tải lệnh vẽ và bóng đổ, làm suy giảm tốc độ khung hình nghiêm trọng.
3. **Mất cân bằng kinh tế và phân bổ phần thưởng:** Khi vật phẩm rơi ngẫu nhiên thiếu cơ chế trọng số theo tầng độ sâu và thiếu giới hạn chống trùng lặp chỉ số, người chơi có thể nhận trang bị quá yếu hoặc quá mạnh không tương xứng với tiến trình tầng đấu, đồng thời làm giảm giá trị đặc trưng của việc hạ gục từng loại Trùm khác nhau.

### 1.3.2. Hạn chế của trí tuệ nhân tạo Trùm trong trò chơi nhập vai hiện nay

Ở khía cạnh AI đối thủ, hai thái cực tồn tại song song trong các dự án hiện nay gồm:

1. **Trùm kịch bản cố định dễ bị khai thác quy luật và thiếu đa dạng nhịp độ:** Khi chuỗi hành động bị lập trình tuần tự, người chơi dễ dự đoán chính xác thời điểm ra đòn. Ngược lại, nếu chỉ thay thế bằng mô hình RL thuần túy thiếu ràng buộc không gian và làm mượt chuyển động, Trùm có xu hướng di chuyển giật cục, lặp lại một chiêu có lợi thế nhất hoặc chạy lùi né giao tranh.
2. **Thiếu cầu nối huấn luyện tự động hóa và đồng bộ hạ tầng đa Trùm:** Việc huấn luyện RL đòi hỏi hàng chục nghìn bước tương tác với một đối thủ có hành vi giống người chơi (tấn công, lăn né, đỡ đòn, hồi phục). Nếu phụ thuộc vào việc người thật điều khiển thủ công, quá trình thu thập kinh nghiệm sẽ rất tốn thời gian và khó lặp lại có kiểm soát. Hơn nữa, khi trò chơi sở hữu nhiều Trùm có thể hình, số kỹ năng và hoạt cảnh mở màn khác nhau, nếu thiếu một giao diện chuẩn hóa chung thì mã nguồn sẽ bị phân mảnh và khó mở rộng.

### 1.3.3. Các vấn đề trọng tâm đề tài tập trung giải quyết

Để khắc phục các hạn chế đã phân tích ở mục 1.3.1 và 1.3.2, đồ án đặt ra ba mục tiêu kỹ thuật trọng tâm trong sản phẩm **Infinite Labyrinth** (tóm tắt đối chiếu ở Bảng 1.3):

1. **Xây dựng đường ống PCG ba chiều đa tầng hoàn chỉnh và tối ưu hiệu năng:**
   * Kết hợp phân chia không gian nhị phân (BSP) có vùng đệm bảo vệ cửa khởi đầu và khu vực Đấu trường Trùm tách biệt với phân tích đồ thị theo chiều rộng (BFS) để phân loại phòng chức năng và bố trí gác lửng tầng hai kèm cầu thang né cửa.
   * Tổ chức tầng trang trí theo mô hình Facade hướng mô-đun: áp dụng vùng cấm lối đi, nhiễu liên tục Perlin cho biến thiên bề mặt, lấy mẫu đĩa Poisson cho cụm vật thể tương tác, gộp lưới tĩnh theo vật liệu và bắt buộc đồng bộ vật cản trước khi nướng lưới điều hướng NavMesh.
   * Phối hợp điều phối đội hình quái vật trên NavMesh, bể vé tấn công kép tránh áp lực hội đồng bất hợp lý, cơ chế tải màn chơi bất đồng bộ phân lát thời gian và các bộ cắt tỉa ánh sáng/tác tử theo khoảng cách nhằm duy trì tốc độ khung hình cao trên PC và tương thích di động Android.
2. **Thiết kế hệ thống trang bị ngẫu nhiên có trọng số và kinh tế phân tầng:**
   * Xây dựng cơ sở dữ liệu trang bị hướng dữ liệu kết hợp thuật toán sinh chỉ số ngẫu nhiên theo trọng số có kiểm soát chống trùng lặp và các phù phép thức tỉnh theo cấp cường hóa.
   * Liên kết chặt chẽ giữa độ sâu tầng hầm ngục, ma trận rơi đồ phân tầng, cơ chế thưởng nguyên liệu đặc thù theo từng Trùm và vòng lặp kinh tế Lò rèn – Cửa hàng – Nhiệm vụ.
3. **Thiết kế kiến trúc Boss AI phân tách Body–Brain ứng dụng PPO, Action Masking và Bot đối luyện tự động:**
   * Chuẩn hóa giao diện tương tác chung cùng kiến trúc tách biệt tầng điều khiển thể chất (*Body*) và tầng suy luận (*Brain*) cho bộ ba Trùm, bảo đảm quan sát trạng thái người chơi theo chế độ chỉ đọc và tách biệt trạng thái chiến dịch hầm ngục với môi trường huấn luyện.
   * Áp dụng hàm thưởng định hướng phong cách chiến đấu Souls-like (trừng phạt hồi máu, đón đầu nhịp né, giữ cự ly giao tranh), che chắn hành động theo tầm đánh, bộ lọc làm mượt chuyển động và giới hạn lùi chống kéo giãn cự ly thụ động.
   * Xây dựng bot đối luyện tự động không xâm lấn mã nguồn người chơi để huấn luyện song song trên nhiều đấu trường, sau đó xuất mô hình ONNX chạy suy luận độc lập trên cả Windows và Android.

**Bảng 1.3:** *Tổng hợp khoảng trống kỹ thuật hiện hữu và hướng giải quyết trong Infinite Labyrinth.*

| Vấn đề tồn tại trong hệ thống thông thường | Hướng giải quyết đề xuất trong *Infinite Labyrinth* |
| :--- | :--- |
| Hầm ngục phẳng 1 tầng đơn điệu, phòng sinh đè cửa khởi đầu | Kết hợp BSP có vùng đệm khởi đầu + phân tích đồ thị BFS để tạo gác lửng tầng 2 và đặt cầu thang né cửa |
| Đạo cụ tụ cụm đè lối đi, quái đi xuyên vật cản hoặc nghẽn khung hình ở bản đồ lớn | Vùng cấm lối đi + Poisson Disk Sampling cho cụm thùng tương tác + gộp lưới tĩnh + đánh dấu vật cản trước khi nướng NavMesh + cắt tỉa ánh sáng/AI theo cự ly |
| Trang bị rơi ngẫu nhiên mất cân bằng và thiếu động lực săn Trùm | Sinh thuộc tính ngẫu nhiên theo trọng số không hoàn lại + ma trận rơi đồ phân tầng + lõi nguyên liệu đặc thù theo từng Trùm |
| AI Trùm kịch bản dễ đoán hoặc RL thuần túy giật khựng, lặp chiêu, kéo giãn cự ly | Kiến trúc Body–Brain thống nhất, PPO kết hợp Action Masking + Reward Shaping Souls-like + làm mượt di chuyển & khóa lùi |
| Huấn luyện RL tốn công điều khiển thủ công, khó chạy độc lập đa nền tảng | Bot đối luyện tự động không xâm lấn + huấn luyện đa sàn đấu song song + xuất mô hình `.onnx` suy luận nội sinh |

Các phân tích tại Chương 1 là tiền đề để trình bày cơ sở toán học của các thuật toán PCG, mô hình Học tăng cường PPO và bộ công cụ phát triển được sử dụng trong Chương 2.

# CHƯƠNG 2: CƠ SỞ LÝ THUYẾT VÀ CÔNG NGHỆ SỬ DỤNG

Chương này trình bày hệ thống cơ sở toán học, thuật toán và nền tảng công nghệ làm tiền đề cho việc phân tích, thiết kế và triển khai trò chơi nhập vai hành động *Infinite Labyrinth*. Nội dung được chia thành ba phần chính: (1) Cơ sở lý thuyết về Sinh nội dung tự động (PCG) phục vụ kiến tạo không gian hầm ngục 3D và hệ thống trang bị ngẫu nhiên; (2) Cơ sở lý thuyết về Học tăng cường sâu (DRL) với mô hình MDP và thuật toán PPO ứng dụng cho trí tuệ nhân tạo Trùm; và (3) Công nghệ cùng bộ công cụ phát triển được tích hợp trong dự án.

---

## 2.1. Cơ sở lý thuyết về Sinh nội dung tự động (PCG)

Sinh nội dung tự động (Procedural Content Generation — PCG) được Shaker, Togelius và Nelson định nghĩa là quá trình tạo ra nội dung trò chơi (bản đồ, màn chơi, vật phẩm, nhiệm vụ, âm thanh) một cách tự động hoặc bán tự động thông qua các thuật toán máy tính thay vì thiết kế thủ công hoàn toàn [7]. Trong phát triển trò chơi nhập vai hành động (ARPG) hướng *Roguelite*, các thuật toán PCG thuộc nhóm kiến tạo (*Constructive*) và tạo-kiểm chứng (*Generate-and-Test*) giữ vai trò cốt lõi trong việc bảo đảm tính đa dạng, khả năng chơi lại lâu dài nhưng vẫn kiểm soát được tính liên thông và cân bằng trải nghiệm.

### 2.1.1. Phân chia không gian nhị phân (Binary Space Partitioning - BSP)

Phân chia không gian nhị phân (Binary Space Partitioning — BSP) là phương pháp phân hoạch không gian hình học đệ quy bằng cách chia một vùng không gian cha thành hai vùng không gian con rời nhau dọc theo một siêu phẳng (đối với không gian 2D là một đoạn thẳng đứng hoặc nằm ngang) [7]. Cấu trúc dữ liệu đại diện cho quá trình này là một cây nhị phân (*Binary Tree*), trong đó mỗi nút lưu trữ miền không gian bao ngoài `bounds` (hình chữ nhật rời rạc trên lưới), hai tham chiếu con và miền phòng thực tế `roomBounds` được khắc bên trong khi nút trở thành nút lá.

Thuật toán phân hoạch BSP vận hành qua ba pha tuần tự:

1. **Pha 1 — Chia đệ quy không gian (*Recursive Space Partitioning*):** Bắt đầu từ nút gốc biểu diễn vùng không gian khả dụng của hầm ngục. Tại mỗi nút có kích thước $(w, h)$, hướng cắt được lựa chọn theo tỷ lệ khung hình để tránh tạo ra các vùng quá thuôn dài (ưu tiên cắt dọc nếu chiều rộng vượt trội chiều cao, ưu tiên cắt ngang trong trường hợp ngược lại, hoặc chọn ngẫu nhiên nếu cân đối). Vị trí đường cắt được lấy mẫu trong khoảng hợp lệ bảo đảm hai vùng con đều đạt kích thước nút tối thiểu $S_{\min}$. Quá trình đệ quy dừng khi không thể chia đôi mà vẫn thỏa $S_{\min}$, hoặc dừng sớm theo xác suất nhằm tạo ra sự đa dạng giữa phòng lớn và phòng nhỏ.
2. **Pha 2 — Khắc phòng tại các nút lá (*Leaf Room Carving*):** Với mỗi nút lá, thuật toán sinh một hình chữ nhật phòng `roomBounds` nằm hoàn toàn bên trong `bounds`, cách biên tối thiểu một khoảng đệm an toàn. Nhờ tính phân hoạch rời rạc của cây BSP, mọi cặp phòng được sinh ra từ các nút lá khác nhau bảo đảm tính bất biến không chồng lấn:
   $$\forall i \neq j,\quad \text{roomBounds}_i \cap \text{roomBounds}_j = \emptyset$$
3. **Pha 3 — Kết nối hành lang theo cây phân cấp (*Hierarchical Corridor Linking*):** Nhằm bảo đảm toàn bộ đồ thị phòng là một thành phần liên thông duy nhất, thuật toán duyệt cây BSP theo thứ tự hậu tự (*bottom-up*). Tại mỗi nút trong, hai cây con trái và phải đã liên thông nội bộ; do đó chỉ cần tạo một hành lang nối một phòng thuộc nhánh trái với một phòng thuộc nhánh phải. Thay vì nối tâm hình học (dễ sinh hành lang dài cắt chéo rối rắm), việc chọn cặp phòng lá **gần đường biên cắt chung nhất** giúp hành lang ngắn gọn, nối thẳng khi có giao thoa tọa độ hoặc bẻ góc chữ L/Z khi lệch trục.

```mermaid
flowchart TD
    Root["Nút Gốc BSP (Vùng Hầm Ngục Chính)"] --> Left1["Nhánh Con Trái (Cắt Dọc / Ngang)"]
    Root --> Right1["Nhánh Con Phải (Cắt Dọc / Ngang)"]
    Left1 --> Leaf1["Nút Lá 1 -> Phòng R1"]
    Left1 --> Leaf2["Nút Lá 2 -> Phòng R2"]
    Right1 --> Leaf3["Nút Lá 3 -> Phòng R3"]
    Right1 --> Right2["Nhánh Con Sâu Hơn"]
    Right2 --> Leaf4["Nút Lá 4 -> Phòng R4"]
    Right2 --> Leaf5["Nút Lá 5 -> Phòng R5"]
    Leaf1 -. "Hành lang cấp 1" .-> Leaf2
    Leaf4 -. "Hành lang cấp 1" .-> Leaf5
    Leaf3 -. "Hành lang cấp 2" .-> Leaf4
    Left1 -. "Hành lang cấp 3 (nối cặp phòng gần biên cắt)" .-> Right1
```
*Hình 2.1: Cấu trúc cây phân chia không gian nhị phân (BSP) và cơ chế kết nối hành lang phân cấp từ dưới lên.*

Ưu điểm nổi bật của BSP trong thiết kế hầm ngục 3D là tính xác định cao về ranh giới hình học, dễ dàng khoanh vùng tách biệt khu vực đặc biệt (như vùng Đấu trường Trùm và vùng đệm phòng Khởi đầu) ngay từ nút gốc trước khi chia nhỏ khu vực hầm ngục chính, đồng thời bảo toàn 100% tính liên thông ngay sau khi sinh mà không cần các bước sửa lỗi hình học phức tạp.

### 2.1.2. Phân tích đồ thị và duyệt theo chiều rộng (BFS)

Sau khi pha BSP hoàn tất việc đặt các phòng và đào hành lang trên lưới 2D, cấu trúc không gian hầm ngục được trừu tượng hóa thành một đồ thị vô hướng đơn $G = (V, E)$, trong đó tập đỉnh $V$ tương ứng với tập các phòng và cạnh $(u, v) \in E$ biểu diễn kết nối thông thương trực tiếp qua hành lang (bao gồm cả hành lang thẳng, chữ L hoặc chữ Z) giữa phòng $u$ và phòng $v$.

Trên cơ sở đồ thị $G = (V, E)$, thuật toán **Duyệt theo chiều rộng (Breadth-First Search — BFS)** xuất phát từ đỉnh phòng khởi đầu $v_{\text{start}}$ tính toán khoảng cách bước tối thiểu $d(v)$ từ $v_{\text{start}}$ đến mọi đỉnh $v$ bằng hàng đợi FIFO với độ phức tạp tuyến tính $O(|V| + |E|)$ [7]:
$$d(v_{\text{start}}) = 0, \qquad d(v) = \min_{p: v_{\text{start}} \leadsto v} |p|$$

Việc kết hợp khoảng cách đồ thị $d(v)$ từ BFS, mảng truy vết cha và bậc đỉnh $\deg(v)$ cho phép phân bổ các phòng chức năng có cơ sở cấu trúc: (1) nhận diện các phòng **nhánh cụt** ($\deg(v) \le 1$) để đặt phòng lấy Chìa khóa ở nhánh cụt sâu nhất và phân bổ phòng Kho báu; (2) truy vết phòng tiền sảnh ngay trước Đấu trường Trùm và xác nhận $100\%$ tính liên thông toàn bản đồ.

### 2.1.3. Nhiễu Perlin (Perlin Noise) và lấy mẫu đĩa Poisson (Poisson Disk Sampling)

#### Nhiễu Perlin (Perlin Noise) trong biến thiên bề mặt

Khác với nhiễu trắng (*White Noise*) lấy mẫu ngẫu nhiên độc lập ở từng ô khiến bề mặt bị loang lổ rời rạc, **Nhiễu Perlin** do Ken Perlin đề xuất [5] là một hàm nhiễu gradient giả ngẫu nhiên liên tục và mượt trong không gian. Tại mỗi đỉnh lưới nguyên bao quanh điểm lấy mẫu, hàm tính tích vô hướng giữa vector gradient giả ngẫu nhiên và vector độ lệch, rồi nội suy mượt bằng đa thức bậc cao để thu được giá trị thuộc đoạn $[0, 1]$. Nhờ tính liên kết không gian (*spatial coherence*), các điểm kề nhau có giá trị nhiễu gần nhau, giúp biến thể vật liệu (gạch nguyên, gạch nứt, gạch rêu phong) kết tụ thành từng mảng tự nhiên khi ánh xạ qua công thức rời rạc hóa với $M$ mẫu sàn:
$$k(x, y) = \text{clamp}\!\left(\left\lfloor \text{PerlinNoise}\big((x + x_{\text{off}}) s,\ (y + y_{\text{off}}) s\big) \cdot M \right\rfloor,\ 0,\ M - 1\right)$$

#### Thuật toán Bridson (*Poisson Disk Sampling*) và vùng cấm

Khi rải vật thể tự do trên mặt sàn (như các cụm thùng gỗ tương tác), phân phối ngẫu nhiên đều (*Uniform Random*) dễ tạo cụm dày hoặc chồng lấn lên nhau. Thuật toán **Poisson Disk Sampling** theo phương pháp **Bridson (2007)** [1] sinh tập điểm $\mathcal{P} = \{p_1, p_2, \dots\} \subset \Omega$ thỏa mãn điều kiện khoảng cách tối thiểu $r > 0$ (*blue-noise property*):
$$\forall p_i, p_j \in \mathcal{P},\ i \neq j:\quad \|p_i - p_j\|_2 \ge r$$

Thuật toán Bridson đạt độ phức tạp tuyến tính $O(N)$ theo số điểm sinh ra nhờ hai cấu trúc dữ liệu:

1. **Lưới không gian phụ trợ (*Background Grid*):** Miền chữ nhật cần lấy mẫu được chia thành các ô vuông cạnh $c = \frac{r}{\sqrt{2}}$. Vì đường chéo mỗi ô bằng $c\sqrt{2} = r$, mỗi ô chứa **tối đa một điểm**; khi kiểm tra ứng viên mới chỉ cần xét cửa sổ lân cận $5 \times 5$ ô xung quanh với chi phí $O(1)$.
2. **Danh sách kích hoạt (*Active List*):** Tìm một điểm mầm hợp lệ thỏa mãn vị từ ràng buộc ngữ cảnh `isPositionAllowed` để đưa vào $\mathcal{P}$ và `activeList`. Ở mỗi vòng lặp, chọn ngẫu nhiên một điểm $p$ trong `activeList` và thử tối đa $k$ ứng viên $q$ trong vành khuyên $[r, 2r]$ quanh $p$:
   $$q = p + \rho \begin{pmatrix} \cos \theta \\ \sin \theta \end{pmatrix}, \qquad \theta \sim \mathcal{U}(0, 2\pi),\quad \rho \sim \mathcal{U}(r, 2r)$$
   Nếu $q$ nằm trong biên, thỏa mãn vị từ không nằm trong vùng cấm lối đi (`forbiddenTiles` gồm cửa phòng, trục nối tâm phòng và chân cầu thang) và cách các điểm lân cận ít nhất $r$, điểm $q$ được chấp nhận; ngược lại sau $k$ lần thử không thành công, $p$ bị loại khỏi `activeList`.

| Tiêu chí so sánh | Phân bố ngẫu nhiên đều (*Uniform Random*) | Lưới nhiễu (*Jittered Grid*) | Thuật toán Bridson (*Poisson Disk Sampling*) [1] |
| :--- | :--- | :--- | :--- |
| **Khoảng cách tối thiểu $r$** | Không bảo đảm; dễ chồng lấn | Có giới hạn nhưng vẫn có thể sát mép ô | Bảo đảm tuyệt đối $\|p_i - p_j\|_2 \ge r$ |
| **Tính tự nhiên (Blue Noise)** | Kém; xuất hiện cụm dày và khoảng trống lớn | Trung bình; lộ cấu trúc hàng cột nhân tạo | Cao; phân bố đồng đều nhưng không có quy luật lưới |
| **Độ phức tạp tính toán** | $O(N)$ | $O(N)$ | $O(N)$ nhờ lưới phụ trợ $c = r/\sqrt{2}$ kiểm tra $O(1)$ |
| **Tích hợp ràng buộc vùng cấm** | Dễ loại bỏ nhưng dễ thiếu mật độ | Khó cân bằng khi khuyết nhiều ô | Tự nhiên qua vị từ `isPositionAllowed(q)` |

*Bảng 2.1: So sánh các phương pháp phân bố điểm không gian 2D trong sinh đạo cụ tự động.*

### 2.1.4. Sinh thuộc tính ngẫu nhiên theo trọng số (Weighted Random Sampling)

Trong trò chơi nhập vai, để tránh hiện tượng các chỉ số hiếm xuất hiện tràn lan làm mất cân bằng kinh tế, mỗi thuộc tính ứng viên $i \in \mathcal{A}$ được gán một trọng số dương $w_i > 0$. Khi một trang bị cần sinh nhiều dòng phụ (*sub-stats*) khác nhau mà không được trùng lặp loại chỉ số trên cùng một món đồ, bài toán trở thành **lấy mẫu ngẫu nhiên không hoàn lại theo trọng số (*Weighted Random Sampling Without Replacement*)**.

Gọi $\mathcal{A}_t$ là tập ứng viên còn khả dụng ở bước chọn thứ $t \in \{1, \dots, m\}$ (đã loại trừ các thuộc tính trùng với dòng chính nếu có). Với tổng trọng số động $W_t = \sum_{j \in \mathcal{A}_t} w_j$, thuật toán lấy mẫu $u \sim \mathcal{U}[0, W_t)$ và quét tổng tích lũy (*Roulette Wheel Selection*) để chọn phần tử $i^* \in \mathcal{A}_t$ với xác suất có điều kiện:
$$P(X_t = i \mid \mathcal{A}_t) = \frac{w_i}{W_t} = \frac{w_i}{\sum_{j \in \mathcal{A}_t} w_j}$$
Sau khi chọn được $i^*$, phần tử này bị loại khỏi tập ứng viên ($\mathcal{A}_{t+1} = \mathcal{A}_t \setminus \{i^*\}$) trước bước rút kế tiếp. Cơ chế này được áp dụng trong đồ án cho cả việc sinh dòng phụ trang bị nhiều tầng độ hiếm lẫn lựa chọn biến thể thùng gỗ tương tác (thông số chi tiết trình bày ở Chương 3).

---

## 2.2. Cơ sở lý thuyết về Học tăng cường và thuật toán PPO

Khác với AI kịch bản truyền thống dựa trên luật cứng (*FSM*, *Behavior Tree*), Học tăng cường (Reinforcement Learning — RL) cho phép một tác tử (*Agent*) tự học chiến lược ra quyết định tối ưu thông qua tương tác thử-và-sai liên tục với môi trường để tối đa hóa tổng phần thưởng kỳ vọng dài hạn [8]. Khi kết hợp với mạng nơ-ron sâu làm bộ xấp xỉ hàm, Học tăng cường sâu (Deep Reinforcement Learning — DRL) có khả năng xử lý các không gian trạng thái liên tục nhiều chiều trong game hành động thời gian thực.

### 2.2.1. Quá trình quyết định Markov (MDP)

Bài toán ra quyết định tuần tự của một tác tử AI được hình thức hóa bằng **Quá trình quyết định Markov (Markov Decision Process — MDP)**, ký hiệu bởi bộ năm $(S, A, P, R, \gamma)$ [8]:

- **Không gian trạng thái $S$ (*State Space*):** Tập hợp tất cả các trạng thái mô tả môi trường tại thời điểm $t$. Trong môi trường 3D quan sát cục bộ, tác tử nhận vector quan sát liên tục $s_t \in \mathbb{R}^d$ (*Vector Observations*) đã được chuẩn hóa về đoạn $[-1, 1]$ hoặc $[0, 1]$ phản ánh thông tin hình học tương đối, hồi chiêu kỹ năng, trạng thái hành động đối thủ và cảm biến khoảng cách vật cản.
- **Không gian hành động $A$ (*Action Space*):** Để điều khiển đồng thời di chuyển chiến thuật, chọn kỹ năng và biến thiên nhịp đánh, không gian hành động được thiết kế dưới dạng **rời rạc đa nhánh (*Multi-Discrete Action Space*)**:
  $$A = \mathcal{A}^{(0)} \times \mathcal{A}^{(1)} \times \mathcal{A}^{(2)}$$
  tương ứng với nhánh di chuyển chiến thuật, nhánh lựa chọn kỹ năng tấn công và nhánh điều chỉnh nhịp ra đòn (cấu hình số chiều cụ thể cho từng Trùm được đặc tả ở Chương 3).
- **Hàm chuyển trạng thái $P(s_{t+1} \mid s_t, a_t)$:** Xác suất môi trường chuyển từ trạng thái $s_t$ sang $s_{t+1}$ khi tác tử thực hiện hành động $a_t$, phản ánh động lực học vật lý của engine trò chơi và phản ứng không tất định của người chơi hoặc đối thủ mô phỏng.
- **Hàm phần thưởng $R(s_t, a_t, s_{t+1})$:** Tín hiệu phản hồi vô hướng $r_t \in \mathbb{R}$ đo lường mức độ hiệu quả tức thời của hành động.
- **Hệ số chiết khấu $\gamma \in [0, 1)$ (*Discount Factor*):** Quy định mức độ ưu tiên giữa phần thưởng tức thời và phần thưởng tương lai. Giá trị tổng phần thưởng chiết khấu (*Return*) tính từ bước $t$ là:
  $$G_t = \sum_{k=0}^{\infty} \gamma^k r_{t+k+1}$$

Mục tiêu của tác tử là tìm ra chính sách ngẫu nhiên tham số hóa $\pi_\theta(a \mid s)$ sao cho cực đại hóa kỳ vọng Return:
$$J(\theta) = \mathbb{E}_{\tau \sim \pi_\theta} \left[ \sum_{t=0}^{\infty} \gamma^t r_t \right]$$
Với không gian hành động rời rạc đa nhánh gồm $M$ nhánh độc lập có điều kiện theo trạng thái $s_t$, mạng Actor đầu ra các phân phối xác suất cho từng nhánh và xác suất đồng thời của bộ hành động $a_t = (a_t^{(0)}, \dots, a_t^{(M-1)})$ được tính bởi:
$$\pi_\theta(a_t \mid s_t) = \prod_{k=0}^{M-1} \pi_\theta^{(k)}\!\left(a_t^{(k)} \mid s_t\right)$$

Hai hàm giá trị cốt lõi hỗ trợ đánh giá chính sách gồm **hàm giá trị trạng thái** $V^\pi(s) = \mathbb{E}_\pi[G_t \mid S_t = s]$, **hàm giá trị hành động** $Q^\pi(s, a) = \mathbb{E}_\pi[G_t \mid S_t = s, A_t = a]$, và **hàm lợi thế** (*Advantage Function*):
$$A^\pi(s, a) = Q^\pi(s, a) - V^\pi(s)$$
biểu thị mức độ tốt hơn (hoặc tệ hơn) của hành động $a$ so với giá trị trung bình của chính sách hiện tại ở trạng thái $s$.

### 2.2.2. Thuật toán Proximal Policy Optimization (PPO)

Các thuật toán Policy Gradient cổ điển (như REINFORCE) thường gặp hiện tượng phương sai ước lượng lớn và bước cập nhật tham số quá mạnh khiến chính sách bị sụp đổ (*policy collapse*) nếu tốc độ học không được kiểm soát chặt chẽ. Thuật toán **Proximal Policy Optimization (PPO)** do Schulman và cộng sự đề xuất (2017) [6] khắc phục nhược điểm này bằng kiến trúc **Actor–Critic** kết hợp cơ chế cắt tỉ lệ xác suất đơn giản nhưng ổn định cao, kế thừa tư tưởng vùng tin cậy từ phương pháp tối ưu chính sách vùng tin cậy (*TRPO*) mà không cần tính ma trận Hessian bậc hai tốn kém.

#### Kiến trúc Actor–Critic và Ước lượng lợi thế tổng quát (GAE)

Trong PPO, tác tử sử dụng hai thành phần mạng nơ-ron:
- **Actor ($\pi_\theta(a \mid s)$):** Nhận vector quan sát $s_t$, xuất ra phân phối xác suất trên các nhánh hành động rời rạc.
- **Critic ($V_\phi(s)$):** Ước lượng giá trị kỳ vọng của trạng thái $s_t$ nhằm làm đường cơ sở (*baseline*) giảm phương sai cho quá trình cập nhật Actor.

Để dung hòa giữa độ chệch (*bias*) và phương sai (*variance*) khi ước lượng hàm lợi thế $\hat{A}_t$, PPO sử dụng **Generalized Advantage Estimation — GAE($\lambda$)**. Trước hết, sai số sai phân thời gian (*TD-error*) tại bước $t$ là $\delta_t = r_t + \gamma V_\phi(s_{t+1}) - V_\phi(s_t)$, từ đó ước lượng lợi thế tổng quát được tính lũy tiến theo phần dư chiết khấu mũ:
$$\hat{A}_t^{\text{GAE}(\gamma, \lambda)} = \sum_{l=0}^{T-t-1} (\gamma \lambda)^l \delta_{t+l}$$
Khi $\lambda = 0$, GAE quy về ước lượng một bước có phương sai thấp nhưng độ chệch phụ thuộc Critic; khi $\lambda = 1$, GAE tiến tới ước lượng Monte Carlo không chệch nhưng phương sai cao.

#### Hàm mục tiêu cắt (Clipped Surrogate Objective)

Ký hiệu tỉ lệ xác suất giữa chính sách mới $\pi_\theta$ và chính sách cũ thu thập dữ liệu $\pi_{\theta_{\text{old}}}$ tại bước $t$ là $r_t(\theta) = \frac{\pi_\theta(a_t \mid s_t)}{\pi_{\theta_{\text{old}}}(a_t \mid s_t)}$. Hàm mục tiêu cắt của PPO (*Clipped Surrogate Objective*) được định nghĩa như sau [6]:
$$L^{CLIP}(\theta) = \hat{\mathbb{E}}_t \left[ \min\left(r_t(\theta)\hat{A}_t,\ \text{clip}(r_t(\theta), 1-\epsilon, 1+\epsilon)\hat{A}_t\right) \right]$$
trong đó hàm $\text{clip}(\cdot, 1-\epsilon, 1+\epsilon)$ chặn tỉ lệ $r_t(\theta)$ trong vùng tin cậy $[1 - \epsilon, 1 + \epsilon]$ để ngăn bước cập nhật thay đổi phân phối hành động quá đột ngột khi $\hat{A}_t > 0$ hoặc xóa sổ quá mức các hành động khi $\hat{A}_t < 0$. Hàm mục tiêu tối ưu hóa tổng hợp cho cả Actor và Critic trong một chu kỳ cập nhật bao gồm ba thành phần:
$$L^{PPO}(\theta, \phi) = \hat{\mathbb{E}}_t \left[ L_t^{CLIP}(\theta) - c_1 L_t^{VF}(\phi) + \beta S[\pi_\theta](s_t) \right]$$
với $L_t^{VF}(\phi) = \left(V_\phi(s_t) - V_t^{\text{target}}\right)^2$ là hàm mất mát giá trị của Critic, $S[\pi_\theta](s_t) = -\sum_a \pi_\theta(a \mid s_t) \ln \pi_\theta(a \mid s_t)$ là phần thưởng Entropy khuyến khích khám phá, và $\beta$ là hệ số điều chỉnh Entropy. Trong quá trình triển khai, ngưỡng cắt $\epsilon$ giữ ổn định cập nhật, hệ số chiết khấu $\gamma$ cân bằng mục tiêu dài hạn, $\lambda$ điều phối GAE và `num_epoch` nhỏ trên bộ đệm kinh nghiệm giúp tránh hiện tượng quá khớp (*overfitting*) vào dữ liệu cũ (bộ siêu tham số cấu hình cụ thể của dự án được trình bày ở Chương 4).

```mermaid
flowchart LR
    Env["Môi trường Game (Vector Obs s_t, Action Mask m_t)"] -->|s_t, r_t| Buffer["Bộ đệm Trải nghiệm (Rollout Buffer)"]
    Buffer -->|Tính GAE A_t & Return| Update["Cập nhật PPO (Clipped Surrogate Objective)"]
    Update -->|Cập nhật trọng số theta| Actor["Mạng Actor (pi_theta)"]
    Update -->|Cập nhật trọng số phi| Critic["Mạng Critic (V_phi)"]
    Actor -->|Chính sách pi_theta_old + Mask| Env
```
*Hình 2.2: Chu trình tương tác MDP và cập nhật Actor–Critic theo thuật toán PPO.*

### 2.2.3. Định hình phần thưởng (Reward Shaping) và Che chắn hành động (Action Masking)

#### Định hình phần thưởng (Reward Shaping)

Trong bài toán chiến đấu hành động kiểu *Souls-like*, nếu chỉ cấp phần thưởng thưa (*sparse reward*) ở cuối hiệp đấu (thắng/thua), tác tử sẽ tốn rất nhiều bước thử sai ngẫu nhiên để tự khám phá các kỹ thuật chiến thuật tinh tế như giữ cự ly vờn, trừng phạt hồi máu hay đón đầu nhịp né. **Định hình phần thưởng (*Reward Shaping*)** bổ sung hàm thưởng trung gian $F(s_t, a_t, s_{t+1})$ vào phần thưởng môi trường gốc để tạo hàm thưởng định hướng $R' = R + F$.

Về mặt lý thuyết, Ng, Harada và Russell (1999) [4] đã chứng minh định lý bất biến chính sách đối với *Potential-Based Reward Shaping*: nếu $F(s, a, s') = \gamma \Phi(s') - \Phi(s)$ với $\Phi: S \to \mathbb{R}$ là một hàm thế năng bị chặn, thì chính sách tối ưu $\pi^*$ của MDP mới trùng khít với chính sách tối ưu của MDP gốc. Trong thực hành thiết kế AI trò chơi, thành phần thưởng/phạt thế năng theo khoảng cách được kết hợp cùng các phần thưởng ngữ nghĩa theo sự kiện chiến đấu nhằm định hướng phong cách giao tranh mà vẫn cân bằng tỷ trọng với phần thưởng kết thúc trận để ngăn hiện tượng *reward hacking* (chi tiết bảng hàm thưởng cho Bộ ba Trùm trình bày ở Chương 3).

#### Che chắn hành động (Action Masking)

Trong các bài toán có không gian hành động rời rạc đa nhánh, nhiều hành động là bất hợp lệ tại một số trạng thái cụ thể — chẳng hạn chọn tung chiêu khi kỹ năng đang hồi chiêu, chọn đòn cận chiến khi mục tiêu ở xa hoặc tiếp tục đi lùi khi đã vượt quá tầm chiến đấu. Nếu chỉ phạt qua hàm thưởng, quá trình khám phá sẽ lãng phí mẫu và mô hình vẫn có xác suất nhỏ chọn hành động vô hiệu ở giai đoạn suy luận [2].

Cơ chế **Che chắn hành động (*Invalid Action Masking*)** [2, 3] xử lý trực tiếp trên vector logit đầu ra $z$ của mạng Actor. Tại mỗi bước quyết định $t$, môi trường cung cấp mặt nạ nhị phân $m(s_t) \in \{0, 1\}^{|\mathcal{A}^{(k)}|}$ cho từng nhánh hành động $k$ ($m(s_t, a_i) = 1$ nếu hợp lệ và $0$ nếu bị khóa). Trước khi qua hàm Softmax, các hành động bị che được gán giá trị logit tiến tới $-\infty$:
$$z'_i = \begin{cases} z_i, & \text{nếu } m(s_t, a_i) = 1 \\ -\infty, & \text{nếu } m(s_t, a_i) = 0 \end{cases}$$
Khi qua Softmax, xác suất thực thi của mọi hành động bị che bằng $0$ tuyệt đối, đồng thời khối lượng xác suất được tái chuẩn hóa trên tập hành động hợp lệ $\mathcal{A}_{\text{valid}}(s_t) = \{a_i : m(s_t, a_i) = 1\}$:
$$\pi'_\theta(a_i \mid s_t) = \frac{m(s_t, a_i) \exp(z_i)}{\sum_{a_j \in \mathcal{A}^{(k)}} m(s_t, a_j) \exp(z_j)}$$

Trong thuật toán PPO, mặt nạ $m(s_t)$ được lưu lại cùng quỹ đạo trải nghiệm để bước tính gradient của chính sách mới và Entropy chỉ tích hợp trên tập hành động hợp lệ $\mathcal{A}_{\text{valid}}(s_t)$, bảo đảm tính đúng đắn toán học của gradient chính sách [2, 10].

---

## 2.3. Công nghệ và công cụ phát triển

Việc hiện thực hóa đồng thời một đường ống PCG 3D phức tạp và ba mô hình Boss học tăng cường chạy thời gian thực trên cả máy tính cá nhân (Windows) và thiết bị di động (Android) đòi hỏi một ngăn xếp công nghệ đồng bộ, tối ưu hiệu năng kết xuất và hỗ trợ suy luận mạng nơ-ron đa nền tảng.

### 2.3.1. Unity Engine (`6000.5.8f1`) và Universal Render Pipeline (`URP 17.5.0`)

Trò chơi được phát triển trên **Unity 6 (`6000.5.8f1`)** sử dụng ngôn ngữ lập trình C# [9]. Kiến trúc dự án khai thác triệt để mô hình lập trình hướng thành phần (*Component-Based Architecture*) kết hợp mẫu thiết kế hướng dữ liệu qua `ScriptableObject` để tách bạch dữ liệu cân bằng game (trang bị, công thức chế tạo, bảng nâng cấp, nhiệm vụ) khỏi mã nguồn điều khiển.

Ở tầng đồ họa, dự án sử dụng **Universal Render Pipeline (`com.unity.render-pipelines.universal` phiên bản `17.5.0`)** thay cho Built-in Render Pipeline nhằm tối ưu hóa băng thông dựng hình trên cả PC lẫn phần cứng di động [9]:

1. **SRP Batcher và Gộp lưới động (`Mesh Combining`):** Toàn bộ các vật liệu trong hầm ngục tương thích với SRP Batcher (`m_UseSRPBatcher: 1`), giảm thiểu chi phí chuyển đổi trạng thái shader giữa các Draw Call. Kết hợp với kỹ thuật `Mesh.CombineMeshes` sử dụng bộ chỉ mục 32-bit (`IndexFormat.UInt32`) trong `DungeonRenderer` và `DungeonStaticPropCombiner`, toàn bộ hình học tĩnh (sàn, tường, trần, nội thất) trong mỗi phòng được gộp theo từng vật liệu thành một Draw Call duy nhất.
2. **Chiếu sáng và Bản đồ bóng (*Lighting & Shadow Atlas*):** Hệ thống ánh sáng thời gian thực cấu hình tách biệt hai hồ sơ chất lượng độc lập trong `Assets/Settings/`:
   - **`PC_RPAsset`:** Kích hoạt đổ bóng đèn chính độ phân giải `2048`, 2 tầng phân cấp bóng, hỗ trợ đổ bóng cho đèn phụ điểm trên Atlas `4096×4096` với chất lượng lọc mềm `SoftShadows`.
   - **`Mobile_RPAsset`:** Giảm độ phân giải bóng đèn chính xuống `1024`, tắt hoàn toàn đổ bóng đèn phụ và `SoftShadows` nhằm loại bỏ gánh nặng Shadow Pass cho hơn một trăm ngọn đuốc hầm ngục trên GPU di động, đồng thời bật `UseAdaptivePerformance` và sử dụng `RenderScale` thích ứng khi xuất bản Android.

### 2.3.2. Unity ML-Agents (`4.1.0`), Python/PyTorch và Unity AI Inference (`2.6.1`)

Hệ sinh thái huấn luyện và triển khai trí tuệ nhân tạo của dự án được kết nối qua ba lớp công nghệ chuẩn hóa trong `Packages/manifest.json` và môi trường Python bên ngoài:

- **Tầng giao tiếp môi trường Unity (`com.unity.ml-agents` phiên bản `4.1.0`):** Cung cấp lớp cơ sở `Agent`, bộ điều phối `Academy`, `DecisionRequester`, cùng các giao diện thu thập cảm biến `VectorSensor` và che chắn hành động `IDiscreteActionMask` [3, 10]. Trong giai đoạn huấn luyện, `Academy` giao tiếp hai chiều với tiến trình Python bên ngoài thông qua giao thức **gRPC**, gửi vector quan sát và phần thưởng theo từng bước quyết định, đồng thời nhận lại bộ hành động rời rạc để điều khiển nhân vật Boss trên nhiều sàn đấu song song với tốc độ thời gian được đẩy nhanh (`time-scale`).
- **Tầng huấn luyện Python (`mlagents 1.1.0` / PyTorch `2.2.2+cpu`):** Tiếp nhận dữ liệu kinh nghiệm từ Unity, xây dựng đồ thị tính toán mạng nơ-ron đa lớp (MLP), tính toán GAE($\lambda$) và tối ưu hóa hàm mục tiêu cắt PPO [6] trên CPU qua thư viện PyTorch `2.2.2+cpu`. Các tệp nhật ký huấn luyện (`training_status.json` và chuỗi sự kiện TensorBoard `events.out.tfevents.*`) lưu giữ lịch sử hội tụ của từng đợt chạy.
- **Tầng suy luận nhúng trong game (`com.unity.ai.inference` phiên bản `2.6.1`):** Khi huấn luyện đạt mục tiêu, trình huấn luyện Python xuất trọng số mạng Actor sang định dạng mở **ONNX** (`.onnx`). Trong Unity `6000.5.8f1`, gói `com.unity.ml-agents 4.1.0` tích hợp trực tiếp với bộ máy suy luận **`Unity AI Inference (2.6.1)`** [10] để biên dịch và thực thi đồ thị ONNX ở chế độ `Inference Only` ngay trên thiết bị người chơi, loại bỏ hoàn toàn sự phụ thuộc vào môi trường Python hoặc PyTorch trong bản phát hành cuối cùng (`.exe` và `.apk`).

```mermaid
flowchart LR
    subgraph TrainPhase ["Giai đoạn Huấn luyện (Training Environment)"]
        UnityEnv["Unity Editor Multi-Arena (com.unity.ml-agents 4.1.0)"] <-->|gRPC: Obs, Reward / Actions| PyTrainer["Python Trainer (mlagents 1.1.0 + PyTorch 2.2.2+cpu)"]
        PyTrainer -->|Ghi log & Checkpoint| TB["TensorBoard & .pt Checkpoints"]
        PyTrainer -->|Xuất mô hình| ONNX["Tệp trọng số .onnx (Actor Network)"]
    end
    subgraph BuildPhase ["Giai đoạn Phát hành (Standalone Build PC / Android)"]
        ONNX -->|Nhúng vào BehaviorParameters| Inference["Unity AI Inference 2.6.1 (Inference Only)"]
        Inference -->|Forward Pass thời gian thực| BossCtrl["*Controller (Hành vi Boss trong Dungeon)"]
    end
```
*Hình 2.3: Luồng quy trình từ huấn luyện PPO bằng Python/PyTorch đến suy luận độc lập qua ONNX và Unity AI Inference.*

### 2.3.3. Các hệ thống phụ trợ

Bên cạnh các trụ cột PCG, DRL và URP, dự án tích hợp bốn hệ thống phụ trợ quan trọng nhằm hoàn thiện tính năng kỹ thuật của một sản phẩm ARPG hoàn chỉnh:

1. **Điều hướng động với `Unity AI Navigation (2.0.14)`:** Do địa hình hầm ngục được sinh ngẫu nhiên trong thời gian chạy (*runtime*), lưới tìm đường không thể dựng sẵn từ Editor. Hệ thống sử dụng `NavMeshSurface` gắn trên đối tượng cha hầm ngục, cấu hình thu thập `PhysicsColliders` thuộc các layer sàn (`Layer 10`), tường/vật cản (`Layer 7`), vật thể phá được (`Layer 8`) và đạo cụ tĩnh (`Layer 0`). Các cụm đạo cụ sau khi gộp mesh được tự động gắn `NavMeshModifier` với thiết lập `overrideArea = true, area = 1 (Not Walkable)` trước khi gọi `navMeshSurface.BuildNavMesh()`, bảo đảm NavMesh tự động đục lỗ tránh vật cản và kết nối liền mạch từ sàn tầng trệt qua cầu thang lên gác lửng tầng 2.
2. **Hệ thống nhập liệu đa nền tảng `Unity Input System (1.20.0)`:** Thay thế cơ chế đọc phím cứng truyền thống bằng kiến trúc sự kiện và thiết bị trừu tượng hóa của `com.unity.inputsystem 1.20.0`, cho phép đồng bộ cùng một lõi điều khiển nhân vật (`PlayerController`, `PlayerCombat`) cho cả bàn phím/chuột trên PC lẫn hệ thống Joystick ảo và nút cảm ứng đa điểm trên Android, đồng thời hỗ trợ chế độ kiểm thử thủ công `Heuristic` cho các Agent.
3. **Mô phỏng vật lý vải thứ cấp với `SpringBone (1.1.0-preview)`:** Đối với các nhân vật Trùm dạng kiếm sĩ có tà áo choàng và đuôi tóc dài (`Red Ignis` và `Darkness Ignis`), dự án tích hợp gói `com.unity.springbone` phiên bản `1.1.0-preview` (kế thừa `ForceProvider` trong `IgnisClothMotionBase`) kết hợp thành phần `SimpleSpringBone` cho các chuỗi xương phụ trợ. Hệ thống giải phương trình tích phân Verlet theo bước thời gian cố định $60\text{ Hz}$ kèm lực đàn hồi, lực cản (*drag*), trọng lực và các collider giải phẫu chống xuyên thân, mang lại chuyển động vải tự nhiên theo từng cú vung kiếm và bước di chuyển mà không tiêu tốn chi phí giải lưới Cloth đầy đủ.
4. **Tuần tự hóa dữ liệu lưu trữ JSON (`SaveData` / `SaveManager`):** Tiến trình người chơi (ngày hiện tại, tầng hầm ngục, cấp độ, kinh nghiệm, điểm tiềm năng, vàng, 30 ô túi đồ cùng dữ liệu `EquipmentAffixData` của từng trang bị, và trạng thái chuỗi nhiệm vụ) được ánh xạ thành cấu trúc `[Serializable]` trong `SaveData.cs` và chuyển đổi thành chuỗi JSON gọn nhẹ qua `UnityEngine.JsonUtility` (`com.unity.modules.jsonserialize`), lưu an toàn xuống vùng nhớ bền vững `Application.persistentDataPath/savegame.json` trên cả Windows và Android.

Bảng 2.2 tổng hợp toàn bộ ngăn xếp công nghệ và phiên bản thực tế được xác minh từ cấu hình dự án.

| Thành phần công nghệ | Tên gói / Công cụ | Phiên bản sử dụng | Vai trò chính trong hệ thống |
| :--- | :--- | :---: | :--- |
| **Game Engine** | Unity Editor | `6000.5.8f1` | Nền tảng phát triển 3D, quản lý Scene, Vật lý PhysX, đóng gói `.exe` & `.apk` |
| **Đường ống kết xuất** | `com.unity.render-pipelines.universal` | `17.5.0` | Kết xuất URP, SRP Batcher, cấu hình độc lập `PC_RPAsset` & `Mobile_RPAsset` |
| **Khung Học tăng cường** | `com.unity.ml-agents` | `4.1.0` | Định nghĩa `Agent`, `VectorSensor`, `IDiscreteActionMask`, giao tiếp gRPC |
| **Môi trường huấn luyện AI** | Python `mlagents` & `torch` | `1.1.0` / `2.2.2+cpu` | Huấn luyện thuật toán PPO, GAE, xuất mô hình `.onnx` và log TensorBoard |
| **Bộ máy suy luận AI** | `com.unity.ai.inference` | `2.6.1` | Thực thi mô hình `.onnx` ở chế độ `Inference Only` độc lập khi phát hành |
| **Điều hướng AI động** | `com.unity.ai.navigation` | `2.0.14` | `NavMeshSurface` & `NavMeshModifier` nướng lưới tìm đường runtime sau PCG |
| **Điều khiển đa nền tảng** | `com.unity.inputsystem` | `1.20.0` | Trừu tượng hóa đầu vào Bàn phím/Chuột (PC) và Cảm ứng đa điểm (Android) |
| **Vật lý vải thứ cấp** | `com.unity.springbone` | `1.1.0-preview` | Mô phỏng Verlet áo choàng, đuôi tóc cho `Red Ignis` & `Darkness Ignis` |
| **Lưu trữ dữ liệu** | `com.unity.modules.jsonserialize` | `1.0.0` | Tuần tự hóa `SaveData` sang định dạng JSON (`savegame.json`) |

*Bảng 2.2: Tổng hợp công nghệ, thư viện và phiên bản thực tế được sử dụng trong dự án Infinite Labyrinth.*

---

**Tổng kết Chương 2:** Chương 2 đã hệ thống hóa nền tảng lý thuyết toán học cho hai trụ cột cốt lõi của đề tài: tổ hợp các thuật toán PCG (BSP phân chia không gian, BFS phân tích đồ thị, nhiễu Perlin, lấy mẫu Poisson Disk theo Bridson kết hợp vùng cấm và lấy mẫu trọng số không hoàn lại) cùng mô hình Học tăng cường sâu (MDP đa nhánh rời rạc, PPO với GAE và Clipped Surrogate Objective, Reward Shaping và Action Masking). Đồng thời, chương đã làm rõ ngăn xếp công nghệ từ Unity `6000.5.8f1` (URP `17.5.0`) đến quy trình khép kín Python `mlagents 1.1.0` / PyTorch `2.2.2+cpu` $\to$ ONNX $\to$ `Unity AI Inference 2.6.1`. Đây là cơ sở trực tiếp để triển khai phân tích và thiết kế kiến trúc chi tiết của trò chơi *Infinite Labyrinth* trong Chương 3.

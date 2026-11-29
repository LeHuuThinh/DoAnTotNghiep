# KẾT LUẬN, HƯỚNG PHÁT TRIỂN VÀ TÀI LIỆU THAM KHẢO

## KẾT LUẬN

Đồ án tốt nghiệp *"Nghiên cứu và ứng dụng thuật toán sinh nội dung tự động (PCG) cùng các phương pháp học máy vào phát triển trò chơi nhập vai (RPG)"* đã hoàn thành các mục tiêu nghiên cứu lý thuyết và hiện thực hóa thành công sản phẩm minh họa **Infinite Labyrinth** — trò chơi 3D Action RPG Roguelite phát triển trên nền tảng Unity `6000.5.8f1` (URP `17.5.0`) kết hợp ngôn ngữ C# và hệ sinh thái Python/PyTorch.

Các kết quả và đóng góp kỹ thuật chính của đồ án được tổng kết như sau:

1. **Xây dựng hoàn chỉnh hệ thống Sinh nội dung tự động (PCG) đa tầng và kinh tế RPG có kiểm soát:**
   * Thiết kế và cài đặt quy trình sinh hầm ngục 3D theo nhiều pha: phân chia không gian nhị phân (`BSPGenerator`), phân tích đồ thị bằng thuật toán duyệt theo chiều rộng BFS (`DungeonRoomAnalyzer`) nhằm bảo đảm tính liên thông 100% và bố trí hợp lý các phòng chức năng (phòng khởi đầu, đền chìa khóa, kho báu, gác lửng cao độ `8.0m` và đấu trường Boss ở cực Bắc), dựng hình bề mặt bằng nhiễu Perlin (`DungeonRenderer`), trang trí kiến trúc – đạo cụ có kiểm soát vùng cấm `forbiddenTiles` theo mô hình Facade 7 sub-modules (`DungeonPropDecorator`) kết hợp `PoissonDiskSampler` cho cụm thùng gỗ tương tác, và sinh đội hình quái vật trên NavMesh (`ProceduralEnemySpawner`) điều phối bằng bể vé kép (`AttackTokenDirector`).
   * Thiết kế hệ thống kinh tế và tiến trình RPG khép kín giữa Làng Haven (`LandScene`) và Hầm ngục (`DungeonScene`) với 62 tài sản dữ liệu `ItemData`, 18 công thức chế tạo `CraftingRecipe`, thuật toán sinh thuộc tính ngẫu nhiên có trọng số `EquipmentAffixGenerator` (kèm 10 phù phép thức tỉnh tại các mốc `+1, +3, +5`), ma trận rơi đồ phân tầng và bộ cân bằng độ khó `DungeonDifficultyScaler`.

2. **Ứng dụng thành công Học tăng cường sâu (PPO) cho bộ ba Trùm chiến đấu thời gian thực:**
   * Xây dựng kiến trúc tách biệt **Body – Brain** xoay quanh giao diện thống nhất `IBossEncounter` cho ba Trùm hầm ngục gồm `Ice Golem`, `Red Ignis` và `Darkness Ignis`, cùng cơ chế xoay vòng ngẫu nhiên không lặp tầng liền kề (`avoidConsecutiveDuplicateBoss`).
   * Cài đặt thành công các tác tử huấn luyện theo thuật toán PPO (`com.unity.ml-agents 4.1.0`) với kỹ thuật định hình phần thưởng (Reward Shaping) mang phong cách Souls-like, che chắn hành động theo tầm đánh (Action Masking), làm mượt di chuyển và bot đối luyện tự động (`PlayerBotAI`). Toàn bộ mô hình sau huấn luyện được xuất sang định dạng ONNX chạy suy luận độc lập (`Inference Only` qua `com.unity.ai.inference 2.6.1`) mà không phụ thuộc môi trường Python trong bản phát hành.

3. **Tối ưu hóa hiệu năng và đóng gói đa nền tảng (Windows PC & Android):**
   * Triệt tiêu các điểm nghẽn khung hình bằng gộp lưới tĩnh theo vật liệu (`DungeonStaticPropCombiner`), phân vùng ánh sáng/bóng đổ có đệm trễ (`DungeonLightOptimizer`), ngủ đông AI theo cự ly (`DungeonEnemyOptimizer`), tối ưu cảnh Làng (`LandSceneOptimizerEditor`), nạp màn chơi bất đồng bộ phân mảnh thời gian (`LoadingScreenManager`) và khóa cứng dữ liệu tài nguyên trước khi đóng gói (`IPreprocessBuildWithReport`).
   * Hoàn thiện bản dựng độc lập trên Windows và Android (`IL2CPP`, `ARM64`, `Mobile_RPAsset`), hỗ trợ đầy đủ điều khiển cảm ứng (`FloatingJoystick`, `MobileActionButton`, `MobileCameraTouchZone`), thích ứng vùng an toàn màn hình (`SafeAreaFitter`) và khóa tỷ lệ khung hình `16:9` (`AspectRatioLetterbox`).

---

## HƯỚNG PHÁT TRIỂN

Trên nền tảng kiến trúc đã hoàn thiện ở chế độ chơi đơn, đề tài có thể tiếp tục mở rộng theo ba hướng chính sau:

1. **Triển khai hệ thống Chơi chung 4 người (4-Player Co-op Multiplayer — Giai đoạn 9):**
   * Tích hợp thư viện mạng *Unity Netcode for GameObjects (NGO)* kết hợp Unity Transport / Relay hoặc mạng LAN theo mô hình **1 Host – 3 Clients** (`COOP-01` đến `COOP-05`).
   * Áp dụng cơ chế **Seed-based PCG Replication**: máy Host chỉ cần phát tán hạt giống `dungeonSeed` khi chuyển tầng để cả 4 máy tự tái lập cấu trúc hầm ngục, gác lửng và đạo cụ trùng khớp 100% với chi phí băng thông tối thiểu.
   * Áp dụng **Host-Authoritative AI & Combat**: máy Host đảm nhận suy luận ML-Agents cho Bộ ba Trùm, điều phối `AttackTokenDirector`, xác thực va chạm và cân bằng động HP/ATK theo số lượng người chơi ($1 \dots 4$), kết hợp cơ chế rơi đồ độc lập theo từng máy (**Instanced Loot**) và trạng thái gục ngã chờ đồng đội cứu (**Downed & Team Revive**).

2. **Mở rộng Archetype Boss mới và đồng bộ chủ đề môi trường (Biomes) PCG:**
   * Kế thừa hạ tầng giao diện `IBossEncounter`, `BossIntroDirector`, `BossVictoryDirector` và bể Boss ngẫu nhiên trong `DungeonPropDecorator` để bổ sung thêm các Archetype Boss mới với bộ kỹ năng và nhịp chiến đấu đặc trưng.
   * Mở rộng `DungeonRenderer` và `DungeonPropDecorator` để biến đổi đồng bộ vật liệu kiến trúc, bảng màu ánh sáng, hiệu ứng thời tiết và bẫy môi trường theo từng quần xã sinh vật (Biome Băng, Lửa, Hư Không) tương ứng với Boss trấn giữ tại mỗi tầng.

3. **Nâng cấp phương pháp huấn luyện Học máy và cân bằng độ khó thích ứng:**
   * Áp dụng **Curriculum Learning** (tăng dần mức độ thông minh và phản xạ né đòn của bot đối luyện theo từng giai đoạn huấn luyện) kết hợp **Multi-Style Bot / Self-Play** để AI Trùm thích nghi linh hoạt trước nhiều phong cách chiến đấu khác nhau (cận chiến áp sát, phản đòn Parry, sử dụng kỹ năng tầm xa hoặc né tránh liên hoàn).
   * Nghiên cứu tích hợp mô hình **Dynamic Difficulty Adjustment (DDA)** nhằm tự động điều chỉnh nhịp độ tấn công và phân bổ tài nguyên dựa trên hiệu suất chiến đấu thực tế của người chơi.

---

## DANH MỤC TÀI LIỆU THAM KHẢO

*(Sắp xếp theo thứ tự từ điển A–Z theo họ tác giả hoặc tên tổ chức)*

[1] **Bridson, R. (2007).** *Fast Poisson Disk Sampling in Arbitrary Dimensions*. In ACM SIGGRAPH 2007 Sketches (p. 22-es). ACM.

[2] **Huang, S., & Ontañón, S. (2022).** *A Closer Look at Invalid Action Masking in Policy Gradient Algorithms*. In Proceedings of the International FLAIRS Conference (Vol. 35).

[3] **Juliani, A., Berges, V.-P., Teng, E., Cohen, A., Harper, J., Elion, C., Goy, C., Gao, Y., Henry, H., Mattar, M., & Lange, D. (2020).** *Unity: A General Platform for Intelligent Agents*. arXiv preprint arXiv:1809.02627.

[4] **Ng, A. Y., Harada, D., & Russell, S. (1999).** *Policy Invariance Under Reward Transformations: Theory and Application to Reward Shaping*. In Proceedings of the 16th International Conference on Machine Learning (ICML), 278–287.

[5] **Perlin, K. (1985, 2002).** *An Image Synthesizer* (ACM SIGGRAPH Computer Graphics, 19(3), 287–296, 1985) and *Improving Noise* (ACM Transactions on Graphics, 21(3), 681–682, 2002).

[6] **Schulman, J., Wolski, F., Dhariwal, P., Radford, A., & Klimov, O. (2017).** *Proximal Policy Optimization Algorithms*. arXiv preprint arXiv:1707.06347.

[7] **Shaker, N., Togelius, J., & Nelson, M. J. (2016).** *Procedural Content Generation in Games*. Springer.

[8] **Sutton, R. S., & Barto, A. G. (2018).** *Reinforcement Learning: An Introduction* (2nd ed.). MIT Press.

[9] **Unity Technologies (2025a).** *Unity 6 Manual: Universal Render Pipeline (URP), Unity AI Navigation, and Unity Input System*. Retrieved from https://docs.unity3d.com/

[10] **Unity Technologies (2025b).** *Unity ML-Agents Toolkit and Unity AI Inference Documentation*. Retrieved from https://docs.unity3d.com/

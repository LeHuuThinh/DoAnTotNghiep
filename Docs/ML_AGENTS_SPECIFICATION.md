# Đặc Tả Kiến Trúc & Huấn Luyện AI Trùm (ML-Agents Boss Specification) - Infinite Labyrinth

> [!NOTE]
> Tài liệu này mô tả chi tiết toán học, không gian quan sát (Vector Observations), không gian hành động (Action Spaces), hàm thưởng (Reward Shaping) và quy trình huấn luyện PPO cho cặp trùm **Ice Golem** và **Red Ignis**.  
> Tham chiếu tổng quan kiến trúc tại [Docs/SYSTEM_ARCHITECTURE.md](file:///c:/2.tapcodedienloan/Đồ%20án%20tốt%20nghiệp/Infinite%20Labyrinth/Docs/SYSTEM_ARCHITECTURE.md).

---

## 1. Triết Lý Thiết Kế Hành Vi Souls-like (Souls-like Combat Dynamics)

Để tạo ra trải nghiệm giác đấu nghẹt thở chuẩn phong cách Souls-like (*Elden Ring, Dark Souls, Sekiro*), AI tuân thủ 5 nguyên lý:

```mermaid
flowchart TD
    subgraph SoulsCombatLoop ["Vòng Lặp Chiến Đấu Souls-like"]
        Stalking["1. Thăm Dò & Vờn (Pacing / Strafing)<br/>Dạt vòng quanh khóa mục tiêu, giữ cự ly vàng"] --> DetectAction{"Phát hiện hành động Player"}
        
        DetectAction -->|Player Uống Máu / Dùng Thuốc| HealPunish["2. Trừng Phạt Hồi Máu (Heal-Punish)<br/>Lao vồ / Chém lướt lập tức ngắt chiêu"]
        DetectAction -->|Player Lăn Né Hoảng Loạn| RollCatch["3. Bắt Nhịp Lộn (Roll-Catching)<br/>Giữ đòn gồng delay, chém trúng khi hết I-frame"]
        DetectAction -->|Player Giơ Khiên Đỡ Đòn| FlankBreak["4. Luồn Sườn & Phá Thủ (Flank & Guard Break)<br/>Dạt góc chết / Dậm đất phá Poise"]
        DetectAction -->|Player Thăm Dò / Đứng Yên| TelegraphAttack["5. Ra Chiêu Báo Hiệu (Telegraphed Attack)<br/>Wind-up rõ ràng -> Tung đòn -> Recovery hở sườn"]
    end
    
    TelegraphAttack --> PunishWindow["Cửa Sổ Trừng Phạt (Player Punish Window)<br/>Boss khựng 0.8s - 1.5s cho Player phản công"]
    PunishWindow --> Stalking
```

1. **Báo Hiệu Đòn Đánh (Telegraphing):** Pha gồng (Wind-up) $\to$ Pha tung đòn (Active) $\to$ Pha khựng thở (Recovery 0.8s - 1.5s cho Player phản công).
2. **Nhịp Thở & Vờn Đối Thủ (Pacing & Strafing):** Boss không cắm đầu chạy thẳng; biết bước dạt ngang trái/phải tạo áp lực tâm lý.
3. **Bắt Nhịp Lộn Hoảng Loạn (Roll-Catching):** Giữ đòn trễ nhịp (Timing Mixup) để vung trúng khoảnh khắc Player hết I-frame.
4. **Trừng Phạt Khi Dùng Bình Máu (Heal-Punish):** Khi Player lùi xa uống máu, Boss lập tức kích hoạt chiêu áp sát nhanh.
5. **Cơ Chế Giai Đoạn Thức Tỉnh (Phase 2 tại 50% HP):**
   - **Ice Golem:** Kích hoạt Enrage sequence, sóng đẩy lùi 5m, gầm thét phun lửa, phóng liên hoàn 3 cầu tím ma thuật, nhịp độ combat tăng tốc.
   - **Red Ignis:** Kích hoạt `SwordCastingRI` thắp sáng kiếm lửa (`IgnisSwordFlame.cs`), tăng vĩnh viễn $+10$ sát thương và kích hoạt cờ `IsPhase2`.

---

## 2. Đặc Tả Trùm Băng: Ice Golem (`IceGolemAgent.cs`)

### A. Không Gian Quan Sát (Observation Vector - 29 Floats)

| Nhóm dữ liệu | Số chiều | Ý nghĩa chi tiết |
| :--- | :---: | :--- |
| **Vị trí tương đối tới Player** | 2 | Tọa độ phẳng chuẩn hóa tới Player (`toPlayer.x / arenaRadius`, `toPlayer.z / arenaRadius`) |
| **Khoảng cách tới Player** | 1 | Khoảng cách thực tế chuẩn hóa (`dist / arenaRadius`) |
| **Góc quay đối diện** | 2 | Góc quay mặt Boss so với hướng Player dạng Cos & Sin liên tục (`cosAngle`, `sinAngle`) |
| **Sinh mệnh Boss** | 1 | Tỷ lệ máu hiện tại của Boss (`bossHealth / 1500f`) |
| **Trạng thái bận của Boss** | 1 | Boss đang bận ra đòn / nhảy (`controller.IsBusy() ? 1f : 0f`) |
| **Thời gian hồi chiêu 7 Kỹ năng** | 7 | Tỷ lệ hồi chiêu của 7 kỹ năng chiến đấu (`GetCooldownNormalized(0..6)`) |
| **Sinh mệnh Player** | 1 | Tỷ lệ máu hiện tại của Player (`playerHealth.CurrentHealth / playerHealth.MaxHealth`) |
| **Thể lực Player** | 1 | Tỷ lệ Stamina của Player (`playerStats.CurrentStamina / playerStats.MaxStamina`) |
| **Trạng thái chiến đấu Player** | 5 | `IsAttacking`, `IsBlockingOrParrying`, `IsRolling` (I-frame), `isPlayerInRollRecovery` (Cơ hội Roll-Catch), `IsGrounded` |
| **Vận tốc di chuyển Player** | 2 | Vận tốc tương đối dọc và ngang của Player theo góc nhìn Boss (`Mathf.Clamp(vel / 10f, -1f, 1f)`) |
| **Cảm biến tường đấu trường** | 4 | Raycast khoảng cách tới tường 4 hướng: Trước, Sau, Trái, Phải |
| **Vị trí Boss so với tâm sàn** | 2 | Tọa độ phẳng của Boss so với tâm đấu trường (`toCenter.x / arenaRadius`, `toCenter.z / arenaRadius`) |

### B. Không Gian Hành Động (Action Space - Discrete Branches)

* **Branch 0 - Di chuyển & Vờn đối thủ (5 lựa chọn):**
  * `0`: Đứng thủ thế / Thăm dò (Idle)
  * `1`: Tiến thẳng áp sát (Move Forward)
  * `2`: Lùi lại giữ cự ly an toàn (Move Backward)
  * `3`: Dạt trái vòng quanh Player (Strafe Left)
  * `4`: Dạt phải vòng quanh Player (Strafe Right)
* **Branch 1 - Kỹ năng chiến đấu (8 lựa chọn):**
  * `0`: Không ra chiêu (Chờ thời cơ hoặc giữ nhịp thở)
  * `1`: Đòn đánh thường cận chiến (Attack 1)
  * `2`: Đấm sàn rung đất liên hoàn 2 tay (GumoGumo Slam)
  * `3`: Phun lửa hình nón tầm trung (Flame Breath)
  * `4`: Nhảy vồ áp sát tầm xa 20m kèm shockwave (Jump Attack)
  * `5`: Chạy lao húc thẳng vận tốc 12m/s (Run Attack)
  * `6`: Combo 3 đòn liên hoàn tăng dần sát thương (AttackLT_IG)
  * `7`: Tụ quả cầu ma lực tím ném xa 16m phát nổ (IceBallIG)
* **Branch 2 - Tùy biến Nhịp đòn (2 lựa chọn):**
  * `0`: Đánh ngay với tốc độ chuẩn (Immediate timing)
  * `1`: Đánh trễ 0.35s để bắt bài roll hoảng loạn (Delayed Attack / Roll-catcher)

### C. Thiết Lập Hàm Thưởng / Phạt (Reward Function)

| Hành vi | Điểm thưởng/phạt | Mục đích huấn luyện |
| :--- | :---: | :--- |
| **Đánh trúng Player (khi không bị né/parry)** | $+1.0 \times \frac{\text{damage}}{20}$ | Khuyến khích tấn công chính xác |
| **Trừng phạt thành công khi Player uống máu** | $+2.0$ | Tạo phản xạ Heal-Punish kinh điển Souls-like |
| **Bắt trúng đòn khi Player vừa hết Roll I-frame** | $+1.5$ | Huấn luyện kỹ năng Roll-Catching |
| **Hạ gục Player (Player HP = 0)** | $+5.0 \to \text{EndEpisode()}$ | Mục tiêu tối thượng của trận đấu |
| **Duy trì khoảng cách combat lý tưởng (3m - 6m)** | $+0.001$ per step | Khuyến khích vờn quanh, không chạy ra góc lag |
| **Tung chiêu trượt vào không khí** | $-0.3$ | Tránh spam chiêu vô tội vạ |
| **Tung chiêu khi Player đang trong I-frame né đòn** | $-0.5$ | Dạy AI không đánh vào lúc đối thủ bất tử |
| **Bị Player Parry thành công (Bị choáng)** | $-1.5$ | Dạy AI biết sợ thế thủ và không ra đòn dễ đoán |
| **Bị Player chém trúng** | $-0.4 \times \frac{\text{damage}}{20}$ | Dạy AI biết né tránh, dạt sườn giữ khoảng cách |
| **Boss tử trận (Boss HP = 0)** | $-5.0 \to \text{EndEpisode()}$ | Trừng phạt thất bại |
| **Phạt thời gian tồn tại (Existence Penalty)** | $-0.0005$ per step | Ép Boss chủ động kết liễu trận, chống cù nhây |

---

## 3. Đặc Tả Trùm Lửa: Red Ignis (`RedIgnisAgent.cs`)

### A. Không Gian Quan Sát (Observation Vector - 27 Floats)

* **Tọa độ phẳng tới Player (2):** `toPlayer.x / arenaRadius`, `toPlayer.z / arenaRadius`
* **Khoảng cách tới Player (1):** `dist / arenaRadius`
* **Góc mặt (2):** `cosAngle`, `sinAngle` đối diện Player
* **Sinh mệnh & Trạng thái Boss (2):** `bossHealth / 1200f`, `IsBusy`
* **Hồi chiêu 4 kỹ năng (4):** `GetCooldownNormalized(0..3)`
* **Thức tỉnh Phase 2 (1):** `IsPhase2 ? 1f : 0f`
* **Sinh mệnh & Thể lực Player (2):** `playerHealth.Normalized`, `playerStamina.Normalized`
* **Trạng thái Player (5):** `IsAttacking`, `IsBlockingOrParrying`, `IsRolling` (I-frame), `isPlayerInRollRecovery` (cửa sổ 0.4s), `IsGrounded`
* **Vận tốc tương đối Player (2):** Vận tốc dọc/ngang chuẩn hóa
* **Cảm biến tường (4):** 4 tia raycast cản tường 12m (Trước, Sau, Trái, Phải)
* **Vị trí tới tâm sàn (2):** `toCenter.x / arenaRadius`, `toCenter.z / arenaRadius`

### B. Không Gian Hành Động & Action Masking (`[5, 5, 2]`)

* **Branch 0 - Di chuyển:** 5 lựa chọn (Idle, Tiến, Lùi, Dạt Trái, Dạt Phải) có `movePersistenceTime = 0.6s`.
* **Branch 1 - Kỹ năng chiến đấu:** 5 lựa chọn (0: Chờ, 1: Attack Slash, 2: Horizontal Slash, 3: Jump Attack, 4: Combo Attack 4 nhát).
* **Branch 2 - Timing Mixup:** 2 lựa chọn (0: Đánh ngay, 1: Hoãn 0.35s bắt bài roll).
* **Chống Đi Lùi Câu Giờ (Anti-Backward Kiting):** Vùng cự ly lý tưởng $1.0\text{m} - 2.0\text{m}$. Tự động khóa action lùi từ ngưỡng $1.5\text{m}$ (`backwardLockDistance`) ở Action Masking, `OnActionReceived` và `Update`.
* **Đồng Bộ Tầm Chiêu Tự Động:** Hàm `GetSkillEffectiveMaxRange(skillIdx)` đọc trực tiếp tầm bay/nhảy từ Inspector để mask chiêu khi ngoài tầm hiệu quả.

---

## 4. Bot Đối Luyện Tự Động Cho Player (Sparring Partner - `PlayerBotAI.cs`)

* **Mục đích:** Huấn luyện tự động 24/7 mà không cần người chơi thật bấm máy.
* **Zero Code Modification:** Khai thác Reflection để kích hoạt kho chiêu thức nội bộ của Player (`ExecuteNormalAttack`, `ExecuteChargeAttack`, `ExecuteParry`, `ExecuteCounterAttack`, `ExecuteSkillE`, `ExecuteSkillQ`).
* **Cầu Nối Vector Observation:** Đồng bộ cờ `isRolling` hai chiều sang `PlayerController` để Agent đọc chuẩn xác Observation 19 (`IsRolling = 1`) và cửa sổ Observation 20 (`isPlayerInRollRecovery = 1` trong 0.4s).
* **FSM 9 Trạng Thái Chiến Đấu:**
  1. `Idle & Circling`: Vờn quanh Boss cự ly $3.2\text{m} - 5.5\text{m}$.
  2. `Approaching & Attacking`: Áp sát và thi triển combo 3 đòn.
  3. `Parry & Counter`: Giơ kiếm đỡ khi Boss đánh cận chiến, parry xong lập tức phản đòn gây 120 Poise Damage.
  4. `Skill E & Skill Q`: Tung chiêu khi tích lũy đủ Spirit.
  5. `Heal-Punish Window`: Lùi xa uống máu đứng yên 1.2s tạo cơ hội cho Boss trừng phạt.
  6. `PunishingWeaken`: Lao vào xả sát thương khi Boss bị vỡ thế Poise.
  7. `Stagger Handling`: Ngưng can thiệp khi bị Boss đánh choáng, bảo toàn knockback.
* **Phím Tắt:** Phím `B` bật/tắt Bot; phím `[` và `]` điều chỉnh TimeScale (1x $\to$ 5x $\to$ 10x).

---

## 5. Quy Trình Huấn Luyện Đa Sàn Đấu (Multi-Arena Parallel Training)

1. **Nhân Bản Sàn Đấu:** Nhân bản 8 đến 16 instances của prefab Arena trong scene `TrainingAI`.
2. **Cấu Hình PPO (`MLAgents/Config/`):**
   ```yaml
   behaviors:
     RedIgnisSoulsAI:
       trainer_type: ppo
       hyperparameters:
         batch_size: 256
         buffer_size: 2048
         learning_rate: 0.0003
         beta: 0.005
         epsilon: 0.2
         lambd: 0.95
         num_epoch: 3
       network_settings:
         normalize: true
         hidden_units: 256
         num_layers: 3
       reward_signals:
         extrinsic:
           gamma: 0.99
           strength: 1.0
       max_steps: 1000000
       time_horizon: 64
       summary_freq: 10000
   ```
3. **Thực Thi Huấn Luyện:**
   ```bash
   mlagents-learn MLAgents/Config/RedIgnis_PPO.yaml --run-id=RedIgnis_Run04 --time-scale=10
   ```
4. **Đóng Gói & Xuất Xưởng:**
   - Copy file `.onnx` xuất xưởng vào `Assets/TrainingAI/Models/`.
   - Gắn file `.onnx` vào component `Behavior Parameters` trên Prefab Boss, chuyển `Behavior Type` sang **Inference Only**.
   - Game chạy hoàn toàn độc lập trong Unity Player `.exe` mà không cần cài đặt Python.

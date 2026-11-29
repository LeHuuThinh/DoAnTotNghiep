# Đặc Tả Kiến Trúc & Huấn Luyện AI Trùm (ML-Agents Boss Specification) - Infinite Labyrinth

> [!NOTE]
> Tài liệu này mô tả chi tiết toán học, không gian quan sát (Vector Observations), không gian hành động (Action Spaces), hàm thưởng (Reward Shaping) và quy trình huấn luyện PPO cho bộ ba trùm **Ice Golem**, **Red Ignis** và **Darkness Ignis**.  
> Tham chiếu tổng quan kiến trúc tại [Docs/SYSTEM_ARCHITECTURE.md](file:///c:/2.tapcodedienloan/DoAnTotNghiep/Infinite%20Labyrinth/Docs/SYSTEM_ARCHITECTURE.md).

---

## 1. Triết Lý Thiết Kế Hành Vi Souls-like (Souls-like Combat Dynamics)

Để tạo ra trải nghiệm giác đấu nghẹt thở chuẩn phong cách Souls-like (*Elden Ring, Dark Souls, Sekiro*), AI tuân thủ 5 nguyên lý:

```mermaid
flowchart TD
    subgraph SoulsCombatLoop ["Vòng Lặp Chiến Đấu Souls-like"]
        Stalking["1. Thăm Dò & Vờn (Pacing / Strafing)<br/>Dạt vòng quanh khóa mục tiêu, giữ cự ly vàng"] --> DetectAction{"Phát hiện hành động Player"}
        
        DetectAction -->|Player Uống Máu / Dùng Thuốc| HealPunish["2. Trừng Phạt Hồi Máu (Heal-Punish)<br/>Lao vồ / Chém lướt / Dịch chuyển ngắt chiêu"]
        DetectAction -->|Player Lăn Né Hoảng Loạn| RollCatch["3. Bắt Nhịp Lộn (Roll-Catching)<br/>Giữ đòn gồng delay, chém trúng khi hết I-frame"]
        DetectAction -->|Player Giơ Khiên Đỡ Đòn| FlankBreak["4. Luồn Sườn & Phá Thủ (Flank & Guard Break)<br/>Dạt góc chết / Dậm đất phá Poise"]
        DetectAction -->|Player Thăm Dò / Đứng Yên| TelegraphAttack["5. Ra Chiêu Báo Hiệu (Telegraphed Attack)<br/>Wind-up rõ ràng -> Tung đòn -> Recovery hở sườn"]
    end
    
    TelegraphAttack --> PunishWindow["Cửa Sổ Trừng Phạt (Player Punish Window)<br/>Boss khựng 0.8s - 1.5s cho Player phản công"]
    PunishWindow --> Stalking
```

1. **Báo Hiệu Đòn Đánh (Telegraphing):** Pha gồng (Wind-up) $\to$ Pha tung đòn (Active) $\to$ Pha khựng thở (Recovery 0.8s - 1.5s cho Player phản công).
2. **Nhịp Thở & Vờn Đối Thủ (Pacing & Strafing):** Boss không cắm đầu chạy thẳng; biết bước dạt ngang trái/phải (`3.5m - 6.5m`) tạo áp lực tâm lý.
3. **Bắt Nhịp Lộn Hoảng Loạn (Roll-Catching):** Giữ đòn trễ nhịp (Timing Mixup `0.35s`) để vung trúng khoảnh khắc Player hết I-frame.
4. **Trừng Phạt Khi Dùng Bình Máu (Heal-Punish):** Khi Player lùi xa uống máu, Boss lập tức kích hoạt chiêu áp sát nhanh (`JumpAttack` / `TeleportSlash`).
5. **Cơ Chế Giai Đoạn Thức Tỉnh (Phase 2 tại 50% HP):**
   - **Ice Golem:** Kích hoạt Enrage sequence, sóng đẩy lùi 5m, gầm thét phun lửa, phóng liên hoàn 3 cầu tím ma thuật, nhịp độ combat tăng tốc.
   - **Red Ignis:** Kích hoạt `SwordCastingRI` thắp sáng kiếm lửa (`IgnisSwordFlame.cs`), tăng vĩnh viễn $+10$ sát thương và kích hoạt cờ `IsPhase2`.
   - **Darkness Ignis:** Không hóa cuồng 50% HP; duy trì lối đánh kiếm sĩ áp lực cao kết hợp `TeleportSlash` dịch chuyển bắt bài.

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

### B. Không Gian Hành Động (Action Space - Discrete Branches `[5, 8, 2]`)
* **Branch 0 - Di chuyển & Vờn đối thủ (5):** `0` Idle, `1` Move Forward, `2` Move Backward, `3` Strafe Left, `4` Strafe Right.
* **Branch 1 - Kỹ năng chiến đấu (8):** `0` Không ra chiêu, `1` Attack 1, `2` GumoGumo Slam, `3` Flame Breath, `4` Jump Attack, `5` Run Attack, `6` AttackLT_IG (Combo 3 đòn), `7` IceBallIG.
* **Branch 2 - Timing Mixup (2):** `0` Đánh ngay, `1` Đánh trễ `0.35s` bắt bài roll.

### C. Hàm Thưởng / Phạt (Reward Shaping - `IceGolemAgent.cs`)

| Hành vi | Điểm thưởng/phạt | Mục đích huấn luyện |
| :--- | :---: | :--- |
| **Đánh trúng Player (cơ bản)** | $+1.0$ | Khuyến khích tấn công chính xác (`hitPlayerReward`) |
| **Trừng phạt thành công khi Player uống máu** | $+2.0$ (cộng dồn thành $+3.0$) | Tạo phản xạ Heal-Punish kinh điển Souls-like |
| **Bắt trúng đòn khi Player vừa hết Roll I-frame** | $+1.5$ (cộng dồn thành $+2.5$) | Huấn luyện kỹ năng Roll-Catching (`0.4s` recovery window) |
| **Hạ gục Player (`defeatPlayerReward`)** | $+5.0 \to \text{EndEpisode()}$ | Mục tiêu tối thượng của trận đấu |
| **Duy trì khoảng cách vàng (`3.5m - 8.0m`)** | $+0.004$ / bước ($+0.006$ nếu dạt ngang) | Khuyến khích vờn quanh đối thủ, tiến khi xa ($+0.006$), lùi khi quá gần ($+0.008$) |
| **Chọn chiêu đúng tầm & Đa dạng hóa chiêu** | $+0.30$ đến $+0.40$ (đúng tầm), $+0.25$ (đổi chiêu) | Phạt $-0.5$ đến $-0.8$ khi đánh trượt sai tầm (`whiffAttackPenalty = -0.4`), phạt $-0.2$ khi lặp chiêu |
| **Tung đòn khi Player đang trong I-frame né đòn** | $-0.5$ | Dạy AI tránh đánh vào khung hình bất tử (`hitIFramePenalty`) |
| **Bị Player chém trúng (`takeDamagePenalty`)** | $-0.8$ | Dạy AI giữ cự ly và né tránh phản công |
| **Boss tử trận (`deathPenalty`)** | $-3.0 \to \text{EndEpisode()}$ | Trừng phạt thất bại |
| **Đứng yên hoặc đi sai hướng ngoài vùng tối ưu** | $-0.005$ đến $-0.006$ / bước | Chống đứng ì và chống kéo giãn cự ly thụ động |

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
* **Trạng thái Player (5):** `IsAttacking`, `IsBlockingOrParrying`, `IsRolling` (I-frame), `isPlayerInRollRecovery` (0.4s), `IsGrounded`
* **Vận tốc tương đối Player (2):** Vận tốc dọc/ngang chuẩn hóa
* **Cảm biến tường (4):** 4 tia raycast cản tường 12m (Trước, Sau, Trái, Phải)
* **Vị trí tới tâm sàn (2):** `toCenter.x / arenaRadius`, `toCenter.z / arenaRadius`

### B. Không Gian Hành Động & Action Masking (`[5, 5, 2]`)
* **Branch 0 - Di chuyển (5):** Idle, Tiến, Lùi, Dạt Trái, Dạt Phải (`movePersistenceTime = 0.50s`, `minStrafeDistance = 2.5m`, `minStrafeDuration = 1.2s`).
* **Branch 1 - Kỹ năng (5):** `0` Chờ, `1` Attack Slash (tầm 35m xuyên mục tiêu), `2` Horizontal Slash (tầm 32m xuyên mục tiêu), `3` Jump Attack (chỉ mở khi $\ge$ `jumpAttackMinDistance = 7.0m`, phạt `-0.8f` nếu dùng gần), `4` Combo Attack (4 nhát).
* **Branch 2 - Timing Mixup (2):** `0` Đánh ngay, `1` Hoãn `0.35s` bắt bài roll.
* **Spacing & Anti-Kiting:** Vùng vờn lý tưởng `optimalDistanceMin = 3.5m` đến `optimalDistanceMax = 6.5m`, khóa tiến khi `< 3.5m` và khóa lùi khi `> 6.5m` (`backwardLockDistance = 6.5m`).
* **Model ONNX xuất xưởng:** `Assets/TrainingAI/RedIgnis_Run06/RedIgnisSoulsAI/RedIgnisSoulsAI-52580.onnx` (`52,580` steps) gắn lên `Boss_RedIgnis.prefab`.

---

## 4. Đặc Tả Trùm Bóng Tối: Darkness Ignis (`DarknessIgnisAgent.cs`)

### A. Không Gian Quan Sát (Observation Vector - 29 Floats)
* **Tọa độ phẳng tới Player (2):** `toPlayer.x / arenaRadius`, `toPlayer.z / arenaRadius`
* **Khoảng cách tới Player (1):** `dist / arenaRadius`
* **Góc mặt (2):** `cosAngle`, `sinAngle` đối diện Player
* **Sinh mệnh & Trạng thái Boss (2):** `bossHealth / 1200f`, `IsBusy`
* **Hồi chiêu 5 slot kỹ năng (5):** `GetCooldownNormalized(0..4)`
* **Sinh mệnh & Thể lực Player (2):** `playerHealth.Normalized`, `playerStamina.Normalized`
* **Trạng thái Player (5):** `IsAttacking`, `IsBlockingOrParrying`, `IsRolling` (I-frame), `isPlayerInRollRecovery`, `IsGrounded`
* **Vận tốc tương đối Player (2):** Vận tốc dọc/ngang chuẩn hóa
* **Cảm biến tường (4):** 4 tia raycast cản tường 12m (Trước, Sau, Trái, Phải)
* **Vị trí tới tâm sàn (2):** `toCenter.x / arenaRadius`, `toCenter.z / arenaRadius`
* **Cửa sổ Heal-Punish (1):** `isPlayerHealingWindow ? 1f : 0f`
* **Chiêu thức vừa dùng (1):** `(lastUsedSkillIndex + 1) / 6.0f` (giúp AI học tránh lặp 1 chiêu liên tục)

### B. Không Gian Hành Động & Action Masking (`[5, 6, 2]`)
* **Branch 0 - Di chuyển (5):** Spacing chuẩn `3.5m - 6.5m`, `movePersistenceTime = 0.50s`, `minStrafeDistance = 2.5m`, `minStrafeDuration = 1.2s`.
* **Branch 1 - Kỹ năng (6):** `0` Chờ, `1` `HorizontalSlashDI` ($\le 16.0\text{m}$), `2` `JumpAttackDI` ($3.5\text{m} - 28.3\text{m}$, AoE `2.4m`), `3` `ComboAttackDI` ($\le 3.6\text{m}$), `4` `TeleportSlashDI` (`3.0m - 22.0m`, dịch chuyển áp sát `1.8m` nổ AoE `3.0m`), `5` `AttackSlashDI` ($\le 3.5\text{m}$).
* **Branch 2 - Timing Mixup (2):** `0` Đánh ngay, `1` Hoãn `0.35s` bắt bài roll (áp dụng cho `HorizontalSlashDI` & `ComboAttackDI`).
* **Model ONNX xuất xưởng:** `Assets/TrainingAI/DarknessIgnis_Run01/DarknessIgnisSoulsAI/DarknessIgnisSoulsAI-38272.onnx` (`38,272` steps) gắn lên `Boss_DarknessIgnis.prefab`.

---

## 5. Bot Đối Luyện Tự Động Cho Player (Sparring Partner - `PlayerBotAI.cs`)

* **Mục đích:** Huấn luyện tự động 24/7 mà không cần người chơi thật bấm máy.
* **Zero Code Modification:** Khai thác Reflection để kích hoạt kho chiêu thức nội bộ của Player (`ExecuteNormalAttack`, `ExecuteChargeAttack`, `ExecuteParry`, `ExecuteCounterAttack`, `ExecuteSkillE`, `ExecuteSkillQ`).
* **Cầu Nối Vector Observation:** Đồng bộ cờ `isRolling` hai chiều sang `PlayerController` để Agent đọc chuẩn xác trạng thái Roll & Roll-Recovery `0.4s`.
* **FSM 9 Trạng Thái Chiến Đấu:** `Idle & Circling` ($3.2\text{m} - 5.5\text{m}$), `Approaching & Attacking` (combo 3 đòn), `Parry & Counter` (120 Poise Damage), `Skill E & Skill Q`, `Heal-Punish Window` (đứng yên uống máu 1.2s), `PunishingWeaken`, `Stagger Handling`.
* **Hỗ Trợ Bộ Ba Boss:** Tự động thích ứng với `IceGolemController`, `RedIgnisController` và `DarknessIgnisController`.
* **Phím Tắt:** Phím `B` bật/tắt Bot; phím `T` điều chỉnh `Time.timeScale` (`1x -> 2x -> 5x`).

---

## 6. Quy Trình Huấn Luyện Đa Sàn Đấu (Multi-Arena Parallel Training)

1. **Nhân Bản Sàn Đấu:** Nhân bản 8 đến 16 instances của prefab Arena (`IceGolemBattleArena`, `RedIgnisBattleArena`, `DarknessIgnisBattleArena`). Tự động vô hiệu hóa cutscene `BossVictoryDirector` khi phát hiện chế độ Arena.
2. **Cấu Hình PPO (`MLAgents/Config/`):**
   * `IceGolem_PPO.yaml`, `RedIgnis_PPO.yaml`, `DarknessIgnis_PPO.yaml` (cấu hình PPO: `batch_size: 256`, `buffer_size: 2048`, `hidden_units: 256`, `num_layers: 3`).
3. **Đóng Gói & Xuất Xưởng (Inference Only):**
   * `Assets/TrainingAI/IceGolem_Run11/IceGolemSoulsAI/IceGolemSoulsAI-39888.onnx` (`IceGolemSoulsAI`, kế thừa từ `IceGolem_Run10`)
   * `Assets/TrainingAI/RedIgnis_Run06/RedIgnisSoulsAI/RedIgnisSoulsAI-52580.onnx` (`RedIgnisSoulsAI`)
   * `Assets/TrainingAI/DarknessIgnis_Run01/DarknessIgnisSoulsAI/DarknessIgnisSoulsAI-38272.onnx` (`DarknessIgnisSoulsAI`)
   * Game chạy hoàn toàn độc lập trong Unity Build (Windows `.exe` / Android `.apk`) thông qua Unity AI Inference mà không cần Python.

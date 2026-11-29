# CHƯƠNG 4: TRIỂN KHAI XÂY DỰNG VÀ TỐI ƯU HÓA HỆ THỐNG

Chương này trình bày quá trình hiện thực hóa các phân hệ cốt lõi của trò chơi *Infinite Labyrinth* dựa trên thiết kế ở Chương 3. Trọng tâm của chương tập trung vào cách cài đặt các thuật toán PCG và ML-Agents (bổ sung cho nền tảng lý thuyết ở Chương 2 và đặc tả kiến trúc ở Chương 3), cách xử lý các bài toán kỹ thuật phát sinh khi triển khai trên Unity 6, cùng các giải pháp tối ưu hóa hiệu năng thời gian thực trên cả hai nền tảng Windows và Android.

---

## 4.1. Tổ chức dự án và quy chuẩn công cụ phát triển

Trên cơ sở ngăn xếp công nghệ đã tổng hợp ở Bảng 2.2 (Chương 2) gồm **Unity `6000.5.8f1`**, **URP `17.5.0`**, **`com.unity.ml-agents 4.1.0`**, **`com.unity.ai.inference 2.6.1`**, **`com.unity.ai.navigation 2.0.14`**, **`com.unity.inputsystem 1.20.0`** và môi trường Python `mlagents 1.1.0` / PyTorch `2.2.2+cpu` [3, 6, 9, 10], mã nguồn C# của dự án được phân tách theo trách nhiệm thành hai nhánh chính:

* `Assets/Scripts/`: Chứa toàn bộ phân hệ nền tảng gồm sinh hầm ngục (`DungeonGeneration/`), chiến đấu và bot đối luyện (`Player/`), quái vật và điều phối lượt đánh (`Monsters/`), vật phẩm – lò rèn – cửa hàng (`Inventory/`, `Blacksmith/`, `Shop/`), nhiệm vụ (`Quest/`), lưu trữ (`Save/`), âm thanh (`Audio/`), giao diện (`UI/`), kiểm thử (`Admin/`) và công cụ biên tập (`Editor/`).
* `Assets/Characters/Boss/Script_Boss/`: Chứa giao diện thống nhất `IBossEncounter` (`BossEncounterTypes.cs`), các lớp điều khiển vật lý Body (`*Controller.cs`), các lớp suy luận Brain (`*Agent.cs`), trọng tài đấu trường (`*BattleArena.cs`), vệt kiếm (`IgnisSwordTrail.cs`), lửa kiếm (`IgnisSwordFlame.cs`) và vật lý vải thứ cấp (`IgnisClothMotionBase.cs`, `RedIgnisClothMotion.cs`, `DarknessIgnisClothMotion.cs`).

Trong quá trình xây dựng hệ thống nhiều Scene và hàng trăm Prefab, tác giả áp dụng hai quy chuẩn kỹ thuật bắt buộc nhằm loại trừ rủi ro mất dữ liệu cấu hình và lỗi tài nguyên khi đóng gói:

1. **Quy chuẩn công cụ biên tập không phá hủy (*Non-Destructive Editor Tooling*):** Ở giai đoạn phát triển đầu, các kịch bản cài đặt tự động dùng thuộc tính `[InitializeOnLoadMethod]` thường ghi đè lại tọa độ giao diện, chỉ số sát thương hoặc thời gian hồi chiêu đã cân chỉnh thủ công trong Inspector mỗi khi Unity biên dịch lại. Toàn bộ cơ chế tự ghi đè này đã được loại bỏ và thay thế bằng cửa sổ điều phối trung tâm `ProjectDashboardEditor.cs` (mở qua phím tắt `Ctrl + Alt + D`), phân chia 5 thẻ chức năng (*Scene & Điều hướng*, *Combat & VFX*, *Boss Encounters*, *RPG & Village*, *Optimization & Build*) chỉ thực hiện điều hướng và kích hoạt công cụ theo yêu cầu.
2. **Bảo toàn tài nguyên khi đóng gói (`DungeonPropSetupEditor.cs`):** Nhiều thành phần trong Unity Editor nạp động Prefab bằng `UnityEditor.AssetDatabase`, vốn bị loại bỏ hoàn toàn ở bản dựng độc lập (`.exe` và `.apk`), từng gây ra lỗi hầm ngục trống rỗng thiếu hơn 80 Prefab sau khi build. Vấn đề được giải quyết triệt để thông qua lớp `DungeonPropSetupEditor` kế thừa `IPreprocessBuildWithReport`: ngay trong sự kiện `OnPreprocessBuild()`, kịch bản tự động mở `DungeonScene.unity`, nạp toàn bộ Prefab đạo cụ và bể 3 Boss vào `DungeonPropDecorator` (`LoadAllPrefabsFromProject()`), nhúng Rương Boss, Cổng Chiến Thắng và 6 nguyên liệu Boss vào `BossVictoryDirector` (`EnsurePedestalPrefabs()`), tuần tự hóa `itemDatabase` lên Prefab Lò rèn rồi gọi `EditorUtility.SetDirty()` và `EditorSceneManager.SaveScene()` để khóa cứng dữ liệu xuống tệp Scene YAML trên đĩa.

`[Placeholder: Hình 4.1: Giao diện Master Control Center (ProjectDashboardEditor) và thông báo khóa cứng tài nguyên của DungeonPropSetupEditor trong Console Unity Editor]`

---

## 4.2. Cài đặt phân hệ PCG Hầm ngục, Đạo cụ và Sinh quái

Chu trình sinh hầm ngục bốn pha (theo kiến trúc ở Hình 3.2) được điều phối bất đồng bộ bởi `DungeonManager.GenerateWorldRoutine()`, nhường khung hình (`yield return null`) giữa các công đoạn nặng để bảo đảm màn hình tải luôn giữ ổn định tốc độ khung hình.

### 4.2.1. Hiện thực `BSPGenerator.cs` và `DungeonRoomAnalyzer.cs`

Trong `BSPGenerator.cs`, hàm `Generate()` khởi tạo lưới `50 × 50` ô cho hầm ngục chính cùng vùng đệm `startRoomHeight = 15` (`tileSize = 2m`). Khu vực Đấu trường Boss (`26..30` ô) và Đại lộ Boss (`40m` dài, `12m` rộng, cắm sâu `avenueBossOverlap = 2` ô vào phòng Boss để triệt tiêu khe hở hiển thị bản đồ) được neo ở cực Bắc trước khi chạy đệ quy `SplitMainDungeon()` từ `minDungeonY` (bảo đảm vùng đệm `startRoomMinGapTiles = 4` ô = `8m` bảo vệ cửa khởi đầu).

Để khắc phục hiện tượng nối tâm hình học gây hành lang dài cắt chéo rối rắm của BSP truyền thống [7], `CreateCorridors()` gọi `FindClosestRoomToSplit()` chọn hai phòng lá sát đường biên cắt `splitVal` nhất từ hai nhánh con: nếu có đoạn giao thoa theo trục vuông góc với đường cắt (`overlapMin <= overlapMax`), hàm sinh một đoạn hành lang thẳng qua trung điểm giao thoa; ngược lại, hàm rẽ hành lang chữ Z ba đoạn qua `splitVal` với khoảng tách tối thiểu `minSep = corridorThickness + 2` (Đoạn mã 4.1).

```csharp
// Đoạn mã 4.1: Nối hành lang gần biên cắt nhất (ép thẳng hàng hoặc rẽ chữ Z) trong BSPGenerator.cs
RectInt leftRoom  = FindClosestRoomToSplit(node.leftChild,  splitIsVertical, splitVal, fromRight: false);
RectInt rightRoom = FindClosestRoomToSplit(node.rightChild, splitIsVertical, splitVal, fromRight: true);
if (leftRoom.width == 0 || rightRoom.width == 0) return;

if (splitIsVertical)
{
    int overlapMinY = Mathf.Max(leftRoom.y + 1, rightRoom.y + 1);
    int overlapMaxY = Mathf.Min(leftRoom.y + leftRoom.height - 2, rightRoom.y + rightRoom.height - 2);
    if (overlapMinY <= overlapMaxY)
    {
        int commonY = (overlapMinY + overlapMaxY) / 2;
        CreateCorridorSegment(leftRoom.x + leftRoom.width - 1, commonY, rightRoom.x, commonY, data);
    }
    else
    {
        int minSep = corridorThickness + 2;
        int ptLy = Mathf.Clamp(leftRoom.y + leftRoom.height / 2, leftRoom.y + 1, leftRoom.y + leftRoom.height - 2);
        int ptRy = Mathf.Clamp(rightRoom.y + rightRoom.height / 2, rightRoom.y + 1, rightRoom.y + rightRoom.height - 2);
        if (Mathf.Abs(ptLy - ptRy) < minSep)
        {
            ptLy = (leftRoom.y + leftRoom.height / 2 >= rightRoom.y + rightRoom.height / 2)
                ? leftRoom.y + leftRoom.height - 2 : leftRoom.y + 1;
            ptRy = (ptLy > rightRoom.y + rightRoom.height / 2)
                ? rightRoom.y + 1 : rightRoom.y + rightRoom.height - 2;
        }
        CreateCorridorSegment(leftRoom.x + leftRoom.width - 1, ptLy, splitVal, ptLy, data);
        CreateCorridorSegment(splitVal, ptLy, splitVal, ptRy, data);
        CreateCorridorSegment(splitVal, ptRy, rightRoom.x, ptRy, data);
    }
}
```

Sau khi `BSPGenerator` hoàn tất lưới, `DungeonRoomAnalyzer.Analyze()` xây dựng đồ thị kề `BuildRoomAdjacency()` thông qua phép mở rộng `RectInt` 1 ô và duyệt liên thông qua chuỗi hành lang trung gian (hỗ trợ cả hành lang thẳng, chữ L và chữ Z), chạy `RunBFS()` từ `Start Room` để gán `graphDistance`, phân loại các phòng chức năng (`Key Shrine` ở nhánh cụt sâu nhất, tối thiểu `3` phòng `Treasure`, tiền sảnh `bossPrevRoom` trần `8m` và các phòng `Mezzanine` trần `16m`). Tại các phòng có gác lửng tầng 2 (`8.0m`), `PickBestStairCandidate()` lọc các vị trí cầu thang có khoảng cách Manhattan tới mọi cửa phòng $\ge 3$ ô (`6m`) và ưu tiên cấu trúc đứng độc lập `isFreestanding` (Đoạn mã 4.2).

```csharp
// Đoạn mã 4.2: Lọc vị trí cầu thang an toàn né cửa trong DungeonRoomAnalyzer.cs
private static StairCandidate PickBestStairCandidate(List<StairCandidate> candidates, float freestandingChance)
{
    if (candidates == null || candidates.Count == 0) return default;

    int maxDist = -1;
    foreach (var c in candidates) if (c.dist > maxDist) maxDist = c.dist;

    int threshold = (maxDist >= 3) ? 3 : maxDist;
    List<StairCandidate> safeCandidates = new List<StairCandidate>();
    List<StairCandidate> freestandingSafe = new List<StairCandidate>();
    foreach (var c in candidates)
    {
        if (c.dist < threshold) continue;
        safeCandidates.Add(c);
        if (c.isFreestanding) freestandingSafe.Add(c);
    }

    if (freestandingSafe.Count > 0 && Random.value < freestandingChance)
        return freestandingSafe[Random.Range(0, freestandingSafe.Count)];

    return safeCandidates[Random.Range(0, safeCandidates.Count)];
}
```

`[Placeholder: Hình 4.2: Minh họa Gizmos cây phân chia BSP, mã màu phòng chức năng (Start, Shrine, Treasure, Mezzanine, Boss) và mặt bằng gác lửng 3 hình thái trong Unity Scene View]`

### 4.2.2. Hiện thực `DungeonRenderer.cs`, `DungeonPropDecorator` và vòng đời Boss hầm ngục

**Dựng hình học đa cao độ (`DungeonRenderer.cs`):** Cho mỗi phòng và hành lang, `CreateCombinedAreaMesh()` lấy mẫu `Mathf.PerlinNoise((x + noiseOffsetX) * floorNoiseScale, (y + noiseOffsetY) * floorNoiseScale)` [5] để chọn biến thể gạch sàn liên kết theo mảng, xếp chồng tường theo cao độ từng phòng (`8m` / `16m` / `24m`). Tại điểm giao giữa phòng trần cao (`16m` hoặc `24m`) và hành lang trần thấp (`8m`), hàm `IsWallAtHeight()` so sánh `currentY >= GetTileCeilingHeight(x, y, data)` để tự động sinh tường bịt kín khoảng trống phía trên vòm cửa và mặt đáy vòm cửa, loại bỏ hoàn toàn lỗi nhìn xuyên ra ngoài không gian cảnh. Sàn gác lửng được dựng dạng hai mặt trên/dưới (`8.0m` và `7.0m`), kèm lan can, cột đỡ và lưới va chạm lăng trụ tam giác cho 2 nhịp cầu thang.

**Trang trí đa mô-đun & phân bố thùng gỗ bằng `PoissonDiskSampler` (`DungeonPropDecorator`):** Kiến trúc Facade phân rã lớp trang trí thành 6 tệp `partial` (`Spatial`, `Templates`, `Lighting`, `Mezzanine`, `Furniture`) và `DungeonStaticPropCombiner.cs`:
* `Spatial` & `Templates` tính toán tập `forbiddenTiles` (vùng đệm cửa, hành lang nối tâm phòng, chân thang/chiếu nghỉ) và kiểm tra vách tường đặc `HasSolidWall()` chống vật thể lơ lửng; 8 Wall Templates và 5 Prop Templates được xoay 4 góc, tách nguồn sáng và các Socket (`[Loot_Barrel_Socket]`, `[Loot_Chest_Socket]`, `[Key_Socket]`) trước khi ghi footprint vào `forbiddenTiles`.
* Trong `DungeonPropDecorator.Furniture.cs`, hàm `DecorateBreakableBarrels()` tích hợp trực tiếp thuật toán Bridson qua `PoissonDiskSampler.Sample(...)` [1] để rải tâm các cụm thùng gỗ đập được trên sàn tầng 1 với khoảng cách tối thiểu `barrelClusterMinDistance = 4.0m` (tự động thu hẹp cục bộ đối với phòng rất nhỏ để luôn lấy mẫu được điểm). Trong đó, `PoissonDiskSampler` được gia cố thêm vòng thử tối đa `k` lần ở pha chọn điểm mầm đầu tiên nhằm tránh tình trạng rớt mầm ở các phòng có gác lửng hoặc nhiều vùng cấm. Vị từ `isPositionAllowed` loại trừ các tọa độ rơi vào `forbiddenTiles` hoặc vùng gác lửng, sau đó `SpawnBarrelCluster()` sinh cụm `Solo`/`Pair`/`Trio` với loại thùng rút theo trọng số và ghi nhận ô đã dùng vào `forbiddenTiles` trước lượt rải đồ sàn `DecorateFloorScatter()` (Đoạn mã 4.3).

```csharp
// Đoạn mã 4.3: Tích hợp PoissonDiskSampler phân bố cụm thùng gỗ trong DungeonPropDecorator.Furniture.cs
float clusterMargin = Mathf.Max(0.5f, Mathf.Max(barrelPairSpacing, barrelTrioRadius));
float xMin = (b.x + 1) * tileSize + clusterMargin;
float xMax = (b.x + b.width - 1) * tileSize - clusterMargin;
float yMin = (b.y + 1) * tileSize + clusterMargin;
float yMax = (b.y + b.height - 1) * tileSize - clusterMargin;

float minSpan = Mathf.Min(xMax - xMin, yMax - yMin);
if (minSpan <= 0.5f) return;

float effectiveRadius = Mathf.Min(Mathf.Max(2.0f, barrelClusterMinDistance), minSpan * 0.85f);
List<Vector2> sampledPoints = PoissonDiskSampler.Sample(
    xMin, yMin, xMax, yMax, effectiveRadius, k: 30,
    isPositionAllowed: (pos) =>
    {
        Vector2Int tile = new Vector2Int(Mathf.FloorToInt(pos.x / tileSize), Mathf.FloorToInt(pos.y / tileSize));
        if (tile.x < b.x + 1 || tile.x >= b.x + b.width - 1 || tile.y < b.y + 1 || tile.y >= b.y + b.height - 1)
            return false;
        return !forbiddenTiles.Contains(tile) && (!room.hasMezzanine || !room.IsInMezzanine(tile.x, tile.y));
    }
);

if (sampledPoints.Count == 0) return;
ShuffleList(sampledPoints);

int placedClusters = 0;
foreach (var point in sampledPoints)
{
    if (placedClusters >= clusterCount) break;
    Vector2Int tile = new Vector2Int(Mathf.FloorToInt(point.x / tileSize), Mathf.FloorToInt(point.y / tileSize));
    if (forbiddenTiles.Contains(tile)) continue;

    SpawnBarrelCluster(new Vector3(point.x, 0f, point.y), interactablesGroup);
    forbiddenTiles.Add(tile);
    placedClusters++;
}
```

**Thứ tự gộp Mesh và đồng bộ `NavMeshModifier` trước khi nướng NavMesh:** Đây là ràng buộc thứ tự bắt buộc trong `DungeonRenderer.BuildMeshRoutine()`. Toàn bộ đồ tĩnh trong mỗi phòng được `DungeonStaticPropCombiner` gộp theo `Material` thành một Mesh 32-bit (`IndexFormat.UInt32`), lọc bỏ `MeshCollider` khỏi nhóm vật liệu nhẹ (`banner`, `cloth`, `flag`, `glass`, `rubble`, `plate`, `dish`, `bottle`) để giảm tải PhysX, và gắn `NavMeshModifier (area = 1, Not Walkable)` cho các khối vật cản (Đoạn mã 4.4). Các đối tượng tương tác (`Interactables`: thùng gỗ, rương, bục Boss) được tách riêng khỏi nhóm gộp mesh nhưng cũng gắn `NavMeshModifier` qua `EnsureNavMeshObstacleModifier()`. Chỉ sau khi hoàn tất toàn bộ bước này, `BakeAndValidateNavMesh()` mới gọi `navMeshSurface.BuildNavMesh()` và chạy `NavMesh.CalculatePath()` kiểm định đường leo cầu thang lên gác lửng.

```csharp
// Đoạn mã 4.4: Gộp Mesh theo Material và đánh dấu Not Walkable trong DungeonStaticPropCombiner.cs
GameObject combinedObj = new GameObject($"Room_{roomId}_StaticProps_{groupIdx++}");
combinedObj.transform.SetParent(targetParent, false);

Mesh combinedMesh = new Mesh();
combinedMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
combinedMesh.CombineMeshes(combines.ToArray(), true, true);

combinedObj.AddComponent<MeshFilter>().sharedMesh = combinedMesh;
MeshRenderer cmr = combinedObj.AddComponent<MeshRenderer>();
cmr.sharedMaterial = mat;
cmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

string matName = (mat != null) ? mat.name.ToLower() : "";
bool isNonCollidingMat = matName.Contains("banner") || matName.Contains("cloth") || matName.Contains("flag")
    || matName.Contains("glass") || matName.Contains("rubble") || matName.Contains("plate")
    || matName.Contains("dish") || matName.Contains("bottle");
if (!isNonCollidingMat)
{
    combinedObj.AddComponent<MeshCollider>().sharedMesh = combinedMesh;
    var navMod = combinedObj.AddComponent<Unity.AI.Navigation.NavMeshModifier>();
    navMod.overrideArea = true;
    navMod.area = 1; // Not Walkable
}
```

**Điều phối vòng đời Bộ ba Boss ngẫu nhiên:** Tại Đấu trường Bắc, `SelectRandomBossPrefab()` chọn ngẫu nhiên 1 trong 3 Prefab Boss kèm cờ `avoidConsecutiveDuplicateBoss` lọc bỏ Boss vừa xuất hiện ở tầng trước, và định vị qua socket theo dòng nhân vật (`[Boss_Socket]` cho `Ice Golem`; `[Ignis_Start_Socket]` cho hai biến thể Ignis). Khi mở Đại Môn, `BossIntroDirector` lắng nghe `BossArenaTrigger` và điều phối cắt cảnh qua `IBossEncounter` (`JumpDown` từ bục `12m` hoặc `WalkDownStairsRoutine()` xuống cầu thang). Khi Boss bị hạ, `BossEncounterEvents.RaiseBossDefeated` kích hoạt Hitlag kết liễu (`0.22s` ở `timeScale = 0.05f`), dựng Cổng Chiến Thắng và gọi `LootDropper.ConfigureBossSpecificLoot()` cấp nguyên liệu đặc thù theo đúng `BossKind`.

`[Placeholder: Hình 4.3: Ảnh đối chiếu phòng hầm ngục trước và sau khi trang trí Props (bao gồm các cụm thùng gỗ rải bằng PoissonDiskSampler), ánh sáng đuốc và cảnh Boss đứng trên BossPedestal]`

### 4.2.3. Hiện thực `ProceduralEnemySpawner.cs` và `AttackTokenDirector.cs`

`ProceduralEnemySpawner.SpawnEnemiesRoutine()` sinh biệt đội quái theo từng phòng (phân mảnh thời gian mỗi phòng/frame), bỏ qua `Boss Room` và sinh bình thường ở các phòng còn lại (kể cả `Start Room` để bảo đảm nhịp độ giao chiến sớm). Tọa độ từng thành viên trong cụm (`squadClusterRadius = 3.0m`, giãn cách nội bộ `1.7m`, giãn cách giữa các cụm `8.5m`) được kiểm tra va chạm `Physics.CheckSphere(..., 0.45f)` và nắn chuẩn lên mặt lưới đi được bằng `NavMesh.SamplePosition()` kèm kiểm tra độ lệch cao độ `maxElevationDelta` (`2.0m` tầng trệt, `1.5m` tầng 2) trước khi `agent.Warp(validPos)`.

Ở tầng điều phối giao tranh, `AttackTokenDirector` vận hành bể vé kép tách biệt nhóm cận chiến và tầm xa, mở rộng số vé theo độ sâu tầng (`ApplyFloorTokenScaling`: `1/1` ở Tầng 1–3, `2/1` ở Tầng 4–5, `2/2` từ Tầng 6+ kèm rút ngắn độ trễ giữa hai đòn) và tự động thu hồi vé quá hạn trong `Update()` nếu quái giữ vé vượt `tokenHoldTimeout = 4.0s` (tránh tình trạng kẹt vé khi quái bị ngắt chiêu hoặc vướng địa hình).

---

## 4.3. Cài đặt và huấn luyện Bộ ba Boss AI với ML-Agents

Hệ thống Boss AI tuân thủ kiến trúc tách biệt **Body (`*Controller`) – Brain (`*Agent`)** gắn kết qua giao diện `IBossEncounter` như đã thiết kế ở Hình 3.4 và Bảng 3.2 (Chương 3).

### 4.3.1. Hiện thực các lớp Body (`IceGolemController`, `RedIgnisController`, `DarknessIgnisController`)

Các lớp Body triển khai chi tiết bộ kỹ năng, hitbox và hiệu ứng đặc thù cho từng Trùm, đồng thời xử lý ba bài toán kỹ thuật phát sinh trong giao tranh thời gian thực:

* **Chống xuyên Đại Môn ở tốc độ cao (`IceGolemController.cs`):** Với chiêu lao húc `RunAttack` (`22.0 m/s`), Boss có nguy cơ xuyên qua collider mỏng của Đại Môn hoặc tường đấu trường trong một bước `FixedUpdate`. Giải pháp kết hợp kẹp biên hình học `BossArenaBoundsHelper.ClampToArenaSafeBounds()` (giữ khoảng cách an toàn tối thiểu `2.5m` tới cửa cổng), quét thể tích `Physics.SphereCast(baseOrigin, 1.2f, dir, ...)` cộng 3 tia `RaycastAll` phía trước, và chiếu vector di chuyển lên mặt phẳng tiếp tuyến tường bằng `Vector3.ProjectOnPlane` để Boss trượt dọc theo mép tường thay vì kẹt cứng.
* **Vệt kiếm nội suy mượt và thức tỉnh Phase 2 (`RedIgnisController.cs` & `IgnisSwordTrail.cs`):** Tại $\le 50\%$ HP, `Red Ignis` kích hoạt `SwordCastingRoutine()` thắp lửa thân kiếm và cộng vĩnh viễn `+10` sát thương gốc. Để vệt kiếm `IgnisSwordTrail` không bị gãy khúc do tốc độ animation không đều, `LateUpdate()` áp dụng hai tầng lọc (lọc thông thấp `motionSmoothing = 0.45f` và giảm chấn trục đứng `verticalJitterDamping = 0.35f`) trước khi nội suy đường cong `Catmull-Rom Spline` (`splineSubdivisions = 3`) thành lưới ribbon động `mesh.MarkDynamic()`.
* **Dịch chuyển 5 pha né tường (`DarknessIgnisController.TeleportSlashRoutine`) và Vật lý vải `SpringBone`:** Chiêu dịch chuyển của `Darkness Ignis` thực thi 5 pha liên hoàn, trong đó pha tái hiện bắn `Physics.Raycast()` trước mặt người chơi (`1.8m`) để tự động rút ngắn khoảng cách hoặc chuyển ra sau lưng nếu gặp tường, rồi kẹp qua `ClampToArenaSafeBounds(..., 2.2f)`. Song song đó, `IgnisClothMotionBase` (kế thừa `ForceProvider` của gói `com.unity.springbone`) chạy tích phân Verlet ở bước cố định `60 Hz` với `16` collider giải phẫu chống xuyên thân cho `14 SpringBone` của `Red Ignis` và `11 SpringBone` của `Darkness Ignis`, tự động reset dáng vải khi dịch chuyển vượt `1.5m` để tránh kéo giãn lưới.

### 4.3.2. Hiện thực các lớp Brain (`*Agent`) và Bot đối luyện `PlayerBotAI.cs`

Ba lớp `IceGolemAgent`, `RedIgnisAgent` và `DarknessIgnisAgent` kế thừa `Unity.MLAgents.Agent` [3], thu thập vector quan sát chỉ đọc từ người chơi (`27–29` floats theo Bảng 3.3), áp dụng cơ chế che chắn hành động theo ngữ cảnh `WriteDiscreteActionMask()` (khóa toàn bộ khi chờ cutscene/suy yếu/chưa hết pacing cooldown, khóa hướng lùi khi vượt tầm vàng chống kiting, khóa lặp chiêu vừa dùng và kiểm tra tầm đánh hiệu dụng khớp với hitbox của Controller — Đoạn mã 4.5). Trong `OnActionReceived()`, hai bộ lọc `movePersistenceTime` và `Strafe Directional Lock` (`minStrafeDistance = 2.5m`, `minStrafeDuration = 1.2s`) loại bỏ hoàn toàn rung lắc chuyển hướng, còn cờ `HasDungeonCampaign()` giúp Agent bỏ qua hàm hồi phục Player trong `OnEpisodeBegin()` khi đang chạy chiến dịch hầm ngục.

```csharp
// Đoạn mã 4.5: Che chắn hành động theo pacing, chống lặp chiêu và tầm đánh trong DarknessIgnisAgent.cs (dòng 880-932)
if (Time.time < controller.NextAttackAllowedTime)
{
    for (int i = 1; i <= 5; i++) SafeMask(actionMask, 1, i, false);
    return;
}

// Khóa chiêu vừa dùng để tránh lặp lại 1 chiêu 2 lần liên tiếp
if (lastUsedSkillIndex != -1)
    SafeMask(actionMask, 1, lastUsedSkillIndex + 1, false);

for (int skillIdx = 0; skillIdx < 5; skillIdx++)
{
    int actionIndex = skillIdx + 1;
    if (!controller.CanCastAttack(skillIdx))
    {
        SafeMask(actionMask, 1, actionIndex, false);
        continue;
    }

    bool isRangeValid = true;
    switch (skillIdx)
    {
        case 0: if (dist > controller.HorizontalSlashMaxDistance) isRangeValid = false; break;
        case 1:
            float maxJump = controller.JumpLeapDistance + controller.JumpStopOffset + 2f;
            if (dist < 3.5f || dist > maxJump) isRangeValid = false;
            break;
        case 2: if (dist > controller.ComboAttackReach + 1.2f) isRangeValid = false; break;
        case 3: if (dist < 3.0f || dist > 22.0f) isRangeValid = false; break;
        case 4: if (dist > controller.AttackSlashMaxDistance) isRangeValid = false; break;
    }
    if (!isRangeValid) SafeMask(actionMask, 1, actionIndex, false);
}
```

Để tự động hóa quá trình huấn luyện hàng chục nghìn bước mà không can thiệp sửa mã nguồn nhân vật người chơi, `PlayerBotAI.cs` áp dụng kỹ thuật **`System.Reflection`** trong `Awake()` (Đoạn mã 4.6) để ánh xạ trực tiếp các phương thức chiến đấu nội bộ của `PlayerCombat` và đồng bộ hai chiều trường `isRolling` sang `PlayerController`, vận hành qua máy trạng thái hữu hạn 9 trạng thái (bao gồm né lộn, Parry và uống máu giả lập `1.2s` để kích hoạt phản xạ *Heal-Punish* ở Boss).

```csharp
// Đoạn mã 4.6: Ánh xạ Reflection không xâm lấn trên PlayerCombat/PlayerController trong PlayerBotAI.cs
var flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
if (playerCombat != null)
{
    var combatType = playerCombat.GetType();
    normalAttackMethod = combatType.GetMethod("ExecuteNormalAttack", flags);
    advanceComboMethod = combatType.GetMethod("AdvanceCombo", flags);
    chargeAttackMethod = combatType.GetMethod("ExecuteChargeAttack", flags);
    parryMethod = combatType.GetMethod("ExecuteParry", flags);
    counterAttackMethod = combatType.GetMethod("ExecuteCounterAttack", flags);
    skillEMethod = combatType.GetMethod("ExecuteSkillE", flags);
    skillQMethod = combatType.GetMethod("ExecuteSkillQ", flags);
}
if (playerController != null)
{
    isRollingField = typeof(PlayerController).GetField("isRolling", flags);
}
```

### 4.3.3. Quy trình huấn luyện PPO đa sàn đấu và đóng gói ONNX

Cả ba tác tử Boss đều sử dụng thuật toán PPO [6] với bộ siêu tham số thống nhất trong thư mục `MLAgents/Config/` (`IceGolem_PPO.yaml`, `RedIgnis_PPO.yaml`, `DarknessIgnis_PPO.yaml`), được tổng hợp tại Bảng 4.1.

**Bảng 4.1.** *Bộ siêu tham số cấu hình huấn luyện PPO trong `MLAgents/Config/*_PPO.yaml`*

| Siêu tham số | Giá trị cấu hình | Vai trò trong bài toán huấn luyện Boss |
| :--- | :---: | :--- |
| `buffer_size` / `batch_size` | `2048` / `256` | Thu thập đủ nhiều pha giao chiến trước mỗi đợt cập nhật với 8 mini-batches |
| `num_epoch` | `3` | Giới hạn số lượt duyệt lại buffer, tránh chính sách quá khớp dữ liệu cũ |
| `learning_rate` | `0.0003` (`linear`) | Tốc độ học khởi điểm $3 \times 10^{-4}$ giảm tuyến tính về 0 theo `max_steps = 1000000` |
| `epsilon` ($\epsilon$) | `0.2` | Ngưỡng cắt tỉ lệ xác suất $[0.8, 1.2]$ trong $L^{CLIP}$, ngăn sụp đổ chính sách |
| `beta` ($\beta$) | `0.005` | Trọng số Entropy duy trì khám phá chuỗi chiêu thức và hướng dạt sườn |
| `lambd` ($\lambda$) / `gamma` ($\gamma$) | `0.95` / `0.99` | Cân bằng ước lượng GAE và coi trọng phần thưởng kết thúc hiệp đấu |
| `time_horizon` | `128` | Độ dài đoạn quỹ đạo tối đa trước khi cắt ước lượng giá trị cho GAE |
| `hidden_units` / `num_layers` | `256` / `3` (`normalize: true`) | Mạng MLP 3 tầng ẩn × 256 nút kèm chuẩn hóa động đầu vào theo trung bình/phương sai chạy |

Quá trình huấn luyện được tăng tốc theo kiến trúc **Đa sàn đấu song song (Multi-Arena Parallel Training)**: nhân bản nhiều Prefab đấu trường (`IceGolemBattleArena`, `RedIgnisBattleArena`, `DarknessIgnisBattleArena`) trong cùng một Scene kết hợp `--time-scale=10` trên CLI `mlagents-learn`. Trọng tài Arena tự động hồi phục tài nguyên, đặt lại vị trí và bỏ qua cutscene chiến thắng khi phát hiện không phải môi trường chiến dịch.

Sau huấn luyện, ba mô hình trọng số xuất xưởng được nhúng trực tiếp vào trường `m_Model` trên `BehaviorParameters` của các Prefab tương ứng (`m_BehaviorType: 0`, tự động chạy suy luận ONNX khi không kết nối Python Trainer):
* `Assets/TrainingAI/IceGolem_Run11/IceGolemSoulsAI/IceGolemSoulsAI-39888.onnx` (`Boss_IceGolem.prefab`)
* `Assets/TrainingAI/RedIgnis_Run06/RedIgnisSoulsAI/RedIgnisSoulsAI-52580.onnx` (`Boss_RedIgnis.prefab`)
* `Assets/TrainingAI/DarknessIgnis_Run01/DarknessIgnisSoulsAI/DarknessIgnisSoulsAI-38272.onnx` (`Boss_DarknessIgnis.prefab`)

Khi đóng gói ra bản `.exe` và `.apk`, `com.unity.ai.inference 2.6.1` thực thi suy luận đồ thị ONNX hoàn toàn cục bộ trên thiết bị người chơi mà không phụ thuộc Python hay PyTorch [10].

`[Placeholder: Hình 4.4: Cảnh huấn luyện đa sàn đấu song song (Multi-Arena Training) với PlayerBotAI và cấu hình BehaviorParameters gắn tệp .onnx trên Prefab Boss]`

---

## 4.4. Cài đặt các phân hệ RPG, Tối ưu hóa Hiệu năng & Đóng gói Đa nền tảng

### 4.4.1. Cài đặt chiến đấu, trang bị ngẫu nhiên, nhiệm vụ và lưu trữ

* **Chiến đấu Souls-like (`PlayerCombat`, `WeaponHitbox`, `Health`, `DamageNumberManager`):** `PlayerCombat` xử lý chuỗi đánh 3 nhịp, gồng lực (`0.35s`), cửa sổ đỡ phản đòn (`0.28s` / phản công `1.2s`) và 3 kỹ năng dùng Spirit (`E`, `Q`, `R`). `WeaponHitbox` dùng `HashSet<IDamageable>` bảo đảm mỗi nhát chém chỉ tính trúng 1 lần trên mỗi mục tiêu, tính bạo kích, kích hoạt phù phép và điều phối *Hitlag* (`0.18s` ưu tiên đòn kết liễu). `Health.TakeDamage()` áp dụng công thức giảm giáp ARPG (Mục 3.4.1), đồng bộ máu xuyên tầng qua `GameManager` và lấy đối tượng số sát thương bay từ Object Pool 40 `TextMeshPro` 3D để tránh phát sinh rác bộ nhớ (Zero GC).
* **Sinh thuộc tính ngẫu nhiên theo trọng số (`EquipmentAffixGenerator.cs`):** Thực hiện 3 pha như thiết kế ở Mục 3.4.2; trong đó bước sinh dòng phụ sử dụng thuật toán lấy mẫu không hoàn lại theo trọng số (*Weighted Random Without Replacement* — Đoạn mã 4.7) sau khi đã loại bỏ chỉ số trùng với dòng chính.

```csharp
// Đoạn mã 4.7: Lấy mẫu dòng phụ không hoàn lại theo trọng số trong EquipmentAffixGenerator.cs (dòng 297-326)
for (int i = 0; i < subStatCount && availableTypes.Count > 0; i++)
{
    int totalWeight = 0;
    for (int j = 0; j < availableTypes.Count; j++)
        totalWeight += GetSubStatWeight(availableTypes[j], item.ItemType);

    int randomVal = UnityEngine.Random.Range(0, totalWeight);
    int currentSum = 0;
    int pickedIndex = 0;
    for (int j = 0; j < availableTypes.Count; j++)
    {
        currentSum += GetSubStatWeight(availableTypes[j], item.ItemType);
        if (randomVal < currentSum) { pickedIndex = j; break; }
    }

    SubStatType pickedType = availableTypes[pickedIndex];
    availableTypes.RemoveAt(pickedIndex);
    affix.subStats.Add(new SubStatEntry(pickedType, RollSubStatValue(pickedType, rarity)));
}
```

* **Kinh tế, Nhiệm vụ và Lưu trữ (`BlacksmithUIController`, `ShopUIController`, `QuestManager`, `SaveManager`):** Lò rèn tính chi phí cường hóa động trên 3 chiều $\text{ItemType} \times \text{Rarity} \times \text{Level}$ và áp dụng 10 phù phép tại các mốc `+1/+3/+5`; `QuestManager` duy trì `questRegistry` độc lập xuyên cảnh cho 19 nhiệm vụ; `SaveManager` tuần tự hóa trạng thái sang JSON (`savegame.json`) bằng `JsonUtility` theo cơ chế ghi qua tệp tạm `savegame.json.tmp` chống hỏng dữ liệu khi ngắt kết nối đột ngột.

`[Placeholder: Hình 4.5: Giao diện Túi đồ 2 cửa sổ kèm Popup Procedural Affixes và Giao diện Lò rèn Haven (Before/After +1..+5 và Phù phép thức tỉnh)]`

### 4.4.2. Cài đặt tải bất đồng bộ 2 pha, Bản đồ kép và Công cụ kiểm thử

* **Tải bất đồng bộ 2 pha (`LoadingScreenManager.cs`):** Tách thanh tiến trình thành Pha 1 (`0–40%`, gọi `SceneManager.LoadSceneAsync` với `allowSceneActivation = false`) và Pha 2 (`40–100%`, chạy coroutine `DungeonManager.GenerateWorldRoutine()` phân mảnh thời gian từng phòng) với thời lượng tối thiểu `1.6s`, triệt tiêu hiện tượng nghẽn khung hình khi chuyển cảnh vào hầm ngục.
* **Hệ thống Bản đồ kép (`DungeonMapManager`, `VillageMapManager`):** Hiển thị qua phím `M` (`sortingOrder = 25`), hỗ trợ kéo Pan và Pinch-Zoom đa điểm: bản đồ hầm ngục dựng UI 9-slice khớp dữ liệu BSP kèm *Fog of War* 3 trạng thái; bản đồ Làng Haven quy đổi tọa độ 3D sang không gian ảnh trực giao theo các mốc địa danh chuẩn.
* **Bảng kiểm thử nhanh (`AdminCheatManager.cs`):** Kích hoạt qua phím `~`, `F1` hoặc `F2` (chi tiết 5 thẻ lệnh ở Phụ lục C.4), hỗ trợ ma trận dịch chuyển 6 mốc mỗi cảnh, xoay vòng đổi Boss tại Đại Môn (`CycleBossAtGate`), Creative Mode toàn bộ 62 `ItemData` và sinh bia tập đánh `10,000 HP` (`0 DEF`).

`[Placeholder: Hình 4.6: Màn hình Loading Screen 2 pha và giao diện Bản đồ kép (Dungeon Map Fog of War & Village Map Làng Haven)]`

### 4.4.3. Các giải pháp tối ưu hóa hiệu năng đạt 110+ FPS trên PC

Hai cảnh chính của trò chơi đối mặt với hai điểm nghẽn khác nhau: `DungeonScene` có hàng trăm ngọn đuốc, hàng trăm mảnh đạo cụ và gần 200 quái vật trên diện tích $100\text{m} \times 130\text{m}$; `LandScene` có địa hình Terrain rộng, hàng trăm đạo cụ nhỏ và 61+ NPC tuần tra. Hệ thống áp dụng đồng bộ các giải pháp tối ưu trong Bảng 4.2.

**Bảng 4.2.** *Tổng hợp thông số kỹ thuật của các mô-đun tối ưu hóa hiệu năng (trích xuất từ mã nguồn)*

| Mô-đun tối ưu | Đối tượng quản lý | Cơ chế & Tham số mặc định trong mã nguồn | Tác động hiệu năng |
| :--- | :--- | :--- | :--- |
| **`DungeonStaticPropCombiner`** | Đạo cụ tĩnh từng phòng | Gộp Mesh theo `Material` (`UInt32`), tắt bóng đổ tĩnh, bỏ `MeshCollider` cho vải/thủy tinh/đĩa/rác nhỏ | Giảm hàng trăm lệnh vẽ xuống 1/Material/Phòng; giảm tải PhysX |
| **`DungeonLightOptimizer`** | Đèn đuốc, hạt VFX, bóng đổ | Culling 3 vùng cự ly dùng `sqrMagnitude`: bóng đuốc $\le 36\text{m}$ (tối đa `4` đèn gần nhất, đệm `5m`); đèn/hạt $\le 80\text{m}$ (đệm `6m`); tắt Directional Light cường độ $\le 0.01$ | Triệt tiêu cảnh báo Shadow Atlas; giải phóng GPU Shadow Pass |
| **`DungeonEnemyOptimizer`** | Toàn bộ quái vật (~200 con) | 3 vùng LOD: Thức `< 40m`, đệm `40–48m` (`cullingBufferDistance = 8m`), ngủ `> 48m`; Time-Slicing `4` batch mỗi `0.12s` (`0.03s`/batch) | Giảm tải CPU Animator, `NavMeshAgent` và AI về 0% cho quái ở xa |
| **`LandSceneOptimizerEditor`** & **`NpcPatrol`** | Terrain, sỏi, làng, 61+ NPC | Gộp `94` viên sỏi thành 1 Mesh (giảm 93 Draw Calls); Static batching `214` vật thể; Terrain `drawInstanced = true`, `treeDist = 200m`; NPC LOD `< 40m` thức / `> 48m` ngủ | Tối ưu đồng thời CPU lẫn GPU Draw Calls tại Làng Haven |

Trên cả `DungeonLightOptimizer` và `DungeonEnemyOptimizer`, khoảng cách được tính bằng bình phương khoảng cách (`sqrMagnitude`) để tránh phép khai căn bậc hai, kết hợp vùng đệm trễ (*Hysteresis Buffer*) chống hiện tượng nhấp nháy bật/tắt liên tục khi người chơi đứng tại ranh giới. Riêng `DungeonEnemyOptimizer` phân chia danh sách quái thành `timeSliceBatches = 4` nhóm quét luân phiên mỗi `0.03s` nhằm san phẳng tải CPU giữa các khung hình, đồng thời đánh thức quái tức thì khi dính đòn từ xa (Đoạn mã 4.8).

```csharp
// Đoạn mã 4.8: Phân mảnh thời gian 4 batch và ngủ đông Hysteresis trong DungeonEnemyOptimizer.cs (dòng 212-253)
private void ProcessCurrentBatch()
{
    if (managedEnemies.Count == 0 || playerTransform == null) return;

    int total = managedEnemies.Count;
    int batchSize = Mathf.CeilToInt((float)total / Mathf.Max(1, timeSliceBatches));
    int startIndex = currentBatchIndex * batchSize;
    int endIndex = Mathf.Min(startIndex + batchSize, total);

    Vector3 pPos = playerTransform.position;
    float wakeDistSq = wakeDistance * wakeDistance;
    float sleepDistSq = (wakeDistance + cullingBufferDistance) * (wakeDistance + cullingBufferDistance);

    for (int i = startIndex; i < endIndex; i++)
    {
        EnemyAIBase enemy = managedEnemies[i];
        if (enemy == null) continue;
        float dX = pPos.x - enemy.transform.position.x;
        float dZ = pPos.z - enemy.transform.position.z;
        float sqrDist = dX * dX + dZ * dZ;

        if (enemy.IsSleeping && sqrDist <= wakeDistSq) enemy.SetHibernation(false);
        else if (!enemy.IsSleeping && sqrDist > sleepDistSq) enemy.SetHibernation(true);
    }

    UpdateStatsCount();
    currentBatchIndex = (currentBatchIndex + 1) % Mathf.Max(1, timeSliceBatches);
}
```

### 4.4.4. Tối ưu và đóng gói đa nền tảng Android

Bản xuất bản Android được biên dịch với Scripting Backend **IL2CPP**, kiến trúc **ARM64**, tối thiểu **API Level 26+** và khóa tỷ lệ tối đa `androidMaxAspectRatio: 1.777778` (`16:9`) [9]. Hồ sơ `Mobile_RPAsset` tắt đổ bóng đèn phụ (`m_AdditionalLightShadowsSupported = 0`), tắt `SoftShadows` và co dãn `renderScale` (`0.60 / 0.75 / 0.85 / 1.0`) qua `SettingsManager` song song với giới hạn số đèn đuốc hoạt động đồng thời trên `DungeonLightOptimizer` (`10 / 14 / 18 / 22` đèn) và thu hẹp bán kính thức tỉnh quái về `20m` ở mức đồ họa thấp. Ở tầng giao diện, `MobileControlsManager` chuyển đổi sang `FloatingJoystick` và cụm nút cảm ứng (tự gọi `ResetAllStates()` khi mở modal), `SafeAreaFitter` chuẩn hóa `Screen.safeArea` thành neo `0..1` né tai thỏ, còn `ThirdPersonCamera` và `AspectRatioLetterbox` thêm dải đen đối xứng hai bên (*Pillarbox*) giữ chuẩn bố cục `16:9` trên màn hình `20:9`.

`[Placeholder: Hình 4.7: Giao diện Admin Cheat Console trong trò chơi và ảnh chụp màn hình bản build Android APK với FloatingJoystick, SafeAreaFitter và Pillarbox 16:9]`

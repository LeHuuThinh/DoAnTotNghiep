using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// Công cụ đo đạc thực nghiệm tự động 10 lượt sinh hầm ngục PCG (phục vụ Bảng 5.2 Chương 5).
/// Không ghi đè thông số Inspector (Non-Destructive Tooling).
/// </summary>
public static class PCGBenchmarkEditor
{
    private const int RunCount = 10;

    private struct RunMetrics
    {
        public int totalRooms;
        public int mezzanineRooms;
        public int treasureRooms;
        public int bossGraphDistance;
        public int navConnected;
        public double elapsedMs;
    }

    [MenuItem("Infinite Labyrinth/PCG/Chạy Benchmark PCG 10 Lượt (Bảng 5.2)", false, 15)]
    public static void RunBenchmark10()
    {
        DungeonManager manager = UnityEngine.Object.FindAnyObjectByType<DungeonManager>();
        if (manager == null || manager.generator == null || manager.dungeonRenderer == null)
        {
            EditorUtility.DisplayDialog(
                "Không tìm thấy DungeonManager",
                "Hãy mở scene DungeonScene.unity (có sẵn DungeonManager, BSPGenerator và DungeonRenderer) rồi chạy lại.",
                "Đóng"
            );
            return;
        }

        List<RunMetrics> results = new List<RunMetrics>(RunCount);

        try
        {
            for (int i = 0; i < RunCount; i++)
            {
                EditorUtility.DisplayProgressBar(
                    "PCG Benchmark (N = 10)",
                    $"Đang sinh và kiểm định NavMesh lượt {i + 1}/{RunCount}...",
                    (float)i / RunCount
                );

                Stopwatch sw = Stopwatch.StartNew();
                DungeonData data = manager.generator.Generate();
                manager.dungeonRenderer.BuildMesh(data);
                sw.Stop();

                int mezzCount = 0;
                int treasureCount = 0;
                if (data != null && data.roomDataList != null)
                {
                    foreach (var room in data.roomDataList)
                    {
                        if (room.hasMezzanine) mezzCount++;
                        if (room.type == RoomType.Treasure) treasureCount++;
                    }
                }

                int totalRooms = (data != null && data.roomDataList != null) ? data.roomDataList.Count : 0;
                int bossDist = (data != null && data.bossRoom != null) ? data.bossRoom.graphDistance : 0;
                int navConnected = (manager.dungeonRenderer.debugNavMeshPaths != null)
                    ? manager.dungeonRenderer.debugNavMeshPaths.Count
                    : 0;

                results.Add(new RunMetrics
                {
                    totalRooms = totalRooms,
                    mezzanineRooms = mezzCount,
                    treasureRooms = treasureCount,
                    bossGraphDistance = bossDist,
                    navConnected = navConnected,
                    elapsedMs = sw.Elapsed.TotalMilliseconds
                });
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        PrintSummaryToConsole(results);
    }

    private static void PrintSummaryToConsole(List<RunMetrics> results)
    {
        if (results.Count == 0) return;

        double sumRooms = 0, sumMezz = 0, sumTreasure = 0, sumDist = 0, sumMs = 0;
        int totalNavConnected = 0;
        int totalNavMezz = 0;

        StringBuilder sb = new StringBuilder();
        sb.AppendLine("<b>[PCG Benchmark N=10] Kết quả sẵn sàng điền vào Bảng 5.2:</b>");
        sb.AppendLine("| Lượt chạy | Tổng số phòng | Phòng Gác lửng / Kho báu | Khoảng cách tới Boss (`graphDistance`) | Liên thông NavMesh tầng 2 (`đạt / tổng`) | Thời gian sinh PCG (`ms`) |");
        sb.AppendLine("| :---: | :---: | :---: | :---: | :---: | :---: |");

        for (int i = 0; i < results.Count; i++)
        {
            RunMetrics r = results[i];
            sumRooms += r.totalRooms;
            sumMezz += r.mezzanineRooms;
            sumTreasure += r.treasureRooms;
            sumDist += r.bossGraphDistance;
            sumMs += r.elapsedMs;
            totalNavConnected += r.navConnected;
            totalNavMezz += r.mezzanineRooms;

            sb.AppendLine($"| Run #{i + 1:00} | {r.totalRooms} | {r.mezzanineRooms} / {r.treasureRooms} | {r.bossGraphDistance} | {r.navConnected} / {r.mezzanineRooms} | {r.elapsedMs:F1} |");
        }

        int n = results.Count;
        double meanRooms = sumRooms / n;
        double meanMezz = sumMezz / n;
        double meanTreasure = sumTreasure / n;
        double meanDist = sumDist / n;
        double meanMs = sumMs / n;

        double varRooms = 0, varDist = 0, varMs = 0;
        foreach (var r in results)
        {
            varRooms += Math.Pow(r.totalRooms - meanRooms, 2);
            varDist += Math.Pow(r.bossGraphDistance - meanDist, 2);
            varMs += Math.Pow(r.elapsedMs - meanMs, 2);
        }

        double stdRooms = Math.Sqrt(varRooms / n);
        double stdDist = Math.Sqrt(varDist / n);
        double stdMs = Math.Sqrt(varMs / n);
        double navPct = (totalNavMezz > 0) ? (100.0 * totalNavConnected / totalNavMezz) : 100.0;

        sb.AppendLine($"| **Trung bình / Tổng hợp ($N=10$)** | **{meanRooms:F1} ± {stdRooms:F1}** | **{meanMezz:F1} / {meanTreasure:F1}** | **{meanDist:F1} ± {stdDist:F1}** | **{totalNavConnected} / {totalNavMezz} ({navPct:F1}%)** | **{meanMs:F1} ± {stdMs:F1}** |");

        Debug.Log(sb.ToString());
    }
}

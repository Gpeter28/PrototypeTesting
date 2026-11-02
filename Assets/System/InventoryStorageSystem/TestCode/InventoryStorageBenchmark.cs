using global::System;
using global::System.Collections.Generic;
using global::System.Diagnostics;
using global::System.Globalization;
using global::System.IO;
using global::System.Linq;
using global::System.Text;

namespace Peter28.System.InventoryStorageSystem
{
    public static class InventoryStorageBenchmark
    {
        public const int Rounds = 7;
        public const int QueryIterations = 100000;
        public const int SearchIterations = 2000;
        private static long sink;
        private static bool allocationCounterAvailable;

        public static string Run(string outputDirectory, string environment)
        {
            allocationCounterAvailable = ProbeAllocationCounter();
            int assertions = InventoryStorageVerification.Run();
            List<InventoryBenchmarkSample> samples = new List<InventoryBenchmarkSample>();
            int[,] dimensions =
            {
                {
                    10, 10
                },
                {
                    16, 16
                },
                {
                    20, 20
                },
                {
                    65, 8
                }
            };
            int[] fills =
            {
                0, 50, 90
            };
            int[] sizes =
            {
                2, 3, 4
            };
            foreach (int fill in fills)
            {
                for (int dimension = 0; dimension < dimensions.GetLength(0); dimension++)
                {
                    foreach (int size in sizes)
                    {
                        InventoryBenchmarkWorkload workload = new InventoryBenchmarkWorkload(
                            dimensions[dimension, 0], dimensions[dimension, 1], fill, size);
                        MeasureScenario(workload, samples);
                    }
                }
            }

            Directory.CreateDirectory(outputDirectory);
            File.WriteAllText(Path.Combine(outputDirectory, "samples.csv"), SamplesCsv(samples), new UTF8Encoding(false));
            File.WriteAllText(Path.Combine(outputDirectory, "summary.csv"), SummaryCsv(samples), new UTF8Encoding(false));
            string report = BuildReport(samples, environment, assertions);
            string reportPath = Path.Combine(outputDirectory, "Results.md");
            File.WriteAllText(reportPath, report, new UTF8Encoding(false));
            GC.KeepAlive(sink);
            return reportPath;
        }

        private static void MeasureScenario(InventoryBenchmarkWorkload workload, List<InventoryBenchmarkSample> samples)
        {
            SquareInventoryGrid[] grids = InventoryStorageVerification.CreateGrids(workload.Width, workload.Height);
            double[] constructionBytes = new double[grids.Length];
            for (int storage = 0; storage < grids.Length; storage++)
            {
                constructionBytes[storage] = MeasureConstruction(storage, workload.Width, workload.Height);
                workload.Seed(grids[storage]);
            }

            foreach (InventoryBenchmarkOperation operation in Enum.GetValues(typeof(InventoryBenchmarkOperation)))
            {
                int iterations = operation == InventoryBenchmarkOperation.FindFirst ? SearchIterations : QueryIterations;
                long expected = workload.Run(grids[1], operation, iterations);
                foreach (SquareInventoryGrid grid in grids)
                {
                    long actual = workload.Run(grid, operation, iterations);
                    if (actual != expected)
                    {
                        throw new InvalidOperationException("Benchmark checksums disagree: " + operation);
                    }

                    sink = actual;
                }

                double[,] times = new double[grids.Length, Rounds];
                long[,] allocations = new long[grids.Length, Rounds];
                // Rotate the first implementation each round to reduce fixed-order bias.
                for (int round = 0; round < Rounds; round++)
                {
                    for (int order = 0; order < grids.Length; order++)
                    {
                        int storage = (order + round) % grids.Length;
                        long bytesBefore = allocationCounterAvailable ? GC.GetAllocatedBytesForCurrentThread() : 0;
                        long start = Stopwatch.GetTimestamp();
                        long checksum = workload.Run(grids[storage], operation, iterations);
                        long end = Stopwatch.GetTimestamp();
                        long allocated = allocationCounterAvailable ? GC.GetAllocatedBytesForCurrentThread() - bytesBefore : -1;
                        if (checksum != expected)
                        {
                            throw new InvalidOperationException("A timed sample changed the result.");
                        }

                        sink = checksum;
                        times[storage, round] = (end - start) * (1000000000.0 / Stopwatch.Frequency) / iterations;
                        allocations[storage, round] = allocated;
                    }
                }

                for (int storage = 0; storage < grids.Length; storage++)
                {
                    for (int round = 0; round < Rounds; round++)
                    {
                        samples.Add(new InventoryBenchmarkSample
                        {
                            Workload = workload,
                            Storage = grids[storage].StorageName,
                            Operation = operation,
                            Round = round + 1,
                            Iterations = iterations,
                            PayloadBytes = grids[storage].OccupancyPayloadBytes,
                            ConstructionBytes = constructionBytes[storage],
                            NanosecondsPerOperation = times[storage, round],
                            AllocatedBytes = allocations[storage, round],
                            Checksum = expected
                        });
                    }
                }
            }
        }

        private static double MeasureConstruction(int storage, int width, int height)
        {
            if (!allocationCounterAvailable)
            {
                return -1;
            }

            const int count = 256;
            SquareInventoryGrid[] keepAlive = new SquareInventoryGrid[count];
            SquareInventoryGrid warmup = CreateGrid(storage, width, height);
            GC.KeepAlive(warmup);
            long start = GC.GetAllocatedBytesForCurrentThread();
            for (int index = 0; index < count; index++)
            {
                keepAlive[index] = CreateGrid(storage, width, height);
            }

            long allocated = GC.GetAllocatedBytesForCurrentThread() - start;
            GC.KeepAlive(keepAlive);
            return allocated / (double)count;
        }

        private static bool ProbeAllocationCounter()
        {
            try
            {
                long before = GC.GetAllocatedBytesForCurrentThread();
                byte[] probe = new byte[4096];
                long after = GC.GetAllocatedBytesForCurrentThread();
                GC.KeepAlive(probe);
                return after - before >= probe.Length;
            }
            catch (NotSupportedException)
            {
                return false;
            }
        }

        private static SquareInventoryGrid CreateGrid(int storage, int width, int height)
        {
            switch (storage)
            {
                case 0:
                    return new BitInventoryGrid(width, height);
                case 1:
                    return new BoolInventoryGrid(width, height);
                case 2:
                    return new ItemIdInventoryGrid(width, height);
                default:
                    throw new ArgumentOutOfRangeException(nameof(storage));
            }
        }

        private static string SamplesCsv(List<InventoryBenchmarkSample> samples)
        {
            StringBuilder csv = new StringBuilder();
            csv.AppendLine("width,height,cells,target_fill_percent,actual_fill_percent,item_size,storage,operation,round,iterations,ns_per_operation,allocated_bytes,payload_bytes,construction_bytes,checksum");
            foreach (InventoryBenchmarkSample sample in samples)
            {
                csv.AppendLine(Prefix(sample) + "," + sample.Round + "," + sample.Iterations + ","
                    + Number(sample.NanosecondsPerOperation) + "," + OptionalNumber(sample.AllocatedBytes) + ","
                    + sample.PayloadBytes + "," + OptionalNumber(sample.ConstructionBytes) + "," + sample.Checksum);
            }

            return csv.ToString();
        }

        private static string SummaryCsv(List<InventoryBenchmarkSample> samples)
        {
            StringBuilder csv = new StringBuilder();
            csv.AppendLine("width,height,cells,target_fill_percent,actual_fill_percent,item_size,storage,operation,iterations,median_ns,min_ns,max_ns,max_allocated_bytes,payload_bytes,construction_bytes,checksum,success_fraction");
            foreach (IGrouping<string, InventoryBenchmarkSample> group in samples.GroupBy(Prefix))
            {
                InventoryBenchmarkSample sample = group.First();
                double[] times = group.Select(row =>
                {
                    return row.NanosecondsPerOperation;
                }).OrderBy(value =>
                {
                    return value;
                }).ToArray();
                string success = sample.Operation == InventoryBenchmarkOperation.FindFirst
                    ? (sample.Checksum > 0 ? "1" : "0")
                    : Number(sample.Checksum / (double)sample.Iterations);
                csv.AppendLine(group.Key + "," + sample.Iterations + "," + Number(times[Rounds / 2]) + ","
                    + Number(times[0]) + "," + Number(times[Rounds - 1]) + ","
                    + OptionalNumber(group.Max(row =>
                    {
                        return row.AllocatedBytes;
                    })) + "," + sample.PayloadBytes + ","
                    + OptionalNumber(sample.ConstructionBytes) + "," + sample.Checksum + "," + success);
            }

            return csv.ToString();
        }

        private static string BuildReport(List<InventoryBenchmarkSample> samples, string environment, int assertions)
        {
            StringBuilder report = new StringBuilder();
            report.AppendLine("# 背包存储对比实验结果");
            report.AppendLine();
            report.AppendLine("运行时间（UTC）：" + DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture));
            report.AppendLine();
            report.AppendLine(environment);
            report.AppendLine();
            report.AppendLine("正确性检查通过：" + assertions + " 次断言；全部测量轮次的结果校验和一致。");
            report.AppendLine();
            report.AppendLine("固定种子 20261010；每组完整预热一次；测量 7 轮并轮换实现顺序。普通操作每轮 100000 次，空位搜索 2000 次。表格为 ns/操作的中位数，越小越快。");
            report.AppendLine();
            report.AppendLine("PlaceRemove 包含一次尝试放置，成功时立即移除刚放入的物品；失败时只有放置检查。FindFirst 从左上角逐格搜索相同尺寸的第一个空位。所有布局和查询在计时前生成，计时内无随机数、日志、文件写入或创建背包。");
            report.AppendLine();
            report.AppendLine("以下展示约 50% 占用、3×3 物品。其他尺寸和密度，以及每组最小值、最大值、成功率见 summary.csv；所有原始轮次见 samples.csv。");
            report.AppendLine();
            report.AppendLine("| 背包 | 实现 | 实际占用 | 放置检查 ns | 放置/移除 ns | 首空位搜索 ns | 格子占用查询 ns | 载荷 B | 构造分配 B |");
            report.AppendLine("|---|---|---:|---:|---:|---:|---:|---:|---:|");
            foreach (IGrouping<string, InventoryBenchmarkSample> group in samples
                .Where(sample =>
                {
                    return sample.Workload.TargetFill == 50 && sample.Workload.Size == 3;
                })
                .GroupBy(sample =>
                {
                    return sample.Workload.Width + "×" + sample.Workload.Height + "|" + sample.Storage;
                }))
            {
                InventoryBenchmarkSample first = group.First();
                InventoryBenchmarkWorkload workload = first.Workload;
                report.Append("| " + workload.Width + "×" + workload.Height + " (" + workload.Width * workload.Height + ") | "
                    + first.Storage + " | " + Number(workload.ActualFill) + "%");
                foreach (InventoryBenchmarkOperation operation in Enum.GetValues(typeof(InventoryBenchmarkOperation)))
                {
                    double[] values = group.Where(sample =>
                    {
                        return sample.Operation == operation;
                    }).Select(sample =>
                    {
                        return sample.NanosecondsPerOperation;
                    }).OrderBy(value =>
                    {
                        return value;
                    }).ToArray();
                    report.Append(" | " + Number(values[Rounds / 2]));
                }

                string construction = first.ConstructionBytes < 0 ? "不可用" : Number(first.ConstructionBytes);
                report.AppendLine(" | " + first.PayloadBytes + " | " + construction + " |");
            }

            report.AppendLine();
            if (allocationCounterAvailable)
            {
                report.AppendLine("计时区间最大托管分配：" + samples.Max(sample =>
                {
                    return sample.AllocatedBytes;
                }) + " B/轮。构造分配是 256 个实例平均的新分配字节数，包含对象/数组头和对齐，不含测试数据、物品清单、UI 或 GC 保留的堆空间。");
            }
            else
            {
                report.AppendLine("托管分配计数器不可用：创建 4096 B 数组的校准未得到有效增量，或 API 不受支持。构造分配与计时内分配列在 CSV 中留空，不能将其解释为零。载荷 B 是按字段/元素大小计算的确定值，不包括对象头、数组头、对齐和物品索引。BitsArray 实例仍保留四个未使用字段，额外 32 B 也不在数组载荷内。");
            }
            report.AppendLine();
            report.AppendLine("解读限制：本实验测的是当前 C# 实现，含统一 API/虚调用及边界验证。Bits256 是四个 ulong 字段，非 SIMD 256 位指令；BitsArray 是按 y*width+x 连续位寻址的 ulong[]，不会在 256 格后退化为逐格 bool。位图按行检查，二维数组按其连续维度检查；碰撞时的提前返回路径可能不同。FindFirst 对所有实现使用相同逐位置扫描算法，没有加入位扫描加速。");
            report.AppendLine();
            report.AppendLine("布局为打乱后放入的合法 2×2 方块（无重叠），查询尺寸为 2×2、3×3、4×4；约 90% 占用时较大方块往往完全放不进去。这个简化布局便于复现，真实拖拽产生的碎片布局和更大物品需要另测。空位搜索反复读取同一布局，属于缓存热态。CellOccupied 的坐标来自合法方块起点轨迹。");
            report.AppendLine();
            report.AppendLine("bool[,] 和位图仅保存占用，int[,] 额外保存物品 ID。若需要点击格子找到物品，位图必须加物品清单/索引；以上位图内存不包含该索引。三者都仍需物品记录保存 ID、坐标、尺寸及物品本体。API 的移除要求调用者传入已登记物品的准确范围。");
            report.AppendLine();
            report.AppendLine("这些数据来自表头标注的运行环境，不能直接代表 IL2CPP、Burst、发布版 Player 或其他设备。优先按真实高频操作、成功率与绝对耗时判断，再考虑内存，而不能仅凭位图更紧凑认定它更快。");
            return report.ToString();
        }

        private static string Prefix(InventoryBenchmarkSample sample)
        {
            InventoryBenchmarkWorkload workload = sample.Workload;
            return workload.Width + "," + workload.Height + "," + workload.Width * workload.Height + ","
                + workload.TargetFill + "," + Number(workload.ActualFill) + "," + workload.Size + ","
                + sample.Storage + "," + sample.Operation;
        }

        private static string Number(double value)
        {
            return value.ToString("0.###", CultureInfo.InvariantCulture);
        }

        private static string OptionalNumber(double value)
        {
            return value < 0 ? string.Empty : Number(value);
        }
    }
}

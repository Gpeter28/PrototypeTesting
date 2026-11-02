namespace Peter28.System.InventoryStorageSystem
{
    public sealed class InventoryBenchmarkSample
    {
        public InventoryBenchmarkWorkload Workload { get; set; }
        public string Storage { get; set; }
        public InventoryBenchmarkOperation Operation { get; set; }
        public int Round { get; set; }
        public int Iterations { get; set; }
        public long PayloadBytes { get; set; }
        public double ConstructionBytes { get; set; }
        public double NanosecondsPerOperation { get; set; }
        public long AllocatedBytes { get; set; }
        public long Checksum { get; set; }
    }
}

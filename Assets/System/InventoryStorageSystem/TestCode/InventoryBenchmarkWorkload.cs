using global::System;
using global::System.Collections.Generic;

namespace Peter28.System.InventoryStorageSystem
{
    public sealed class InventoryBenchmarkWorkload
    {
        private const int TraceLength = 4096;
        private readonly SquarePlacement[] queries;
        private readonly List<SquarePlacement> layout;

        public InventoryBenchmarkWorkload(int width, int height, int targetFill, int size)
        {
            Width = width;
            Height = height;
            TargetFill = targetFill;
            Size = size;
            Random random = new Random(20261010 + width * 101 + height * 17 + targetFill);
            layout = new List<SquarePlacement>();
            for (int y = 0; y + 2 <= height; y += 2)
            {
                for (int x = 0; x + 2 <= width; x += 2)
                {
                    layout.Add(new SquarePlacement(x, y, 2, layout.Count + 1));
                }
            }

            for (int index = layout.Count - 1; index > 0; index--)
            {
                int other = random.Next(index + 1);
                SquarePlacement temporary = layout[index];
                layout[index] = layout[other];
                layout[other] = temporary;
            }

            int count = Math.Min(layout.Count, (int)Math.Round(width * height * targetFill / 400.0));
            layout.RemoveRange(count, layout.Count - count);
            ActualFill = count * 400.0 / (width * height);
            queries = new SquarePlacement[TraceLength];
            // Keep query traces identical across density and storage implementations.
            random = new Random(20261010 + width * 101 + height * 17 + size);
            for (int index = 0; index < queries.Length; index++)
            {
                queries[index] = new SquarePlacement(random.Next(width - size + 1), random.Next(height - size + 1), size, 1000000);
            }
        }

        public int Width { get; }
        public int Height { get; }
        public int TargetFill { get; }
        public int Size { get; }
        public double ActualFill { get; }

        public void Seed(SquareInventoryGrid grid)
        {
            foreach (SquarePlacement item in layout)
            {
                if (!grid.TryPlace(item.X, item.Y, item.Size, item.ItemId))
                {
                    throw new InvalidOperationException("Fixture layout overlaps.");
                }
            }
        }

        public long Run(SquareInventoryGrid grid, InventoryBenchmarkOperation operation, int iterations)
        {
            long checksum = 0;
            switch (operation)
            {
                case InventoryBenchmarkOperation.CanPlace:
                    for (int index = 0; index < iterations; index++)
                    {
                        SquarePlacement query = queries[index & (TraceLength - 1)];
                        if (grid.CanPlace(query.X, query.Y, query.Size))
                        {
                            checksum++;
                        }
                    }

                    break;
                case InventoryBenchmarkOperation.PlaceRemove:
                    for (int index = 0; index < iterations; index++)
                    {
                        SquarePlacement query = queries[index & (TraceLength - 1)];
                        if (grid.TryPlace(query.X, query.Y, query.Size, query.ItemId))
                        {
                            grid.RemovePlacedSquare(query.X, query.Y, query.Size);
                            checksum++;
                        }
                    }

                    break;
                case InventoryBenchmarkOperation.FindFirst:
                    for (int index = 0; index < iterations; index++)
                    {
                        if (grid.TryFindFirst(Size, out int x, out int y))
                        {
                            checksum += 1 + x + y * Width;
                        }
                    }

                    break;
                case InventoryBenchmarkOperation.CellOccupied:
                    for (int index = 0; index < iterations; index++)
                    {
                        SquarePlacement query = queries[index & (TraceLength - 1)];
                        if (grid.IsOccupied(query.X, query.Y))
                        {
                            checksum++;
                        }
                    }

                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(operation));
            }

            return checksum;
        }
    }
}

using global::System;
using global::System.Collections.Generic;

namespace Peter28.System.InventoryStorageSystem
{
    public static class InventoryStorageVerification
    {
        private static int assertions;

        public static int Run()
        {
            assertions = 0;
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
                },
                {
                    64, 64
                },
                {
                    67, 67
                },
                {
                    1, 255
                },
                {
                    1, 256
                },
                {
                    1, 257
                }
            };
            for (int dimension = 0; dimension < dimensions.GetLength(0); dimension++)
            {
                VerifyRandom(dimensions[dimension, 0], dimensions[dimension, 1]);
            }

            VerifyWordBoundaries();
            return assertions;
        }

        public static SquareInventoryGrid[] CreateGrids(int width, int height)
        {
            return new SquareInventoryGrid[]
            {
                new BitInventoryGrid(width, height),
                new BoolInventoryGrid(width, height),
                new ItemIdInventoryGrid(width, height)
            };
        }

        private static void VerifyRandom(int width, int height)
        {
            SquareInventoryGrid[] grids = CreateGrids(width, height);
            int[,] oracle = new int[width, height];
            List<SquarePlacement> items = new List<SquarePlacement>();
            Random random = new Random(20261010 + width * 101 + height);
            for (int step = 0; step < 3000; step++)
            {
                if (items.Count > 0 && random.Next(3) == 0)
                {
                    int index = random.Next(items.Count);
                    SquarePlacement item = items[index];
                    foreach (SquareInventoryGrid grid in grids)
                    {
                        grid.RemovePlacedSquare(item.X, item.Y, item.Size);
                    }

                    WriteOracle(oracle, item, 0);
                    items.RemoveAt(index);
                }
                else
                {
                    int x = random.Next(-1, width + 1);
                    int y = random.Next(-1, height + 1);
                    int size = random.Next(0, Math.Min(8, Math.Max(width, height)) + 2);
                    bool expected = OracleCanPlace(oracle, x, y, size);
                    foreach (SquareInventoryGrid grid in grids)
                    {
                        Assert(grid.CanPlace(x, y, size) == expected, grid.StorageName + " CanPlace");
                        Assert(grid.TryPlace(x, y, size, step + 1) == expected, grid.StorageName + " TryPlace");
                    }

                    if (expected)
                    {
                        SquarePlacement item = new SquarePlacement(x, y, size, step + 1);
                        items.Add(item);
                        WriteOracle(oracle, item, item.ItemId);
                    }
                }

                if (step % 31 == 0)
                {
                    VerifyCells(grids, oracle);
                    for (int size = 0; size <= Math.Min(8, Math.Max(width, height)) + 1; size++)
                    {
                        OracleFind(oracle, size, out int expectedX, out int expectedY);
                        foreach (SquareInventoryGrid grid in grids)
                        {
                            bool found = grid.TryFindFirst(size, out int x, out int y);
                            Assert(found == (expectedX >= 0) && x == expectedX && y == expectedY,
                                grid.StorageName + " TryFindFirst");
                        }
                    }
                }
            }

            VerifyCells(grids, oracle);
            foreach (SquareInventoryGrid grid in grids)
            {
                Assert(!grid.CanPlace(int.MaxValue, 0, 2), "Coordinate overflow");
                Assert(!grid.CanPlace(0, 0, int.MaxValue), "Size overflow");
                ExpectArgumentException(delegate
                {
                    grid.TryPlace(0, 0, 1, 0);
                });
                ExpectArgumentException(delegate
                {
                    grid.IsOccupied(-1, 0);
                });
                ExpectArgumentException(delegate
                {
                    grid.RemovePlacedSquare(-1, 0, 1);
                });
            }

            ExpectArgumentException(delegate
            {
                new BitInventoryGrid(0, height);
            });
        }

        private static void VerifyWordBoundaries()
        {
            // Bit 63 -> 64, bit 255 -> 256, and exactly 64-bit masks.
            int[,] cases =
            {
                {
                    10, 10, 2, 6, 4
                },
                {
                    65, 8, 59, 3, 3
                },
                {
                    67, 67, 1, 1, 64
                },
                {
                    64, 64, 0, 0, 64
                }
            };
            for (int index = 0; index < cases.GetLength(0); index++)
            {
                int width = cases[index, 0];
                int height = cases[index, 1];
                SquarePlacement item = new SquarePlacement(cases[index, 2], cases[index, 3], cases[index, 4], 37);
                int[,] oracle = new int[width, height];
                SquareInventoryGrid[] grids = CreateGrids(width, height);
                foreach (SquareInventoryGrid grid in grids)
                {
                    Assert(grid.TryPlace(item.X, item.Y, item.Size, item.ItemId), "Boundary placement");
                    Assert(!grid.TryPlace(item.X, item.Y, item.Size, 38), "Overlap rejection");
                }

                WriteOracle(oracle, item, item.ItemId);
                VerifyCells(grids, oracle);
                foreach (SquareInventoryGrid grid in grids)
                {
                    grid.RemovePlacedSquare(item.X, item.Y, item.Size);
                }

                WriteOracle(oracle, item, 0);
                VerifyCells(grids, oracle);
            }
        }

        private static void VerifyCells(SquareInventoryGrid[] grids, int[,] oracle)
        {
            for (int x = 0; x < oracle.GetLength(0); x++)
            {
                for (int y = 0; y < oracle.GetLength(1); y++)
                {
                    foreach (SquareInventoryGrid grid in grids)
                    {
                        Assert(grid.IsOccupied(x, y) == (oracle[x, y] != 0), grid.StorageName + " occupancy");
                    }

                    Assert(((ItemIdInventoryGrid)grids[2]).GetItemId(x, y) == oracle[x, y], "Item ID");
                }
            }
        }

        private static bool OracleCanPlace(int[,] oracle, int x, int y, int size)
        {
            if (size <= 0 || x < 0 || y < 0 || (long)x + size > oracle.GetLength(0) || (long)y + size > oracle.GetLength(1))
            {
                return false;
            }

            for (int row = y; row < y + size; row++)
            {
                for (int column = x; column < x + size; column++)
                {
                    if (oracle[column, row] != 0)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private static void OracleFind(int[,] oracle, int size, out int x, out int y)
        {
            for (int row = 0; row < oracle.GetLength(1); row++)
            {
                for (int column = 0; column < oracle.GetLength(0); column++)
                {
                    if (OracleCanPlace(oracle, column, row, size))
                    {
                        x = column;
                        y = row;
                        return;
                    }
                }
            }

            x = -1;
            y = -1;
        }

        private static void WriteOracle(int[,] oracle, SquarePlacement item, int id)
        {
            for (int x = item.X; x < item.X + item.Size; x++)
            {
                for (int y = item.Y; y < item.Y + item.Size; y++)
                {
                    oracle[x, y] = id;
                }
            }
        }

        private static void ExpectArgumentException(Action action)
        {
            bool thrown = false;
            try
            {
                action();
            }
            catch (ArgumentOutOfRangeException)
            {
                thrown = true;
            }

            Assert(thrown, "Argument validation");
        }

        private static void Assert(bool condition, string message)
        {
            assertions++;
            if (!condition)
            {
                throw new InvalidOperationException("Inventory verification failed: " + message);
            }
        }
    }
}

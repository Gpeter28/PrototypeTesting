using global::System;

namespace Peter28.System.InventoryStorageSystem
{
    // Occupancy is an index; item records (ID, x, y, size) remain the source of truth.
    public abstract class SquareInventoryGrid
    {
        protected SquareInventoryGrid(int width, int height)
        {
            if (width <= 0 || height <= 0 || (long)width * height > int.MaxValue - 63)
            {
                throw new ArgumentOutOfRangeException(nameof(width));
            }

            Width = width;
            Height = height;
        }

        public int Width { get; }
        public int Height { get; }
        public abstract string StorageName { get; }
        public abstract long OccupancyPayloadBytes { get; }

        public bool IsInside(int x, int y, int size)
        {
            return size > 0 && x >= 0 && y >= 0 && size <= Width && size <= Height
                && x <= Width - size && y <= Height - size;
        }

        public abstract bool CanPlace(int x, int y, int size);
        public abstract bool IsOccupied(int x, int y);
        protected abstract void WriteSquare(int x, int y, int size, int itemId);

        public bool TryPlace(int x, int y, int size, int itemId)
        {
            if (itemId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(itemId));
            }

            if (!CanPlace(x, y, size))
            {
                return false;
            }

            WriteSquare(x, y, size, itemId);
            return true;
        }

        // Only call with the exact rectangle of an item already owned by this grid.
        // A bit mask cannot validate item identity; this is intentionally not arbitrary erase.
        public void RemovePlacedSquare(int x, int y, int size)
        {
            if (!IsInside(x, y, size))
            {
                throw new ArgumentOutOfRangeException(nameof(x));
            }

            WriteSquare(x, y, size, 0);
        }

        public bool TryFindFirst(int size, out int x, out int y)
        {
            if (size > 0 && size <= Width && size <= Height)
            {
                for (int row = 0; row <= Height - size; row++)
                {
                    for (int column = 0; column <= Width - size; column++)
                    {
                        if (CanPlace(column, row, size))
                        {
                            x = column;
                            y = row;
                            return true;
                        }
                    }
                }
            }

            x = -1;
            y = -1;
            return false;
        }

        protected void ValidateCell(int x, int y)
        {
            if (!IsInside(x, y, 1))
            {
                throw new ArgumentOutOfRangeException(nameof(x));
            }
        }
    }
}

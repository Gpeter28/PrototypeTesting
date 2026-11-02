namespace Peter28.System.InventoryStorageSystem
{
    public sealed class ItemIdInventoryGrid : SquareInventoryGrid
    {
        private readonly int[,] cells;

        public ItemIdInventoryGrid(int width, int height) : base(width, height)
        {
            cells = new int[width, height];
        }

        public override string StorageName
        {
            get
            {
                return "ItemId2D";
            }
        }

        public override long OccupancyPayloadBytes
        {
            get
            {
                return (long)Width * Height * sizeof(int);
            }
        }

        public int GetItemId(int x, int y)
        {
            ValidateCell(x, y);
            return cells[x, y];
        }

        public override bool IsOccupied(int x, int y)
        {
            return GetItemId(x, y) != 0;
        }

        public override bool CanPlace(int x, int y, int size)
        {
            if (!IsInside(x, y, size))
            {
                return false;
            }

            for (int column = x; column < x + size; column++)
            {
                for (int row = y; row < y + size; row++)
                {
                    if (cells[column, row] != 0)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        protected override void WriteSquare(int x, int y, int size, int itemId)
        {
            for (int column = x; column < x + size; column++)
            {
                for (int row = y; row < y + size; row++)
                {
                    cells[column, row] = itemId;
                }
            }
        }
    }
}

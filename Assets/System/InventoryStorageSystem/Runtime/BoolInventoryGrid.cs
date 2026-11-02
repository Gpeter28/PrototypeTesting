namespace Peter28.System.InventoryStorageSystem
{
    public sealed class BoolInventoryGrid : SquareInventoryGrid
    {
        private readonly bool[,] cells;

        public BoolInventoryGrid(int width, int height) : base(width, height)
        {
            cells = new bool[width, height];
        }

        public override string StorageName
        {
            get
            {
                return "Bool2D";
            }
        }

        public override long OccupancyPayloadBytes
        {
            get
            {
                return (long)Width * Height;
            }
        }

        public override bool CanPlace(int x, int y, int size)
        {
            if (!IsInside(x, y, size))
            {
                return false;
            }

            // [x, y]: the rightmost dimension is contiguous in a CLR rectangular array.
            for (int column = x; column < x + size; column++)
            {
                for (int row = y; row < y + size; row++)
                {
                    if (cells[column, row])
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        public override bool IsOccupied(int x, int y)
        {
            ValidateCell(x, y);
            return cells[x, y];
        }

        protected override void WriteSquare(int x, int y, int size, int itemId)
        {
            for (int column = x; column < x + size; column++)
            {
                for (int row = y; row < y + size; row++)
                {
                    cells[column, row] = itemId != 0;
                }
            }
        }
    }
}

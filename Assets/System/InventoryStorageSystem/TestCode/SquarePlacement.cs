namespace Peter28.System.InventoryStorageSystem
{
    public readonly struct SquarePlacement
    {
        public SquarePlacement(int x, int y, int size, int itemId)
        {
            X = x;
            Y = y;
            Size = size;
            ItemId = itemId;
        }

        public int X { get; }
        public int Y { get; }
        public int Size { get; }
        public int ItemId { get; }
    }
}

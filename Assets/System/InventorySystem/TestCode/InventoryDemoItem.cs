namespace Peter28.System.InventorySystem
{
    public sealed class InventoryDemoItem
    {
        public int Id { get; }
        public string Name { get; }
        public int Quantity { get; }

        public InventoryDemoItem(int id)
        {
            Id = id;
            Name = "Item " + id.ToString("D4");
            Quantity = 1 + id % 99;
        }
    }
}

namespace ShopSystemWeb
{
    // Сущность "Поставка" — документ прихода товара от производителя
    public class Supply
    {
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public int ManufacturerId { get; set; }
        public string ManufacturerName { get; set; }
        public decimal TotalAmount { get; set; }
        public List<SupplyItem> Items { get; set; } = new List<SupplyItem>();

        public Supply() { }

        public Supply(int manufacturerId, string manufacturerName)
        {
            Date = DateTime.Now;
            ManufacturerId = manufacturerId;
            ManufacturerName = manufacturerName;
            Items = new List<SupplyItem>();
        }

        public void AddItem(SupplyItem item)
        {
            Items.Add(item);
        }

        // Принять поставку: увеличить остатки товаров на складе
        public void AcceptSupply(List<Product> products)
        {
            foreach (var item in Items)
            {
                var product = products.FirstOrDefault(p => p.Id == item.ProductId);
                if (product == null)
                    throw new InvalidOperationException($"Товар с ID {item.ProductId} не найден");
                product.StockQuantity += item.Quantity;
            }
            TotalAmount = Items.Sum(i => i.CalculateCost());
        }
    }
}
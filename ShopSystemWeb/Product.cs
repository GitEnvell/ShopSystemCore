namespace ShopSystemWeb
{
    // Сущность "Товар" — карточка товара в справочнике магазина
    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public decimal Price { get; set; }
        public int StockQuantity { get; set; }
        public int ManufacturerId { get; set; }  // ← НОВОЕ ПОЛЕ

        // Связь с производителем (для EF Core)
        public Manufacturer? Manufacturer { get; set; }

        public decimal TotalAmount => StockQuantity * Price;

        public Product(string name, decimal price, int stockQuantity, int manufacturerId)
        {
            if (string.IsNullOrWhiteSpace(name))
                throw new ArgumentException("Название не может быть пустым");
            if (price <= 0)
                throw new ArgumentException("Цена должна быть положительной");
            if (stockQuantity <= 0)
                throw new ArgumentException("Остаток должен быть положительным");
            if (manufacturerId <= 0)
                throw new ArgumentException("Производитель должен быть указан");

            Name = name;
            Price = price;
            StockQuantity = stockQuantity;
            ManufacturerId = manufacturerId;
        }
    }
}
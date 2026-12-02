namespace ShopSystemWeb
{
    // Позиция чека — одна строка в продаже
    public class SaleItem
    {
        public int Id { get; set; }
        public int ProductId { get; set; }  // ID товара (внешний ключ)
        public int Quantity { get; set; }
        public decimal Price { get; set; }
        public decimal TotalCost { get; set; } // Price * Quantity

        public SaleItem() { }

        // Конструктор с 3 аргументами (используется в контроллере и тестах)
        public SaleItem(int productId, int quantity, decimal price)
        {
            ProductId = productId;
            Quantity = quantity;
            Price = price;
            TotalCost = price * quantity;
        }

        public decimal CalculateCost()
        {
            return Price * Quantity;
        }
    }
}
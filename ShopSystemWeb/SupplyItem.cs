namespace ShopSystemWeb
{
    // Позиция поставки — одна строка в документе прихода
    public class SupplyItem
    {
        public int Id { get; set; }
        public int ProductId { get; set; }  // ID товара (внешний ключ)
        public int Quantity { get; set; }
        public decimal UnitPrice { get; set; } // Закупочная цена
        public decimal TotalCost { get; set; } // UnitPrice * Quantity

        public SupplyItem() { }

        // Конструктор с 3 аргументами
        public SupplyItem(int productId, int quantity, decimal unitPrice)
        {
            if (quantity <= 0)
                throw new ArgumentException("Количество должно быть положительным");
            if (unitPrice <= 0)
                throw new ArgumentException("Цена должна быть положительной");

            ProductId = productId;
            Quantity = quantity;
            UnitPrice = unitPrice;
            TotalCost = unitPrice * quantity;
        }

        // Рассчитать стоимость позиции
        public decimal CalculateCost()
        {
            return UnitPrice * Quantity;
        }
    }
}
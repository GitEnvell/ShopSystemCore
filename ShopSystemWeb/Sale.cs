namespace ShopSystemWeb
{
    // Сущность "Продажа" — чек, содержащий список позиций
    public class Sale
    {
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public string SellerName { get; set; }
        public decimal TotalAmount { get; set; }
        public List<SaleItem> Items { get; set; } = new List<SaleItem>();

        public Sale() { }

        public Sale(string sellerName)
        {
            Date = DateTime.Now;
            SellerName = sellerName;
            Items = new List<SaleItem>();
        }

        public void AddItem(SaleItem item)
        {
            Items.Add(item);
        }

        // Посчитать общую сумму чека
        public decimal GetTotalAmount()
        {
            return Items.Sum(i => i.TotalCost);
        }

        // Завершить продажу: проверить остатки и списать товар
        public void CompleteSale(List<Product> products)
        {
            foreach (var item in Items)
            {
                var product = products.FirstOrDefault(p => p.Id == item.ProductId);
                if (product == null)
                    throw new InvalidOperationException($"Товар с ID {item.ProductId} не найден");

                if (product.StockQuantity < item.Quantity)
                    throw new InvalidOperationException($"Недостаточно товара на складе. Доступно: {product.StockQuantity} шт.");

                product.StockQuantity -= item.Quantity;
            }
            TotalAmount = GetTotalAmount();
        }
    }
}
using Xunit;
using ShopSystemWeb;

namespace ShopSystemWeb.Tests
{
    public class ProductTests
    {
        [Fact]
        public void CreateProduct_ValidData_Success()
        {
            var product = new Product("Молоко", 80m, 50);
            Assert.Equal("Молоко", product.Name);
            Assert.Equal(80m, product.Price);
            Assert.Equal(50, product.StockQuantity);
        }

        [Fact]
        public void CreateProduct_NegativePrice_ThrowsException()
        {
            Assert.Throws<ArgumentException>(() => new Product("Хлеб", -10m, 30));
        }

        [Fact]
        public void CreateProduct_ZeroStock_ThrowsException()
        {
            Assert.Throws<ArgumentException>(() => new Product("Сыр", 150m, 0));
        }
    }

    public class SaleTests
    {
        [Fact]
        public void CompleteSale_ValidSale_StockDecreases()
        {
            var product = new Product("Молоко", 80m, 50);
            var sale = new Sale("Петров П.П.");
            sale.AddItem(new SaleItem(product.Id, 5, product.Price));

            var products = new List<Product> { product };
            sale.CompleteSale(products);

            Assert.Equal(45, product.StockQuantity);
        }

        [Fact]
        public void CompleteSale_InsufficientStock_ThrowsException()
        {
            var product = new Product("Хлеб", 40m, 2);
            var sale = new Sale("Петров П.П.");
            sale.AddItem(new SaleItem(product.Id, 10, product.Price));

            var products = new List<Product> { product };
            Assert.Throws<InvalidOperationException>(() => sale.CompleteSale(products));
        }
    }

    public class ReportTests
    {
        [Fact]
        public void Generate_EmptySalesList_ZeroRevenue()
        {
            var report = new Report(DateTime.Now.AddDays(-1), DateTime.Now.AddDays(1));
            var sales = new List<Sale>();
            report.Generate(sales);
            Assert.Equal(0m, report.TotalRevenue);
        }

        [Fact]
        public void Generate_WithSales_CorrectRevenue()
        {
            var product = new Product("Молоко", 80m, 100);
            var sale = new Sale("Петров П.П.");
            sale.AddItem(new SaleItem(product.Id, 2, product.Price));

            var products = new List<Product> { product };
            sale.CompleteSale(products);

            var sales = new List<Sale> { sale };
            var report = new Report(DateTime.Now.AddDays(-1), DateTime.Now.AddDays(1));
            report.Generate(sales);

            Assert.Equal(160m, report.TotalRevenue);
        }
    }
}
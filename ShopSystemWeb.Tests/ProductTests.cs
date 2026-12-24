using Xunit;
using ShopSystemWeb;

namespace ShopSystemWeb.Tests
{
    // Тесты валидации модели Product
    public class ProductTests
    {
        // Проверка: корректные данные создают объект без ошибок
        [Fact]
        public void CreateProduct_ValidData_Success()
        {
            var product = new Product("Молоко", 80m, 50, 1);
            Assert.Equal("Молоко", product.Name);
            Assert.Equal(80m, product.Price);
            Assert.Equal(50, product.StockQuantity);
            Assert.Equal(1, product.ManufacturerId);
        }

        // Проверка: отрицательная цена вызывает исключение
        [Fact]
        public void CreateProduct_NegativePrice_ThrowsException()
        {
            Assert.Throws<ArgumentException>(() => new Product("Хлеб", -10m, 30, 1));
        }

        // Проверка: нулевой остаток вызывает исключение
        [Fact]
        public void CreateProduct_ZeroStock_ThrowsException()
        {
            Assert.Throws<ArgumentException>(() => new Product("Сыр", 150m, 0, 1));
        }

        // Проверка: невалидный ID производителя вызывает исключение
        [Fact]
        public void CreateProduct_InvalidManufacturer_ThrowsException()
        {
            Assert.Throws<ArgumentException>(() => new Product("Масло", 200m, 10, 0));
        }
    }

    // Тесты бизнес-логики оформления продажи
    public class SaleTests
    {
        // Проверка: после продажи остаток товара уменьшается
        [Fact]
        public void CompleteSale_ValidSale_StockDecreases()
        {
            var product = new Product("Молоко", 80m, 50, 1);
            var sale = new Sale("Петров П.П.");
            sale.AddItem(new SaleItem(product.Id, 5, product.Price));

            var products = new List<Product> { product };
            sale.CompleteSale(products);

            // Было 50, продали 5 → осталось 45
            Assert.Equal(45, product.StockQuantity);
        }

        // Проверка: продажа большего количества, чем есть на складе, блокируется
        [Fact]
        public void CompleteSale_InsufficientStock_ThrowsException()
        {
            var product = new Product("Хлеб", 40m, 2, 1); // на складе только 2 шт.
            var sale = new Sale("Петров П.П.");
            sale.AddItem(new SaleItem(product.Id, 10, product.Price)); // пытаемся продать 10

            var products = new List<Product> { product };
            Assert.Throws<InvalidOperationException>(() => sale.CompleteSale(products));
        }
    }

    // Тесты формирования отчёта о выручке
    public class ReportTests
    {
        // Проверка: при отсутствии продаж выручка равна нулю
        [Fact]
        public void Generate_EmptySalesList_ZeroRevenue()
        {
            var report = new Report(DateTime.Now.AddDays(-1), DateTime.Now.AddDays(1));
            var sales = new List<Sale>();
            report.Generate(sales);
            Assert.Equal(0m, report.TotalRevenue);
        }

        // Проверка: выручка считается корректно (2 × 80 = 160 руб.)
        [Fact]
        public void Generate_WithSales_CorrectRevenue()
        {
            var product = new Product("Молоко", 80m, 100, 1);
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
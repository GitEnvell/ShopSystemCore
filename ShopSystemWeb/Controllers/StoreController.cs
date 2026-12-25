using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ShopSystemWeb.Controllers
{
    // Основной API-контроллер: принимает HTTP-запросы от клиента
    // [Route("api/[controller]")] — все методы доступны по префиксу /api/Store
    // [ApiController] — автоматическая валидация моделей и обработка ошибок
    [Route("api/[controller]")]
    [ApiController]
    public class StoreController : ControllerBase
    {
        private readonly AppDbContext _context; // Контекст БД (внедряется через DI)

        // Конструктор: EF Core сам передаст сюда экземпляр AppDbContext через Dependency Injection
        // DI настраивается в Program.cs: builder.Services.AddDbContext<AppDbContext>();
        public StoreController(AppDbContext context)
        {
            _context = context;
        }

        // 1. Получить все товары со склада (с серверной пагинацией и именем производителя)
        // Параметры page и pageSize передаются через query-строку: ?page=2&pageSize=20
        [HttpGet("stock")]
        public IActionResult GetStock([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            // Валидация параметров: защита от некорректных значений
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            // Базовый запрос ко всем товарам (ещё не выполнен в БД — это IQueryable)
            var query = _context.Products.AsQueryable();

            // Считаем общее количество товаров — нужно для расчёта числа страниц
            var totalCount = query.Count();

            // Вычисляем количество страниц: округление вверх (Math.Ceiling)
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            // Пагинация + проекция с именем производителя
            // OrderBy обязателен перед Skip/Take — иначе SQL не гарантирует порядок
            // Skip пропускает (page-1)*pageSize записей, Take берёт следующие pageSize
            var products = query
                .OrderBy(p => p.Id)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.Price,
                    p.StockQuantity,
                    p.ManufacturerId,
                    // Подзапрос: получаем имя производителя по внешнему ключу ManufacturerId
                    // FirstOrDefault() вернёт null если производитель не найден → на фронте покажется "—"
                    manufacturerName = _context.Manufacturers
                        .Where(m => m.Id == p.ManufacturerId)
                        .Select(m => m.Name)
                        .FirstOrDefault()
                })
                .ToList();  // ← здесь выполняется SQL-запрос в БД

            // Возвращаем объект с пагинацией: массив товаров + метаданные для кнопок на фронте
            return Ok(new
            {
                products,
                totalCount,
                totalPages,
                currentPage = page,
                pageSize
            });
        }

        // 2. Добавить новый товар в справочник
        // Все параметры передаются через query-строку (как требует фронт)
        [HttpPost("add-product")]
        public IActionResult AddProduct(
            [FromQuery] string name,
            [FromQuery] decimal price,
            [FromQuery] int stock,
            [FromQuery] int manufacturerId)
        {
            try
            {
                // Проверяем, что производитель существует в справочнике
                var manufacturer = _context.Manufacturers.Find(manufacturerId);
                if (manufacturer == null)
                    return BadRequest($"Производитель с ID {manufacturerId} не найден");

                // Конструктор Product сам валидирует данные (выбросит ArgumentException при некорректных значениях)
                var product = new Product(name, price, stock, manufacturerId);
                _context.Products.Add(product);
                _context.SaveChanges();  // фиксируем изменения в БД

                return Ok($"Товар '{name}' добавлен (производитель: {manufacturer.Name})");
            }
            catch (ArgumentException ex)
            {
                // Ошибка валидации из конструктора Product (отрицательная цена, пустое имя и т.д.)
                return BadRequest(ex.Message);
            }
        }

        // 3. Получить список всех производителей (для таблицы справочника и выпадающего списка)
        [HttpGet("manufacturers")]
        public IActionResult GetManufacturers()
        {
            return Ok(_context.Manufacturers.ToList());
        }

        // 4. Оформить продажу (списывает товар со склада и сохраняет в БД)
        [HttpPost("make-sale")]
        public IActionResult MakeSale([FromQuery] int productId, [FromQuery] int quantity)
        {
            // Ищем товар по ID
            var product = _context.Products.Find(productId);
            if (product == null)
                return NotFound("Товар не найден");

            try
            {
                // Находим любого продавца для записи в историю продажи
                // В реальном проекте это бралось бы из сессии/токена авторизованного пользователя
                var sellerUser = _context.Users.FirstOrDefault(u => u.Role == "Seller");
                if (sellerUser == null)
                    return BadRequest("Продавец не найден");

                // Создаём продажу и позицию продажи
                var sale = new Sale(sellerUser.FullName);
                var saleItem = new SaleItem(productId, quantity, product.Price);
                sale.AddItem(saleItem);

                // Вызываем CompleteSale — он проверяет остаток и уменьшает StockQuantity
                // Передаём все товары, чтобы метод мог найти нужный по ID
                var allProducts = _context.Products.ToList();
                sale.CompleteSale(allProducts);

                // Сохраняем продажу в БД (товар уже обновлён внутри CompleteSale)
                _context.Sales.Add(sale);
                _context.SaveChanges();

                return Ok($"Продажа оформлена! Сумма: {sale.TotalAmount} руб. Остаток: {product.StockQuantity} шт.");
            }
            catch (Exception ex)
            {
                // Здесь ловится InvalidOperationException — недостаточно товара на складе
                return BadRequest($"Ошибка: {ex.Message}");
            }
        }

        // 5. Отчёт о выручке за текущие сутки
        // Берёт все продажи и считает сумму через класс Report
        [HttpGet("report")]
        public IActionResult GetReport()
        {
            var sales = _context.Sales.ToList();
            // Период: от вчерашнего дня до завтрашнего — захватывает весь сегодняшний день
            var report = new Report(DateTime.Now.AddDays(-1), DateTime.Now.AddDays(1));
            report.Generate(sales);
            return Ok($"Выручка за сегодня: {report.TotalRevenue} руб.");
        }

        // 6. Удалить товар из справочника
        [HttpDelete("delete-product")]
        public IActionResult DeleteProduct([FromQuery] int productId)
        {
            var product = _context.Products.Find(productId);
            if (product == null)
                return NotFound("Товар не найден");

            _context.Products.Remove(product);
            _context.SaveChanges();
            return Ok($"Товар '{product.Name}' удалён.");
        }

        // 7. Поиск товара по названию (без учёта регистра)
        [HttpGet("find-product")]
        public IActionResult FindProduct([FromQuery] string name)
        {
            if (string.IsNullOrWhiteSpace(name))
                return Ok(new List<object>());

            // SQLite LOWER() не работает с кириллицей на уровне SQL,
            // поэтому фильтруем в памяти — там ToLower() корректен для русского
            var search = name.ToLower();
            var manufacturers = _context.Manufacturers.ToDictionary(m => m.Id, m => m.Name);

            var found = _context.Products
                .ToList()  // ← загружаем в память, дальше ToLower() идёт в C#
                .Where(p => p.Name.ToLower().Contains(search))
                .Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.Price,
                    p.StockQuantity,
                    p.ManufacturerId,
                    // Имя производителя берём из словаря — без N+1 запросов
                    manufacturerName = manufacturers.TryGetValue(p.ManufacturerId, out var mName) ? mName : null
                })
                .ToList();

            return Ok(found);
        }

        // 8. Оформить приход товара (поставку)
        // Закупочная цена вводится пользователем по накладной, а не вычисляется из розничной
        // Производитель выбирается кладовщиком из справочника — один товар может поставляться разными заводами
        [HttpPost("add-supply")]
        public IActionResult AddSupply(
            [FromQuery] int productId,
            [FromQuery] int quantity,
            [FromQuery] decimal purchasePrice,
            [FromQuery] int manufacturerId)   
        {
            var product = _context.Products.Find(productId);
            if (product == null)
                return NotFound("Товар не найден");

            // Используем выбранного кладовщиком производителя, а не product.ManufacturerId
            // Раньше производитель брался из товара — это было ошибкой предметной области,
            // потому что один и тот же товар может поставляться разными заводами
            var manufacturer = _context.Manufacturers.Find(manufacturerId);
            if (manufacturer == null)
                return BadRequest("Производитель не найден");

            // Валидация: закупочная цена должна быть положительной
            if (purchasePrice <= 0)
                return BadRequest("Закупочная цена должна быть больше нуля");

            try
            {
                // Создаём поставку и позицию поставки с РЕАЛЬНОЙ закупочной ценой
                // Поставка фиксирует конкретного производителя — это важно для актов расхождений
                var supply = new Supply(manufacturer.Id, manufacturer.Name);
                var supplyItem = new SupplyItem(productId, quantity, purchasePrice);
                supply.AddItem(supplyItem);

                // AcceptSupply увеличивает StockQuantity товара на величину поставки
                var allProducts = _context.Products.ToList();
                supply.AcceptSupply(allProducts);

                _context.Supplies.Add(supply);
                _context.SaveChanges();

                return Ok($"Поставка принята! Поставщик: {manufacturer.Name}. '{product.Name}' +{quantity} шт. по {purchasePrice} ₽. Новый остаток: {product.StockQuantity} шт.");
            }
            catch (Exception ex)
            {
                return BadRequest($"Ошибка: {ex.Message}");
            }
        }

        // 9. Создать акт расхождения (привязан к конкретной поставке и товару)
        // Акт нельзя создать при нулевом расхождении — проверка на фронте и в конструкторе модели
        [HttpPost("create-discrepancy-act")]
        public IActionResult CreateDiscrepancyAct(
            [FromQuery] string actNumber,
            [FromQuery] string reason,
            [FromQuery] int supplyId,
            [FromQuery] int productId,
            [FromQuery] int expectedQuantity,
            [FromQuery] int actualQuantity)
        {
            try
            {
                // Проверяем, что поставка существует (Include нужен, если дальше будем читать Items)
                var supply = _context.Supplies.Include(s => s.Items).FirstOrDefault(s => s.Id == supplyId);
                if (supply == null)
                    return BadRequest($"Поставка с ID {supplyId} не найдена");

                // Конструктор DiscrepancyAct валидирует все поля и устанавливает CreationDate = DateTime.Now
                var act = new DiscrepancyAct(actNumber, reason, supplyId, productId, expectedQuantity, actualQuantity);
                _context.Acts.Add(act);
                _context.SaveChanges();

                return Ok($"Акт №{act.ActNumber} создан по поставке #{supplyId} (товар ID {productId}: ожидалось {expectedQuantity}, по факту {actualQuantity})");
            }
            catch (ArgumentException ex)
            {
                return BadRequest(ex.Message);
            }
        }

        // 10. Экспорт отчёта (текстовое представление для печати/копирования)
        [HttpGet("export-report")]
        public IActionResult ExportReport()
        {
            var sales = _context.Sales.ToList();
            var report = new Report(DateTime.Now.AddDays(-1), DateTime.Now.AddDays(1));
            report.Generate(sales);
            // \n — перенос строки, на фронте отображается в <pre>-блоке
            return Ok($"ЭКСПОРТ:\nВыручка: {report.TotalRevenue} руб.\nПродаж: {sales.Count}");
        }

        // 11. Обновить данные товара (цену и/или остаток)
        // Параметры newPrice и newStock опциональны — можно обновить только одно из двух
        [HttpPut("update-product")]
        public IActionResult UpdateProduct(
            [FromQuery] int productId,
            [FromQuery] decimal? newPrice,   // ← nullable: можно не передавать
            [FromQuery] int? newStock)       // ← nullable: можно не передавать
        {
            var product = _context.Products.Find(productId);
            if (product == null)
                return NotFound("Товар не найден");

            try
            {
                // Обновляем только те поля, которые переданы
                if (newPrice.HasValue)
                    product.Price = newPrice.Value;
                if (newStock.HasValue)
                    product.StockQuantity = newStock.Value;

                _context.SaveChanges();
                return Ok($"Товар обновлён: {product.Name}, цена: {product.Price}, остаток: {product.StockQuantity}");
            }
            catch (Exception ex)
            {
                return BadRequest($"Ошибка: {ex.Message}");
            }
        }

        // 12. Добавить производителя в справочник
        [HttpPost("add-manufacturer")]
        public IActionResult AddManufacturer([FromQuery] string name, [FromQuery] string inn)
        {
            try
            {
                var manufacturer = new Manufacturer(name, inn);
                _context.Manufacturers.Add(manufacturer);
                _context.SaveChanges();
                return Ok($"Производитель '{name}' добавлен!");
            }
            catch (Exception ex)
            {
                return BadRequest($"Ошибка: {ex.Message}");
            }
        }

        // 13. Получить акты расхождения (с серверной пагинацией)
        // Возвращает объект { items, totalCount, totalPages, currentPage, pageSize } — единый формат со всеми таблицами
        [HttpGet("get-acts")]
        public IActionResult GetActs([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var query = _context.Acts.AsQueryable();
            var totalCount = query.Count();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            // Сортировка по дате создания — новые акты сверху
            var acts = query
                .OrderByDescending(a => a.CreationDate)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            // Проекция: добавляем вычисляемое поле discrepancy и резолвим имена товара/поставки
            var result = acts.Select(a => new
            {
                id = a.Id,
                actNumber = a.ActNumber,
                reason = a.Reason,
                creationDate = a.CreationDate,
                isConfirmed = a.IsConfirmed,  // null = ожидает, true = подтверждён, false = отклонён
                supplyId = a.SupplyId,
                productId = a.ProductId,
                expectedQuantity = a.ExpectedQuantity,
                actualQuantity = a.ActualQuantity,
                discrepancy = a.ExpectedQuantity - a.ActualQuantity,  // расхождение считается на сервере
                // Find в проекции — не идеально для производительности, но для курсовика допустимо
                productName = _context.Products.Find(a.ProductId)?.Name ?? "—",
                supplyDate = _context.Supplies.Find(a.SupplyId)?.Date ?? DateTime.MinValue
            }).ToList();

            return Ok(new { items = result, totalCount, totalPages, currentPage = page, pageSize });
        }

        // 14. Изменить статус акта (подтвердить/отклонить менеджером)
        [HttpPut("change-act-status")]
        public IActionResult ChangeActStatus([FromQuery] string actNumber, [FromQuery] bool confirm)
        {
            var act = _context.Acts.FirstOrDefault(a => a.ActNumber == actNumber);
            if (act == null)
                return NotFound("Акт не найден");

            // Вызываем методы модели — они меняют поле IsConfirmed
            if (confirm)
                act.Confirm();  // IsConfirmed = true
            else
                act.Reject();   // IsConfirmed = false

            _context.SaveChanges();
            return Ok($"Статус акта №{actNumber}: {(confirm ? "Подтверждён" : "Отклонён")}");
        }

        // 15. Авторизация пользователя
        [HttpPost("login")]
        public IActionResult Login([FromQuery] string login, [FromQuery] string password)
        {
            var user = _context.Users.FirstOrDefault(u => u.Login == login);
            if (user == null)
                return NotFound("Пользователь не найден");

            // В учебном проекте пароль = логин (упрощение)
            if (user.Login != password)
                return BadRequest("Неверный пароль");

            // Определяем роль по РЕАЛЬНОМУ типу объекта через pattern matching, а не по строковому полю Role
            // Это важно: TPH-наследование хранит всех пользователей в одной таблице Users,
            // но реальный тип (Manager/WarehouseKeeper/Seller) определяется CLR-типом объекта
            string role = user switch
            {
                Manager => "Manager",
                WarehouseKeeper => "WarehouseKeeper",
                Seller => "Seller",
                _ => user.Role  // fallback на случай, если тип не совпал
            };

            // Возвращаем данные для сохранения в localStorage на фронте
            return Ok(new { login = user.Login, fullName = user.FullName, role });
        }

        // 16. Получить продажи (с серверной пагинацией)
        // Include(s => s.Items) обязателен — без него EF Core не подтянет позиции продажи
        [HttpGet("get-sales")]
        public IActionResult GetSales([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            // Include подтягивает связанные SaleItem через JOIN в SQL
            var query = _context.Sales.Include(s => s.Items);
            var totalCount = query.Count();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            var sales = query
                .OrderByDescending(s => s.Date)  // новые продажи сверху
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            // Проекция: берём первую позицию продажи для отображения товара и количества
            // ?. — null-conditional оператор, работает только после ToList() (в C#, не в SQL)
            var result = sales.Select(s => new
            {
                id = s.Id,
                date = s.Date,
                totalAmount = s.TotalAmount,
                sellerName = s.SellerName,
                productName = s.Items.FirstOrDefault()?.ProductId != null
                    ? _context.Products.Find(s.Items.FirstOrDefault().ProductId)?.Name ?? "—"
                    : "—",
                quantity = s.Items.FirstOrDefault()?.Quantity ?? 0
            }).ToList();

            return Ok(new { items = result, totalCount, totalPages, currentPage = page, pageSize });
        }

        // 17. Получить все товары для выпадающих списков (без пагинации)
        // Используется на страницах продаж и поставок — там нужен полный список, а не порция
        [HttpGet("all-products")]
        public IActionResult GetAllProducts()
        {
            var products = _context.Products
                .OrderBy(p => p.Name)  // сортировка по алфавиту — удобнее выбирать
                .Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.Price,
                    p.StockQuantity,
                    manufacturerName = _context.Manufacturers
                        .Where(m => m.Id == p.ManufacturerId)
                        .Select(m => m.Name)
                        .FirstOrDefault()
                })
                .ToList();

            // Возвращаем чистый массив — фронт ожидает именно массив, а не объект с пагинацией
            return Ok(products);
        }

        // 18. Получить поставки (с серверной пагинацией)
        // Аналогично GetSales — Include для подтягивания позиций поставки
        [HttpGet("get-supplies")]
        public IActionResult GetSupplies([FromQuery] int page = 1, [FromQuery] int pageSize = 20)
        {
            if (page < 1) page = 1;
            if (pageSize < 1 || pageSize > 100) pageSize = 20;

            var query = _context.Supplies.Include(s => s.Items);
            var totalCount = query.Count();
            var totalPages = (int)Math.Ceiling(totalCount / (double)pageSize);

            var supplies = query
                .OrderByDescending(s => s.Date)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            var result = supplies.Select(sp => new
            {
                id = sp.Id,
                date = sp.Date,
                totalAmount = sp.TotalAmount,
                manufacturerName = sp.ManufacturerName,
                productName = sp.Items.FirstOrDefault()?.ProductId != null
                    ? _context.Products.Find(sp.Items.FirstOrDefault().ProductId)?.Name ?? "—"
                    : "—",
                quantity = sp.Items.FirstOrDefault()?.Quantity ?? 0,
                purchasePrice = sp.Items.FirstOrDefault()?.UnitPrice ?? 0  // реальная закупочная цена
            }).ToList();

            return Ok(new { items = result, totalCount, totalPages, currentPage = page, pageSize });
        }

        // 19. Получить детали поставки (для формы создания акта)
        // Возвращает состав поставки: какие товары, в каком количестве, по какой цене
        [HttpGet("supply-details")]
        public IActionResult GetSupplyDetails([FromQuery] int supplyId)
        {
            // Include обязателен — без него Items будет пустым
            var supply = _context.Supplies
                .Include(s => s.Items)
                .FirstOrDefault(s => s.Id == supplyId);

            if (supply == null)
                return NotFound("Поставка не найдена");

            // Проекция позиций поставки с резолвом имени товара
            var result = supply.Items.Select(item => new
            {
                productId = item.ProductId,
                productName = _context.Products.Find(item.ProductId)?.Name ?? "—",
                expectedQuantity = item.Quantity,  // сколько должно было приехать по накладной
                unitPrice = item.UnitPrice         // закупочная цена единицы
            }).ToList();

            return Ok(new
            {
                supplyId = supply.Id,
                supplyDate = supply.Date,
                manufacturerName = supply.ManufacturerName,
                items = result
            });
        }
    }
}
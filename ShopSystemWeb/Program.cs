using ShopSystemWeb;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Подключаем базу данных SQLite
builder.Services.AddDbContext<AppDbContext>();

// Add services to the container.
builder.Services.AddControllers();

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseDefaultFiles();
app.UseStaticFiles();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// Инициализация тестовых данных при каждом запуске
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    context.Database.EnsureCreated();

    // Сначала добавляем производителей (нужны их ID для товаров)
    if (!context.Manufacturers.Any())
    {
        var molokoZavod = new Manufacturer("Молокозавод №1", "1234567890");
        var khlebZavod = new Manufacturer("Хлебозавод", "0987654321");
        context.Manufacturers.Add(molokoZavod);
        context.Manufacturers.Add(khlebZavod);
        context.SaveChanges();

        // Теперь добавляем товары, ссылаясь на сохранённых производителей
        context.Products.Add(new Product("Молоко", 80m, 50, molokoZavod.Id));
        context.Products.Add(new Product("Хлеб", 40m, 30, khlebZavod.Id));
        context.SaveChanges();
    }

    // Всегда пересоздаём пользователей — Role проставится из конструкторов
    context.Users.RemoveRange(context.Users);
    context.Users.Add(new Seller("seller", "Петров П.П.", 1));
    context.Users.Add(new Manager("admin", "Иванов И.И.", "Администрация"));
    context.Users.Add(new WarehouseKeeper("keeper", "Сидоров С.С.", "Секция А"));
    context.SaveChanges();
    Console.WriteLine("Пользователи пересозданы с ролями!");
}

app.Run();
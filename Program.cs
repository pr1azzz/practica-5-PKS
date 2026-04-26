using Microsoft.EntityFrameworkCore;
using ProductionManager.Data;
using ProductionManager.Models;

// Включаем поддержку локального времени для PostgreSQL
AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// Заполнение тестовых данных
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await dbContext.Database.EnsureCreatedAsync();
    
    if (!dbContext.ProductionLines.Any())
    {
        dbContext.ProductionLines.AddRange(
            new ProductionLine { Name = "Линия А", Status = "Active", EfficiencyFactor = 1.0f },
            new ProductionLine { Name = "Линия Б", Status = "Active", EfficiencyFactor = 0.9f },
            new ProductionLine { Name = "Линия В", Status = "Active", EfficiencyFactor = 1.2f }
        );
        
        dbContext.Materials.AddRange(
            new Material { Name = "Пластик ABS", Quantity = 500, UnitOfMeasure = "кг", MinimalStock = 100 },
            new Material { Name = "Микросхема", Quantity = 1000, UnitOfMeasure = "шт", MinimalStock = 200 },
            new Material { Name = "Металлический корпус", Quantity = 300, UnitOfMeasure = "шт", MinimalStock = 50 }
        );
        
        dbContext.Products.AddRange(
            new Product { Name = "Смартфон X1", Description = "Мощный смартфон", Category = "Электроника", ProductionTimePerUnit = 15, MinimalStock = 50 },
            new Product { Name = "Ноутбук Pro", Description = "Для работы и игр", Category = "Электроника", ProductionTimePerUnit = 30, MinimalStock = 30 },
            new Product { Name = "Планшет Lite", Description = "Компактный планшет", Category = "Электроника", ProductionTimePerUnit = 20, MinimalStock = 40 }
        );
        
        await dbContext.SaveChangesAsync();
        
        // Добавляем связи Product-Material
        var product1 = await dbContext.Products.FirstOrDefaultAsync(p => p.Name == "Смартфон X1");
        var product2 = await dbContext.Products.FirstOrDefaultAsync(p => p.Name == "Ноутбук Pro");
        var plastic = await dbContext.Materials.FirstOrDefaultAsync(m => m.Name == "Пластик ABS");
        var chip = await dbContext.Materials.FirstOrDefaultAsync(m => m.Name == "Микросхема");
        
        if (product1 != null && product2 != null && plastic != null && chip != null)
        {
            dbContext.ProductMaterials.AddRange(
                new ProductMaterial { ProductId = product1.Id, MaterialId = plastic.Id, QuantityNeeded = 0.5m },
                new ProductMaterial { ProductId = product1.Id, MaterialId = chip.Id, QuantityNeeded = 2 },
                new ProductMaterial { ProductId = product2.Id, MaterialId = plastic.Id, QuantityNeeded = 1.5m },
                new ProductMaterial { ProductId = product2.Id, MaterialId = chip.Id, QuantityNeeded = 5 }
            );
            await dbContext.SaveChangesAsync();
        }
        
        Console.WriteLine("✅ Тестовые данные добавлены");
    }
}

app.Run();
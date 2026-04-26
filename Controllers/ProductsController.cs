using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionManager.Data;
using ProductionManager.Models;

namespace ProductionManager.Controllers
{
    public class ProductsController : Controller
    {
        private readonly ApplicationDbContext _db;
        
        public ProductsController(ApplicationDbContext db)
        {
            _db = db;
        }
        
        // GET: Список продуктов с фильтром по категории
        public async Task<IActionResult> Index(string category)
        {
            // Получаем все продукты с материалами
            var productsQuery = _db.Products
                .Include(p => p.ProductMaterials)
                .ThenInclude(pm => pm.Material)
                .AsQueryable();
            
            // Применяем фильтр по категории (если выбран)
            if (!string.IsNullOrEmpty(category) && category != "all")
            {
                productsQuery = productsQuery.Where(p => p.Category == category);
                ViewBag.SelectedCategory = category;
            }
            else
            {
                ViewBag.SelectedCategory = "all";
            }
            
            var products = await productsQuery.ToListAsync();
            
            // Получаем список уникальных категорий для фильтра
            var categories = await _db.Products
                .Select(p => p.Category)
                .Where(c => !string.IsNullOrEmpty(c))
                .Distinct()
                .ToListAsync();
            
            ViewBag.Categories = categories;
            
            return View(products);
        }
        
        // GET: Создание продукта
        public async Task<IActionResult> Create()
        {
            ViewBag.Materials = await _db.Materials.ToListAsync();
            return View();
        }
        
        // POST: Создание продукта
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Product product, int[] materialIds, decimal[] quantities)
        {
            if (ModelState.IsValid)
            {
                _db.Products.Add(product);
                await _db.SaveChangesAsync();
                
                if (materialIds != null)
                {
                    for (int i = 0; i < materialIds.Length; i++)
                    {
                        if (materialIds[i] > 0 && quantities[i] > 0)
                        {
                            _db.ProductMaterials.Add(new ProductMaterial
                            {
                                ProductId = product.Id,
                                MaterialId = materialIds[i],
                                QuantityNeeded = quantities[i]
                            });
                        }
                    }
                    await _db.SaveChangesAsync();
                }
                TempData["Success"] = $"Продукт \"{product.Name}\" успешно создан";
                return RedirectToAction(nameof(Index));
            }
            
            ViewBag.Materials = await _db.Materials.ToListAsync();
            return View(product);
        }
        
        // GET: Редактирование продукта
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _db.Products
                .Include(p => p.ProductMaterials)
                .ThenInclude(pm => pm.Material)
                .FirstOrDefaultAsync(p => p.Id == id);
                
            if (product == null)
            {
                return NotFound();
            }
            
            ViewBag.Materials = await _db.Materials.ToListAsync();
            return View(product);
        }
        
        // POST: Редактирование продукта
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Product product, int[] materialIds, decimal[] quantities)
        {
            if (id != product.Id)
            {
                return NotFound();
            }
            
            if (ModelState.IsValid)
            {
                try
                {
                    // Удаляем старые связи
                    var oldMaterials = _db.ProductMaterials.Where(pm => pm.ProductId == id);
                    _db.ProductMaterials.RemoveRange(oldMaterials);
                    
                    // Обновляем продукт
                    _db.Update(product);
                    await _db.SaveChangesAsync();
                    
                    // Добавляем новые связи
                    if (materialIds != null)
                    {
                        for (int i = 0; i < materialIds.Length; i++)
                        {
                            if (materialIds[i] > 0 && quantities[i] > 0)
                            {
                                _db.ProductMaterials.Add(new ProductMaterial
                                {
                                    ProductId = product.Id,
                                    MaterialId = materialIds[i],
                                    QuantityNeeded = quantities[i]
                                });
                            }
                        }
                        await _db.SaveChangesAsync();
                    }
                    
                    TempData["Success"] = $"Продукт \"{product.Name}\" успешно обновлён";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_db.Products.Any(p => p.Id == id))
                    {
                        return NotFound();
                    }
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }
            
            ViewBag.Materials = await _db.Materials.ToListAsync();
            return View(product);
        }
        
        // POST: Удаление продукта
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _db.Products.FindAsync(id);
            if (product != null)
            {
                // Удаляем связанные материалы
                var materials = _db.ProductMaterials.Where(pm => pm.ProductId == id);
                _db.ProductMaterials.RemoveRange(materials);
                
                _db.Products.Remove(product);
                await _db.SaveChangesAsync();
                TempData["Success"] = $"Продукт \"{product.Name}\" удалён";
            }
            return RedirectToAction(nameof(Index));
        }
        
        // GET: Получить категории для фильтра (AJAX)
        [HttpGet]
        public async Task<IActionResult> GetCategories()
        {
            var categories = await _db.Products
                .Select(p => p.Category)
                .Where(c => !string.IsNullOrEmpty(c))
                .Distinct()
                .ToListAsync();
            
            return Json(categories);
        }
    }
}
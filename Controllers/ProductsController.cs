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
        
        // Список продуктов
        public async Task<IActionResult> Index(string category)
        {
            var products = _db.Products.Include(p => p.ProductMaterials).ThenInclude(pm => pm.Material).AsQueryable();
            
            if (!string.IsNullOrEmpty(category))
            {
                products = products.Where(p => p.Category == category);
            }
            
            ViewBag.Categories = await _db.Products.Select(p => p.Category).Distinct().ToListAsync();
            return View(await products.ToListAsync());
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
                var materials = _db.ProductMaterials.Where(pm => pm.ProductId == id);
                _db.ProductMaterials.RemoveRange(materials);
                _db.Products.Remove(product);
                await _db.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
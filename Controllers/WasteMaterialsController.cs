using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionManager.Data;
using ProductionManager.Models;

namespace ProductionManager.Controllers
{
    public class WasteMaterialsController : Controller
    {
        private readonly ApplicationDbContext _db;
        
        public WasteMaterialsController(ApplicationDbContext db)
        {
            _db = db;
        }
        
        // GET: Список отходов
        public async Task<IActionResult> Index()
        {
            var wasteMaterials = await _db.WasteMaterials
                .OrderByDescending(w => w.CreatedAt)
                .ToListAsync();
            
            ViewBag.TotalWaste = wasteMaterials.Sum(w => w.Quantity);
            ViewBag.TotalWasteCount = wasteMaterials.Count;
            
            // Отладочная информация
            Console.WriteLine($"📊 Найдено отходов: {wasteMaterials.Count} записей, всего: {ViewBag.TotalWaste:F2} ед.");
            
            return View(wasteMaterials);
        }
        
        // POST: Утилизация отходов
        [HttpPost]
        public async Task<IActionResult> Dispose(int id)
        {
            var waste = await _db.WasteMaterials.FindAsync(id);
            if (waste != null)
            {
                _db.WasteMaterials.Remove(waste);
                await _db.SaveChangesAsync();
                TempData["Success"] = $"Отходы материала \"{waste.Name}\" утилизированы";
            }
            return RedirectToAction(nameof(Index));
        }
        
        // POST: Утилизация всех отходов
        [HttpPost]
        public async Task<IActionResult> DisposeAll()
        {
            var allWaste = await _db.WasteMaterials.ToListAsync();
            int count = allWaste.Count;
            decimal total = allWaste.Sum(w => w.Quantity);
            _db.WasteMaterials.RemoveRange(allWaste);
            await _db.SaveChangesAsync();
            TempData["Success"] = $"Все отходы утилизированы. Всего: {total:F2} ед., {count} записей.";
            return RedirectToAction(nameof(Index));
        }
        
        // GET: Статистика по отходам
        [HttpGet]
        public async Task<IActionResult> Statistics()
        {
            var wasteMaterials = await _db.WasteMaterials.ToListAsync();
            
            var stats = wasteMaterials
                .GroupBy(w => w.Name)
                .Select(g => new
                {
                    MaterialName = g.Key,
                    TotalWaste = g.Sum(w => w.Quantity),
                    Unit = g.First().UnitOfMeasure,
                    Count = g.Count()
                })
                .OrderByDescending(s => s.TotalWaste)
                .ToList();
            
            return Json(stats);
        }
    }
}
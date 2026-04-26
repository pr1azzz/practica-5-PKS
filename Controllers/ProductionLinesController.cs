using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionManager.Data;
using ProductionManager.Models;

namespace ProductionManager.Controllers
{
    public class ProductionLinesController : Controller
    {
        private readonly ApplicationDbContext _db;
        
        public ProductionLinesController(ApplicationDbContext db)
        {
            _db = db;
        }
        
        // GET: Список линий
        public async Task<IActionResult> Index()
        {
            var lines = await _db.ProductionLines
                .Include(l => l.CurrentWorkOrder)
                .ThenInclude(wo => wo.Product)
                .ToListAsync();
            return View(lines);
        }
        
        // GET: Создание линии
        public IActionResult Create()
        {
            return View();
        }
        
        // POST: Создание линии
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductionLine line)
        {
            if (ModelState.IsValid)
            {
                if (string.IsNullOrEmpty(line.Status))
                {
                    line.Status = "Active";
                }
                if (line.EfficiencyFactor == 0)
                {
                    line.EfficiencyFactor = 1.0f;
                }
                
                _db.ProductionLines.Add(line);
                await _db.SaveChangesAsync();
                TempData["Success"] = $"Линия \"{line.Name}\" успешно создана";
                return RedirectToAction(nameof(Index));
            }
            return View(line);
        }
        
        // GET: Редактирование линии
        public async Task<IActionResult> Edit(int id)
        {
            var line = await _db.ProductionLines.FindAsync(id);
            if (line == null)
            {
                return NotFound();
            }
            return View(line);
        }
        
        // POST: Редактирование линии
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ProductionLine line)
        {
            if (id != line.Id)
            {
                return NotFound();
            }
            
            if (ModelState.IsValid)
            {
                try
                {
                    _db.Update(line);
                    await _db.SaveChangesAsync();
                    TempData["Success"] = $"Линия \"{line.Name}\" успешно обновлена";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_db.ProductionLines.Any(l => l.Id == id))
                    {
                        return NotFound();
                    }
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(line);
        }
        
        // POST: Изменение статуса линии
        [HttpPost]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var line = await _db.ProductionLines.FindAsync(id);
            if (line != null)
            {
                line.Status = line.Status == "Active" ? "Stopped" : "Active";
                await _db.SaveChangesAsync();
                TempData["Success"] = $"Линия \"{line.Name}\" теперь {line.Status}";
            }
            return RedirectToAction(nameof(Index));
        }
        
        // POST: Обновление эффективности
        [HttpPost]
        public async Task<IActionResult> UpdateEfficiency(int id, float factor)
        {
            var line = await _db.ProductionLines.FindAsync(id);
            if (line != null)
            {
                line.EfficiencyFactor = Math.Clamp(factor, 0.5f, 2.0f);
                await _db.SaveChangesAsync();
                TempData["Success"] = $"Коэффициент эффективности линии \"{line.Name}\" обновлён до {line.EfficiencyFactor}";
            }
            return RedirectToAction(nameof(Index));
        }
        
        // POST: Удаление линии
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var line = await _db.ProductionLines.FindAsync(id);
            if (line != null)
            {
                // Проверяем, есть ли активные заказы на этой линии
                var hasActiveOrders = await _db.WorkOrders
                    .AnyAsync(o => o.ProductionLineId == id && o.Status != "Completed" && o.Status != "Cancelled");
                
                if (hasActiveOrders)
                {
                    TempData["Error"] = "Нельзя удалить линию с активными заказами";
                    return RedirectToAction(nameof(Index));
                }
                
                _db.ProductionLines.Remove(line);
                await _db.SaveChangesAsync();
                TempData["Success"] = $"Линия \"{line.Name}\" удалена";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
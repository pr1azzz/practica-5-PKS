using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionManager.Data;
using ProductionManager.Models;

namespace ProductionManager.Controllers
{
    public class MaterialsController : Controller
    {
        private readonly ApplicationDbContext _db;
        
        public MaterialsController(ApplicationDbContext db)
        {
            _db = db;
        }
        
        // Список материалов
        public async Task<IActionResult> Index()
        {
            var materials = await _db.Materials.ToListAsync();
            return View(materials);
        }
        
        // GET: Добавление материала
        public IActionResult Create()
        {
            return View();
        }
        
        // POST: Добавление материала
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Material material)
        {
            if (ModelState.IsValid)
            {
                _db.Materials.Add(material);
                await _db.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(material);
        }
        
        // GET: Редактирование материала
        public async Task<IActionResult> Edit(int id)
        {
            var material = await _db.Materials.FindAsync(id);
            if (material == null)
            {
                return NotFound();
            }
            return View(material);
        }
        
        // POST: Редактирование материала
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Material material)
        {
            if (id != material.Id)
            {
                return NotFound();
            }
            
            if (ModelState.IsValid)
            {
                try
                {
                    _db.Update(material);
                    await _db.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_db.Materials.Any(m => m.Id == id))
                    {
                        return NotFound();
                    }
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(material);
        }
        
        // POST: Пополнение количества
        [HttpPost]
        public async Task<IActionResult> Restock(int id, decimal amount)
        {
            var material = await _db.Materials.FindAsync(id);
            if (material != null)
            {
                material.Quantity += amount;
                await _db.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
        
        // POST: Удаление материала
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var material = await _db.Materials.FindAsync(id);
            if (material != null)
            {
                _db.Materials.Remove(material);
                await _db.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }
    }
}
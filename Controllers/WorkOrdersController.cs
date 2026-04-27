using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionManager.Data;
using ProductionManager.Models;

namespace ProductionManager.Controllers
{
    public class WorkOrdersController : Controller
    {
        private readonly ApplicationDbContext _db;
        
        public WorkOrdersController(ApplicationDbContext db)
        {
            _db = db;
        }
        
        // GET: Список заказов
        public async Task<IActionResult> Index(string status)
        {
            var orders = await _db.WorkOrders
                .Include(o => o.Product)
                .Include(o => o.ProductionLine)
                .OrderByDescending(o => o.Id)
                .ToListAsync();
            
            if (!string.IsNullOrEmpty(status) && status != "all")
            {
                orders = orders.Where(o => o.Status == status).ToList();
            }
            
            ViewBag.CurrentStatus = status;
            return View(orders);
        }
        
        // GET: Создание заказа
        public async Task<IActionResult> Create()
        {
            ViewBag.Products = await _db.Products.ToListAsync();
            ViewBag.Lines = await _db.ProductionLines
                .Where(l => l.Status == "Active")
                .ToListAsync();
            
            return View();
        }
        
        // GET: Получить данные продукта для авторасчёта
        [HttpGet]
        public async Task<IActionResult> GetProductData(int productId, int quantity, int? lineId)
        {
            var product = await _db.Products.FindAsync(productId);
            if (product == null)
            {
                return Json(new { error = "Продукт не найден" });
            }
            
            // Рассчитываем время
            int totalMinutes = quantity * product.ProductionTimePerUnit;
            
            // Учитываем эффективность линии
            if (lineId.HasValue)
            {
                var line = await _db.ProductionLines.FindAsync(lineId.Value);
                if (line != null && line.EfficiencyFactor > 0)
                {
                    totalMinutes = (int)(totalMinutes / line.EfficiencyFactor);
                }
            }
            
            DateTime estimatedEndDate = DateTime.Now.AddMinutes(totalMinutes);
            
            // Проверяем наличие материалов
            var materials = await _db.ProductMaterials
                .Where(pm => pm.ProductId == productId)
                .Include(pm => pm.Material)
                .ToListAsync();
            
            bool hasEnoughMaterials = true;
            List<string> materialIssues = new List<string>();
            
            foreach (var material in materials)
            {
                decimal needed = material.QuantityNeeded * quantity;
                if (material.Material.Quantity < needed)
                {
                    hasEnoughMaterials = false;
                    materialIssues.Add($"{material.Material.Name}: нужно {needed:F2} {material.Material.UnitOfMeasure}, в наличии {material.Material.Quantity:F2}");
                }
            }
            
            return Json(new
            {
                productionTime = product.ProductionTimePerUnit,
                totalMinutes = totalMinutes,
                estimatedEndDate = estimatedEndDate.ToString("dd.MM.yyyy HH:mm"),
                hasEnoughMaterials = hasEnoughMaterials,
                materialIssues = materialIssues
            });
        }
        
        // POST: Создание заказа
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(WorkOrder order)
        {
            ModelState.Remove("ProductionLine");
            ModelState.Remove("Product");
            
            if (ModelState.IsValid)
            {
                var product = await _db.Products.FindAsync(order.ProductId);
                if (product == null)
                {
                    ModelState.AddModelError("", "Продукт не найден");
                    await LoadViewBags();
                    return View(order);
                }
                
                // Рассчитываем сроки
                int totalMinutes = order.Quantity * product.ProductionTimePerUnit;
                
                if (order.ProductionLineId.HasValue && order.ProductionLineId.Value > 0)
                {
                    var line = await _db.ProductionLines.FindAsync(order.ProductionLineId.Value);
                    if (line != null && line.EfficiencyFactor > 0)
                    {
                        totalMinutes = (int)(totalMinutes / line.EfficiencyFactor);
                    }
                }
                
                order.EstimatedEndDate = DateTime.Now.AddMinutes(totalMinutes);
                order.StartDate = DateTime.Now;
                order.Status = "Pending";
                order.ProgressPercent = 0;
                
                // Проверяем наличие материалов
                var materials = await _db.ProductMaterials
                    .Where(pm => pm.ProductId == order.ProductId)
                    .Include(pm => pm.Material)
                    .ToListAsync();
                
                bool hasEnoughMaterials = true;
                foreach (var material in materials)
                {
                    decimal needed = material.QuantityNeeded * order.Quantity;
                    if (material.Material.Quantity < needed)
                    {
                        hasEnoughMaterials = false;
                        ModelState.AddModelError("", $"Недостаточно материала: {material.Material.Name} (нужно {needed:F2} {material.Material.UnitOfMeasure})");
                    }
                }
                
                if (!hasEnoughMaterials)
                {
                    await LoadViewBags();
                    return View(order);
                }
                
                _db.WorkOrders.Add(order);
                await _db.SaveChangesAsync();
                
                TempData["Success"] = $"Заказ №{order.Id} успешно создан";
                return RedirectToAction(nameof(Index));
            }
            
            await LoadViewBags();
            return View(order);
        }
        
        // POST: Запуск заказа в производство
        [HttpPost]
        public async Task<IActionResult> Start(int id)
        {
            var order = await _db.WorkOrders
                .Include(o => o.Product)
                .ThenInclude(p => p.ProductMaterials)
                .ThenInclude(pm => pm.Material)
                .FirstOrDefaultAsync(o => o.Id == id);
            
            if (order != null && order.Status == "Pending")
            {
                // Проверяем, свободна ли выбранная линия
                if (order.ProductionLineId.HasValue)
                {
                    var line = await _db.ProductionLines.FindAsync(order.ProductionLineId.Value);
                    if (line != null)
                    {
                        var activeOrderOnLine = await _db.WorkOrders
                            .AnyAsync(o => o.ProductionLineId == order.ProductionLineId.Value 
                                           && (o.Status == "InProgress" || o.Status == "Paused")
                                           && o.Id != id);
                        
                        if (activeOrderOnLine)
                        {
                            TempData["Error"] = $"Линия \"{line.Name}\" уже выполняет другой заказ. Дождитесь его завершения.";
                            return RedirectToAction(nameof(Index));
                        }
                    }
                }
                
                // Проверяем и списываем материалы
                foreach (var pm in order.Product!.ProductMaterials)
                {
                    decimal needed = pm.QuantityNeeded * order.Quantity;
                    
                    if (pm.Material.Quantity < needed)
                    {
                        TempData["Error"] = $"Недостаточно материала: {pm.Material.Name} (нужно {needed:F2} {pm.Material.UnitOfMeasure}, в наличии {pm.Material.Quantity:F2})";
                        return RedirectToAction(nameof(Index));
                    }
                }
                
                // Списание материалов (полное списание при запуске)
                foreach (var pm in order.Product.ProductMaterials)
                {
                    decimal needed = pm.QuantityNeeded * order.Quantity;
                    pm.Material.Quantity -= needed;
                    Console.WriteLine($"📦 Списано {needed:F2} {pm.Material.UnitOfMeasure} материала {pm.Material.Name}");
                }
                
                order.Status = "InProgress";
                order.StartDate = DateTime.Now;
                
                // Пересчитываем время завершения
                var product = order.Product;
                int totalMinutes = order.Quantity * product.ProductionTimePerUnit;
                if (order.ProductionLineId.HasValue)
                {
                    var line = await _db.ProductionLines.FindAsync(order.ProductionLineId.Value);
                    if (line != null && line.EfficiencyFactor > 0)
                    {
                        totalMinutes = (int)(totalMinutes / line.EfficiencyFactor);
                    }
                }
                order.EstimatedEndDate = DateTime.Now.AddMinutes(totalMinutes);
                
                // Обновляем CurrentWorkOrderId в линии
                if (order.ProductionLineId.HasValue)
                {
                    var line = await _db.ProductionLines.FindAsync(order.ProductionLineId.Value);
                    if (line != null)
                    {
                        line.CurrentWorkOrderId = order.Id;
                        _db.ProductionLines.Update(line);
                        Console.WriteLine($"✅ Линия {line.Name} теперь выполняет заказ №{order.Id} ({order.Product?.Name})");
                    }
                }
                
                _db.WorkOrders.Update(order);
                await _db.SaveChangesAsync();
                
                TempData["Success"] = $"Заказ №{order.Id} запущен в производство. Списано материалов на {order.Quantity} шт.";
            }
            
            return RedirectToAction(nameof(Index));
        }
        
        // POST: Отмена заказа (с учётом возврата материалов и отходов)
        [HttpPost]
        public async Task<IActionResult> Cancel(int id)
        {
            var order = await _db.WorkOrders
                .Include(o => o.Product)
                .ThenInclude(p => p.ProductMaterials)
                .ThenInclude(pm => pm.Material)
                .Include(o => o.ProductionLine)
                .FirstOrDefaultAsync(o => o.Id == id);
            
            if (order != null && order.Status != "Completed" && order.Status != "Cancelled")
            {
                int progressPercent = order.ProgressPercent;
                
                Console.WriteLine($"🔄 Отмена заказа №{order.Id}. Прогресс: {progressPercent}%");
                
                if (order.Product != null && order.Product.ProductMaterials != null && order.Product.ProductMaterials.Any())
                {
                    foreach (var pm in order.Product.ProductMaterials)
                    {
                        if (pm.Material == null) continue;
                        
                        decimal totalNeeded = pm.QuantityNeeded * order.Quantity;
                        bool isDiscrete = pm.Material.UnitOfMeasure == "шт";
                        
                        if (isDiscrete)
                        {
                            // ===== ДЛЯ ШТУЧНЫХ МАТЕРИАЛОВ =====
                            int totalNeededInt = (int)Math.Ceiling(totalNeeded);
                            
                            // Рассчитываем, сколько штук потрачено при данном прогрессе
                            int usedCount = 0;
                            if (totalNeededInt > 0)
                            {
                                int thresholdPerUnit = 100 / totalNeededInt;
                                for (int i = 1; i <= totalNeededInt; i++)
                                {
                                    if (progressPercent >= i * thresholdPerUnit)
                                    {
                                        usedCount = i;
                                    }
                                }
                            }
                            
                            int remainingCount = totalNeededInt - usedCount;
                            
                            // Возвращаем неиспользованные материалы
                            if (remainingCount > 0)
                            {
                                pm.Material.Quantity += remainingCount;
                                Console.WriteLine($"↩️ Возвращено {remainingCount} {pm.Material.UnitOfMeasure} материала {pm.Material.Name} (не использовано)");
                            }
                            
                            // Отработанные материалы уходят в брак
                            if (usedCount > 0)
                            {
                                var waste = new WasteMaterial
                                {
                                    Name = pm.Material.Name,
                                    Quantity = usedCount,
                                    UnitOfMeasure = pm.Material.UnitOfMeasure,
                                    OriginalMaterialId = pm.Material.Id,
                                    WorkOrderId = order.Id,
                                    Reason = $"Отмена заказа №{order.Id} (прогресс: {progressPercent}%) - потрачено {usedCount} шт.",
                                    ProgressAtCancel = progressPercent,
                                    CreatedAt = DateTime.Now
                                };
                                _db.WasteMaterials.Add(waste);
                                Console.WriteLine($"⚠️ Списано {usedCount} {pm.Material.UnitOfMeasure} материала {pm.Material.Name} в брак");
                            }
                        }
                        else
                        {
                            // ===== ДЛЯ НЕПРЕРЫВНЫХ МАТЕРИАЛОВ (кг, л, м) =====
                            // Прогресс тратится пропорционально с дробными значениями
                            decimal usedNeeded = totalNeeded * (progressPercent / 100m);
                            decimal remainingNeeded = totalNeeded - usedNeeded;
                            
                            Console.WriteLine($"📊 {pm.Material.Name}: всего={totalNeeded:F2}, использовано={usedNeeded:F2}, осталось={remainingNeeded:F2}");
                            
                            // Возвращаем неиспользованные материалы на склад
                            if (remainingNeeded > 0)
                            {
                                pm.Material.Quantity += remainingNeeded;
                                Console.WriteLine($"↩️ Возвращено {remainingNeeded:F2} {pm.Material.UnitOfMeasure} {pm.Material.Name} (не использовано)");
                            }
                            
                            // 50% использованных материалов возвращается, 50% в брак
                            if (usedNeeded > 0)
                            {
                                decimal wasteQuantity = usedNeeded * 0.5m;
                                decimal returnQuantity = usedNeeded * 0.5m;
                                
                                if (returnQuantity > 0)
                                {
                                    pm.Material.Quantity += returnQuantity;
                                    Console.WriteLine($"↩️ Возвращено {returnQuantity:F2} {pm.Material.UnitOfMeasure} {pm.Material.Name} (возврат из брака)");
                                }
                                
                                if (wasteQuantity > 0)
                                {
                                    var waste = new WasteMaterial
                                    {
                                        Name = pm.Material.Name,
                                        Quantity = wasteQuantity,
                                        UnitOfMeasure = pm.Material.UnitOfMeasure,
                                        OriginalMaterialId = pm.Material.Id,
                                        WorkOrderId = order.Id,
                                        Reason = $"Отмена заказа №{order.Id} (прогресс: {progressPercent}%)",
                                        ProgressAtCancel = progressPercent,
                                        CreatedAt = DateTime.Now
                                    };
                                    _db.WasteMaterials.Add(waste);
                                    Console.WriteLine($"⚠️ Добавлено {wasteQuantity:F2} {pm.Material.UnitOfMeasure} {pm.Material.Name} в брак");
                                }
                            }
                        }
                    }
                }
                else
                {
                    Console.WriteLine($"⚠️ У заказа №{order.Id} нет связанных материалов");
                }
                
                // Освобождаем линию
                if (order.ProductionLineId.HasValue)
                {
                    var line = await _db.ProductionLines.FindAsync(order.ProductionLineId.Value);
                    if (line != null && line.CurrentWorkOrderId == order.Id)
                    {
                        line.CurrentWorkOrderId = null;
                        _db.ProductionLines.Update(line);
                        Console.WriteLine($"✅ Линия {line.Name} освобождена (отмена заказа №{order.Id})");
                    }
                }
                
                order.Status = "Cancelled";
                _db.WorkOrders.Update(order);
                await _db.SaveChangesAsync();
                
                decimal totalWaste = await _db.WasteMaterials
                    .Where(w => w.WorkOrderId == order.Id)
                    .SumAsync(w => w.Quantity);
                    
                TempData["Success"] = $"Заказ №{order.Id} отменён. Списано в брак: {totalWaste:F2} ед.";
            }
            
            return RedirectToAction(nameof(Index));
        }
        
        // POST: Обновление прогресса
        [HttpPost]
        public async Task<IActionResult> UpdateProgress(int id, int percent)
        {
            var order = await _db.WorkOrders.FindAsync(id);
            if (order != null && order.Status == "InProgress")
            {
                order.ProgressPercent = Math.Clamp(percent, 0, 100);
                
                if (order.ProgressPercent >= 100)
                {
                    order.Status = "Completed";
                    order.ProgressPercent = 100;
                    
                    // Освобождаем линию
                    if (order.ProductionLineId.HasValue)
                    {
                        var line = await _db.ProductionLines.FindAsync(order.ProductionLineId.Value);
                        if (line != null && line.CurrentWorkOrderId == order.Id)
                        {
                            line.CurrentWorkOrderId = null;
                            _db.ProductionLines.Update(line);
                            Console.WriteLine($"✅ Линия {line.Name} освобождена (заказ №{order.Id} завершён)");
                        }
                    }
                    
                    TempData["Success"] = $"Заказ №{order.Id} завершён";
                }
                
                _db.WorkOrders.Update(order);
                await _db.SaveChangesAsync();
            }
            
            return RedirectToAction(nameof(Index));
        }
        
        // GET: Проверка активных заказов (автообновление)
        [HttpGet]
        public async Task<IActionResult> CheckActiveOrders()
        {
            var activeOrders = await _db.WorkOrders
                .Include(o => o.ProductionLine)
                .Where(o => o.Status == "InProgress")
                .ToListAsync();
            
            var now = DateTime.Now;
            var updated = false;
            
            foreach (var order in activeOrders)
            {
                // Проверяем, не истёк ли срок выполнения
                if (now >= order.EstimatedEndDate)
                {
                    order.Status = "Completed";
                    order.ProgressPercent = 100;
                    
                    if (order.ProductionLineId.HasValue)
                    {
                        var line = await _db.ProductionLines.FindAsync(order.ProductionLineId.Value);
                        if (line != null && line.CurrentWorkOrderId == order.Id)
                        {
                            line.CurrentWorkOrderId = null;
                            _db.ProductionLines.Update(line);
                        }
                    }
                    _db.WorkOrders.Update(order);
                    updated = true;
                }
                else
                {
                    // Проверяем, активна ли линия
                    bool isLineActive = true;
                    if (order.ProductionLineId.HasValue)
                    {
                        var line = await _db.ProductionLines.FindAsync(order.ProductionLineId.Value);
                        isLineActive = line != null && line.Status == "Active";
                    }
                    
                    if (isLineActive)
                    {
                        // Автоматический расчёт прогресса по времени
                        var totalDuration = (order.EstimatedEndDate - order.StartDate).TotalMinutes;
                        var elapsed = (now - order.StartDate).TotalMinutes;
                        
                        if (totalDuration > 0)
                        {
                            var calculatedProgress = (int)((elapsed / totalDuration) * 100);
                            calculatedProgress = Math.Clamp(calculatedProgress, 0, 99);
                            
                            if (calculatedProgress > order.ProgressPercent)
                            {
                                order.ProgressPercent = calculatedProgress;
                                _db.WorkOrders.Update(order);
                                updated = true;
                            }
                        }
                    }
                }
            }
            
            if (updated)
            {
                await _db.SaveChangesAsync();
            }
            
            return Json(new { updated = updated, count = activeOrders.Count });
        }
        
        // GET: Расписание линии
        public async Task<IActionResult> LineSchedule(int lineId)
        {
            var line = await _db.ProductionLines.FindAsync(lineId);
            if (line == null)
            {
                return NotFound();
            }
            
            var orders = await _db.WorkOrders
                .Include(o => o.Product)
                .Where(o => o.ProductionLineId == lineId && o.Status != "Cancelled")
                .OrderBy(o => o.StartDate)
                .ToListAsync();
            
            ViewBag.LineName = line.Name;
            return View(orders);
        }
        
        // POST: Перенос даты завершения заказа
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reschedule(int id, DateTime newEndDate)
        {
            var order = await _db.WorkOrders.FindAsync(id);
            if (order == null)
            {
                return NotFound();
            }
            
            if (order.Status == "Pending" || order.Status == "InProgress" || order.Status == "Paused")
            {
                // Если заказ приостановлен, при переносе даты также корректируем прогресс
                if (order.Status == "Paused" && order.ProgressPercent > 0)
                {
                    // Пересчитываем прогресс на основе новой даты
                    var totalDuration = (newEndDate - order.StartDate).TotalMinutes;
                    var elapsed = (DateTime.Now - order.StartDate).TotalMinutes;
                    
                    if (totalDuration > 0 && elapsed > 0)
                    {
                        var calculatedProgress = (int)((elapsed / totalDuration) * 100);
                        order.ProgressPercent = Math.Clamp(calculatedProgress, 0, order.ProgressPercent);
                    }
                }
                
                order.EstimatedEndDate = newEndDate;
                await _db.SaveChangesAsync();
                TempData["Success"] = $"Дата завершения заказа №{order.Id} изменена на {newEndDate:dd.MM.yyyy HH:mm}";
            }
            else
            {
                TempData["Error"] = "Нельзя изменить дату завершённого или отменённого заказа";
            }
            
            return RedirectToAction(nameof(LineSchedule), new { lineId = order.ProductionLineId });
        }
        
        // GET: Детали заказа
        public async Task<IActionResult> Details(int id)
        {
            var order = await _db.WorkOrders
                .Include(o => o.Product)
                .ThenInclude(p => p.ProductMaterials)
                .ThenInclude(pm => pm.Material)
                .Include(o => o.ProductionLine)
                .FirstOrDefaultAsync(o => o.Id == id);
            
            if (order == null)
            {
                return NotFound();
            }
            
            return View(order);
        }
        
        // GET: Получение доступных линий (AJAX)
        [HttpGet]
        public async Task<IActionResult> GetAvailableLines()
        {
            var lines = await _db.ProductionLines
                .Where(l => l.Status == "Active")
                .Select(l => new { l.Id, l.Name, l.EfficiencyFactor })
                .ToListAsync();
            
            return Json(lines);
        }
        
        // Вспомогательный метод для загрузки данных в ViewBag
        private async Task LoadViewBags()
        {
            ViewBag.Products = await _db.Products.ToListAsync();
            ViewBag.Lines = await _db.ProductionLines
                .Where(l => l.Status == "Active")
                .ToListAsync();
        }
    }
}
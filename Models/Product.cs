using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace ProductionManager.Models
{
    public class Product
    {
        [Key]
        public int Id { get; set; }
        
        [Required(ErrorMessage = "Название продукта обязательно")]
        [Display(Name = "Название продукта")]
        public string Name { get; set; } = "";
        
        [Display(Name = "Описание")]
        public string Description { get; set; } = "";
        
        [Display(Name = "Технические характеристики")]
        public string Specifications { get; set; } = ""; // JSON формат
        
        [Display(Name = "Категория")]
        public string Category { get; set; } = "";
        
        [Display(Name = "Минимальный запас на складе")]
        public int MinimalStock { get; set; } = 10;
        
        [Display(Name = "Время производства одной единицы (мин)")]
        public int ProductionTimePerUnit { get; set; }
        
        // Навигационные свойства
        public virtual ICollection<WorkOrder> WorkOrders { get; set; } = new List<WorkOrder>();
        public virtual ICollection<ProductMaterial> ProductMaterials { get; set; } = new List<ProductMaterial>();
    }
}
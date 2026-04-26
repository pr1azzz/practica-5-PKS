using System.ComponentModel.DataAnnotations;

namespace ProductionManager.Models
{
    public class Material
    {
        [Key]
        public int Id { get; set; }
        
        [Required]
        [Display(Name = "Название материала")]
        public string Name { get; set; } = "";
        
        [Display(Name = "Количество на складе")]
        public decimal Quantity { get; set; }
        
        [Display(Name = "Единица измерения")]
        public string UnitOfMeasure { get; set; } = "шт";
        
        [Display(Name = "Минимальный запас")]
        public decimal MinimalStock { get; set; } = 10;
        
        // Навигационное свойство
        public virtual ICollection<ProductMaterial> ProductMaterials { get; set; } = new List<ProductMaterial>();
    }
}
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProductionManager.Models
{
    public class WasteMaterial
    {
        [Key]
        public int Id { get; set; }
        
        [Required]
        [Display(Name = "Название материала")]
        public string Name { get; set; } = "";
        
        [Display(Name = "Количество отходов")]
        public decimal Quantity { get; set; }
        
        [Display(Name = "Единица измерения")]
        public string UnitOfMeasure { get; set; } = "";
        
        [Display(Name = "Дата образования")]
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        
        [Display(Name = "Исходный материал")]
        public int? OriginalMaterialId { get; set; }
        
        [Display(Name = "От какого заказа")]
        public int? WorkOrderId { get; set; }
        
        [Display(Name = "Причина")]
        public string Reason { get; set; } = "";
        
        [Display(Name = "Процент выполнения на момент отмены")]
        public int ProgressAtCancel { get; set; } = 0;
    }
}
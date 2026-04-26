using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProductionManager.Models
{
    public class ProductionLine
    {
        [Key]
        public int Id { get; set; }
        
        [Required]
        [Display(Name = "Название линии")]
        public string Name { get; set; } = "";
        
        [Display(Name = "Статус")]
        public string Status { get; set; } = "Active"; // Active, Stopped, Paused
        
        [Display(Name = "Коэффициент эффективности")]
        [Range(0.5, 2.0)]
        public float EfficiencyFactor { get; set; } = 1.0f;
        
        [Display(Name = "Текущий заказ")]
        public int? CurrentWorkOrderId { get; set; }
        
        // Навигационное свойство
        [ForeignKey("CurrentWorkOrderId")]
        public virtual WorkOrder? CurrentWorkOrder { get; set; }
        
        public virtual ICollection<WorkOrder> WorkOrders { get; set; } = new List<WorkOrder>();
    }
}
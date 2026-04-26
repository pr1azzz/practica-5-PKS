using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ProductionManager.Models
{
    public class WorkOrder
    {
        [Key]
        public int Id { get; set; }
        
        [Required]
        public int ProductId { get; set; }
        
        public int? ProductionLineId { get; set; }
        
        [Required]
        [Range(1, 100000)]
        [Display(Name = "Количество")]
        public int Quantity { get; set; }
        
        [Display(Name = "Дата начала")]
        public DateTime StartDate { get; set; }
        
        [Display(Name = "Плановая дата завершения")]
        public DateTime EstimatedEndDate { get; set; }
        
        [Display(Name = "Статус")]
        public string Status { get; set; } = "Pending"; // Pending, InProgress, Paused, Completed, Cancelled
        
        [Display(Name = "Прогресс (%)")]
        [Range(0, 100)]
        public int ProgressPercent { get; set; } = 0;
        
        // Навигационные свойства
        [ForeignKey("ProductId")]
        public virtual Product? Product { get; set; }
        
        [ForeignKey("ProductionLineId")]
        public virtual ProductionLine? ProductionLine { get; set; }
    }
}
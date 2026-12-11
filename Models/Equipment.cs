using System.ComponentModel.DataAnnotations;

namespace InventoryMvcApp.Models;

public class Equipment
{
    // 1
    public int Id { get; set; }

    // 2
    [Required(ErrorMessage = "Asset tag is required.")]
    [StringLength(20)]
    [Display(Name = "Asset Tag")]
    public string AssetTag { get; set; } = string.Empty;

    // 3
    [Required(ErrorMessage = "Item name is required.")]
    [StringLength(100)]
    [Display(Name = "Item Name")]
    public string ItemName { get; set; } = string.Empty;

    // 4
    [Required(ErrorMessage = "Brand is required.")]
    [StringLength(60)]
    public string Brand { get; set; } = string.Empty;

    // 5 (Foreign Key → Category)
    [Display(Name = "Category")]
    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    // 6
    [Range(0, 500000, ErrorMessage = "Unit cost must be between 0 and 500,000.")]
    [Display(Name = "Unit Cost (PHP)")]
    public decimal UnitCost { get; set; }

    // 7
    [Range(1, 500, ErrorMessage = "Total quantity must be between 1 and 500.")]
    [Display(Name = "Total Quantity")]
    public int TotalQuantity { get; set; } = 1;

    // 8
    [Range(0, 500, ErrorMessage = "Available stock must be between 0 and 500.")]
    [Display(Name = "Available Stock")]
    public int AvailableStock { get; set; } = 1;

    // 9
    [DataType(DataType.Date)]
    [Display(Name = "Date Acquired")]
    public DateTime DateAcquired { get; set; } = DateTime.Today;

    // 10
    [Display(Name = "Operational")]
    public bool IsOperational { get; set; } = true;

    // Navigation: one Equipment has many BorrowRecords
    public List<BorrowRecord> BorrowRecords { get; set; } = new();
}
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace LonghornBank.Models
{
    // A lookup table (instead of an enum) because admins can add new stock types later
    [Index(nameof(TypeName), IsUnique = true)]
    public class StockType
    {
        public int StockTypeID { get; set; }

        [Required]
        [Display(Name = "Type Name")]
        public string TypeName { get; set; } = string.Empty;

        // One stock type -> many stocks
        public ICollection<Stock> Stocks { get; set; } = new List<Stock>();
    }
}

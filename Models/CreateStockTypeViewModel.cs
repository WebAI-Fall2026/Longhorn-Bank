using System.ComponentModel.DataAnnotations;

namespace LonghornBank.Models
{
    // The form an admin fills in to add a NEW kind of stock or fund (for example "Bond Funds").
    // The five starting types already exist; new ones become available in the "Add New Stock" drop-down.
    public class CreateStockTypeViewModel
    {
        [Required(ErrorMessage = "Please enter a name for the new stock type.")]
        [StringLength(50, ErrorMessage = "The type name can be at most 50 characters.")]
        [Display(Name = "Type Name")]
        public string? TypeName { get; set; }
    }
}

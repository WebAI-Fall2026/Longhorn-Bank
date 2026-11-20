using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LonghornBank.Models
{
    // The dispute status lives ONLY here (not duplicated on Transaction)
    public enum DisputeStatus
    {
        Submitted,
        Accepted,
        Rejected,
        Adjusted
    }

    public class Dispute
    {
        public int DisputeID { get; set; }

        [Required]
        [Display(Name = "Customer Comments")]
        public string CustomerComments { get; set; } = string.Empty;

        // The amount the customer says the transaction should have been
        [Required]
        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Correct Amount")]
        [DisplayFormat(DataFormatString = "{0:C2}")]
        public decimal CorrectAmount { get; set; }

        // Optional (?): the supplied data does not say whether deletion was requested
        [Display(Name = "Delete Requested")]
        public bool? DeleteRequested { get; set; }

        [Display(Name = "Status")]
        public DisputeStatus DisputeStatus { get; set; }

        // Optional (?): filled in by an admin when the dispute is resolved
        [Display(Name = "Admin Comments")]
        public string? AdminComments { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        [Display(Name = "Adjusted Amount")]
        [DisplayFormat(DataFormatString = "{0:C2}")]
        public decimal? AdjustedAmount { get; set; }

        // ---- Foreign keys and navigation properties ----

        // The transaction being disputed
        public int TransactionID { get; set; }
        public Transaction Transaction { get; set; } = null!;

        // The customer who filed the dispute (required)
        public string SubmittedByUserID { get; set; } = string.Empty;
        public AppUser SubmittedBy { get; set; } = null!;

        // The admin who resolved it (optional until someone resolves it)
        public string? ResolvedByUserID { get; set; }
        public AppUser? ResolvedBy { get; set; }
    }
}

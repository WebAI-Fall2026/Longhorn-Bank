using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace LonghornBank.Models
{
    // An investment account is just an Account whose type is Investment
    // (the supplied data calls this type "Stock"; we store it as Investment)
    public enum AccountType
    {
        Checking,
        Savings,
        IRA,
        Investment
    }

    // Approval is separate from IsActive: an account can be approved but inactive, or the reverse
    public enum ApprovalStatus
    {
        Pending,
        Approved,
        Rejected
    }

    // Makes the database refuse two accounts with the same account number
    [Index(nameof(AccountNumber), IsUnique = true)]
    public class Account
    {
        public int AccountID { get; set; }

        // 10-digit number such as 2290000001 (too big for int, so we use long)
        [Required]
        [Display(Name = "Account Number")]
        public long AccountNumber { get; set; }

        [Required]
        [Display(Name = "Account Name")]
        public string AccountName { get; set; } = string.Empty;

        public AccountType AccountType { get; set; }

        // The supplied data includes a balance for every account, so we keep it as a stored column
        [Required]
        [Column(TypeName = "decimal(18,2)")]
        [DisplayFormat(DataFormatString = "{0:C2}")]
        public decimal Balance { get; set; }

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;

        // Optional (?): only the 5 investment accounts in the supplied data have an approval value
        [Display(Name = "Approval Status")]
        public ApprovalStatus? ApprovalStatus { get; set; }

        // ---- Foreign keys and navigation properties ----

        // The customer who owns the account (required: every account has an owner)
        // UserID is the foreign key column; User lets us reach the whole AppUser object
        public string UserID { get; set; } = string.Empty;
        public AppUser User { get; set; } = null!;

        // The employee/admin who approved the account (optional)
        public string? ApprovedByUserID { get; set; }
        public AppUser? ApprovedBy { get; set; }

        public ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();

        // Only used when AccountType = Investment: the share purchases held in this account
        public ICollection<StockPurchase> StockPurchases { get; set; } = new List<StockPurchase>();
    }
}

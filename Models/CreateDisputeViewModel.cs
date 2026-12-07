
using System.ComponentModel.DataAnnotations;

namespace LonghornBank.Models
{
    // ViewModel for the "Dispute a Transaction" form.
    // A ViewModel is a class made just for ONE page. It holds only the fields that page shows
    // or collects, so the page can never change data it should not (like the transaction itself).
    public class CreateDisputeViewModel
    {
        // ---------- Which transaction is being disputed ----------
        // Sent back with the form (hidden field) so the POST knows which transaction this is.
        // The controller ALWAYS re-loads the transaction from the database and re-checks that it
        // belongs to the logged-in customer, so a changed value cannot be used to dispute someone else's.
        public int TransactionID { get; set; }

        // ---------- Read-only summary shown at the top of the form ----------
        // These are only for display. The controller fills them in from the database every time.
        public TransactionType TransactionType { get; set; }
        public DateTime TransactionDate { get; set; }
        public decimal Amount { get; set; }
        public string? AccountName { get; set; }
        public string? AccountNumberMasked { get; set; }
        public string? Description { get; set; }

        // ---------- The three fields the customer must fill in ----------

        [Required(ErrorMessage = "Please explain what is wrong with this transaction.")]
        [StringLength(1000, ErrorMessage = "Please keep your comments under 1,000 characters.")]
        [Display(Name = "Comments")]
        public string? CustomerComments { get; set; }

        [Required(ErrorMessage = "Please enter the correct amount of this transaction.")]
        [Range(typeof(decimal), "0", "1000000",
            ErrorMessage = "The correct amount must be between $0.00 and $1,000,000.00.")]
        [Display(Name = "Correct Amount")]
        public decimal? CorrectAmount { get; set; }

        [Required(ErrorMessage = "Please choose whether you want this transaction deleted.")]
        [Display(Name = "Request deletion of this transaction?")]
        public bool? DeleteRequested { get; set; }

        // ---------- Optional AI drafting explanation ----------
        // Gemini uses this to help draft CustomerComments.
        // This is NOT saved as part of the dispute.
        [StringLength(1000, ErrorMessage = "Please keep your explanation under 1,000 characters.")]
        [Display(Name = "What would you like help explaining?")]
        public string? AIExplanation { get; set; }
    }
}
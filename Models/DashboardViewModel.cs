namespace LonghornBank.Models
{
    // Holds the numbers shown on the staff dashboard (the home page for admins and employees).
    // Only admins see "tasks waiting", so these stay 0 for employees.
    public class DashboardViewModel
    {
        // Large deposits ($5,000 or more) waiting for an admin to approve or reject them
        public int PendingDepositCount { get; set; }

        // Disputes a customer submitted that no admin has resolved yet
        public int OpenDisputeCount { get; set; }

        // Investment accounts customers applied for that an admin has not approved yet
        public int PendingInvestmentAccountCount { get; set; }
    }
}

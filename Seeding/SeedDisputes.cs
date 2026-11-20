using LonghornBank.DAL;
using LonghornBank.Models;

namespace LonghornBank.Seeding
{
    public static class SeedDisputes
    {
        // Seeds the 3 disputes. Run "Seed Transactions" first: each dispute is about one transaction.
        public static void SeedAllDisputes(AppDbContext context)
        {
            // each line is ONE row of the Disputes sheet: customer email, sheet ID of the disputed
            // transaction, correct amount, the customer's comments, status
            AddDispute(context, "cbaker@freezing.co.uk", 10, 300m, "I don’t remember buying so many snacks", DisputeStatus.Submitted);
            AddDispute(context, "cbaker@freezing.co.uk", 7, 2000m, "I deposited more than $1,600", DisputeStatus.Adjusted);
            AddDispute(context, "cbaker@freezing.co.uk", 14, 0m, "Remove my fee!", DisputeStatus.Rejected);

            context.SaveChanges();
        }

        private static void AddDispute(AppDbContext context, string customerEmail, int transactionSheetID,
            decimal correctAmount, string comments, DisputeStatus status)
        {
            // the customer who filed the dispute
            AppUser? customer = context.Users.FirstOrDefault(u => u.Email == customerEmail);
            if (customer == null)
            {
                throw new Exception("The customer " + customerEmail + " was not found. Seed People first.");
            }

            // the transaction being disputed
            Transaction transaction = SeedTransactions.FindBySheetID(context, transactionSheetID);

            // skip this dispute if it is already in the database (prevents duplicates)
            if (context.Disputes.Any(d => d.TransactionID == transaction.TransactionID && d.CustomerComments == comments))
            {
                return;
            }

            context.Disputes.Add(new Dispute()
            {
                TransactionID = transaction.TransactionID,
                SubmittedByUserID = customer.Id,
                CustomerComments = comments,
                CorrectAmount = correctAmount,
                DisputeStatus = status
                // ResolvedByUserID, AdminComments, AdjustedAmount, and DeleteRequested stay empty:
                // the supplied data does not include them
            });
        }
    }
}

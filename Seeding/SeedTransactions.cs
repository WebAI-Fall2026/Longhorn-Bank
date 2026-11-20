using LonghornBank.DAL;
using LonghornBank.Models;

namespace LonghornBank.Seeding
{
    public static class SeedTransactions
    {
        // Seeds the 28 transactions. Run "Seed Accounts" first: every transaction belongs to an account.
        public static void SeedAllTransactions(AppDbContext context)
        {
            // If transactions are already in the database, do nothing (prevents duplicates)
            if (context.Transactions.Any())
            {
                return;
            }

            // Build a lookup of account number -> account ID so each transaction can find its account
            Dictionary<long, int> accountIDs = context.Accounts.ToDictionary(a => a.AccountNumber, a => a.AccountID);

            // each call below is ONE row of the Transactions sheet: account number, type, amount,
            // date, description, comments, transfer ID.
            // The two rows of each transfer (sheet IDs 4+5, 8+9, 11+12) share a TransferID.
            // Sheet IDs 27 and 28 have no date in the workbook. The instructor said (Slack, Nov 14) to use
            // March 8, 2026 for both: the date of the matching AAPL stock purchase.
            // Every seeded transaction is stored as Approved. The instructor also said the $6,000
            // deposit (sheet ID 3) is an already-approved historical transaction, not a pending one.
            // Sheet ID 1
            AddTransaction(context, accountIDs, 2290000021, TransactionType.Deposit, 4000m, new DateTime(2026, 1, 15), null, null, null);
            // Sheet ID 2
            AddTransaction(context, accountIDs, 2290000022, TransactionType.Deposit, 2200m, new DateTime(2026, 3, 5), null, "paycheck", null);
            // Sheet ID 3
            AddTransaction(context, accountIDs, 2290000022, TransactionType.Deposit, 6000m, new DateTime(2026, 3, 9), null, null, null);
            // Sheet ID 4
            AddTransaction(context, accountIDs, 2290000022, TransactionType.Transfer, -1200m, new DateTime(2026, 4, 14), "Transfer to 2290000021", "adding to checking", 1);
            // Sheet ID 5
            AddTransaction(context, accountIDs, 2290000021, TransactionType.Transfer, 1200m, new DateTime(2026, 4, 14), "Transfer from 2290000022", null, 1);
            // Sheet ID 6
            AddTransaction(context, accountIDs, 2290000022, TransactionType.Withdraw, 352m, new DateTime(2026, 4, 21), null, "to have cash", null);
            // Sheet ID 7
            AddTransaction(context, accountIDs, 2290000023, TransactionType.Deposit, 1500m, new DateTime(2026, 3, 8), null, null, null);
            // Sheet ID 8
            AddTransaction(context, accountIDs, 2290000024, TransactionType.Transfer, -3000m, new DateTime(2026, 4, 20), "Transfer to 2290000021", null, 2);
            // Sheet ID 9
            AddTransaction(context, accountIDs, 2290000021, TransactionType.Transfer, 3000m, new DateTime(2026, 4, 20), "Transfer from 2290000024", null, 2);
            // Sheet ID 10
            AddTransaction(context, accountIDs, 2290000021, TransactionType.Withdraw, 578.12m, new DateTime(2026, 4, 19), null, "WebAI project snack expenses", null);
            // Sheet ID 11
            AddTransaction(context, accountIDs, 2290000026, TransactionType.Transfer, -52m, new DateTime(2026, 4, 29), "Transfer to 2290000025", null, 3);
            // Sheet ID 12
            AddTransaction(context, accountIDs, 2290000025, TransactionType.Transfer, 52m, new DateTime(2026, 4, 29), "Transfer from 2290000026", null, 3);
            // Sheet ID 13
            AddTransaction(context, accountIDs, 2290000021, TransactionType.Withdraw, -1450.3m, new DateTime(2026, 4, 1), "Stock Purchase - Account 2290000024", null, null);
            // Sheet ID 14
            AddTransaction(context, accountIDs, 2290000024, TransactionType.Fee, -10m, new DateTime(2026, 4, 1), "Fee: AAPL", null, null);
            // Sheet ID 15
            AddTransaction(context, accountIDs, 2290000024, TransactionType.Withdraw, -1606.8m, new DateTime(2026, 4, 3), "Stock Purchase - Account 2290000024", "YOLO", null);
            // Sheet ID 16
            AddTransaction(context, accountIDs, 2290000024, TransactionType.Fee, -10m, new DateTime(2026, 4, 3), "Fee: GME", null, null);
            // Sheet ID 17
            AddTransaction(context, accountIDs, 2290000024, TransactionType.Withdraw, -36.2m, new DateTime(2026, 4, 28), "Stock Purchase - Account 2290000024", null, null);
            // Sheet ID 18
            AddTransaction(context, accountIDs, 2290000024, TransactionType.Fee, -10m, new DateTime(2026, 4, 28), "Fee: FLCEX", null, null);
            // Sheet ID 19
            AddTransaction(context, accountIDs, 2290000009, TransactionType.Withdraw, -200m, new DateTime(2026, 3, 5), "Stock Purchase - Account 2290000009", null, null);
            // Sheet ID 20
            AddTransaction(context, accountIDs, 2290000009, TransactionType.Fee, -10m, new DateTime(2026, 3, 5), "Fee: AAPL", null, null);
            // Sheet ID 21
            AddTransaction(context, accountIDs, 2290000009, TransactionType.Withdraw, -160m, new DateTime(2026, 3, 6), "Stock Purchase - Account 2290000009", null, null);
            // Sheet ID 22
            AddTransaction(context, accountIDs, 2290000009, TransactionType.Fee, -10m, new DateTime(2026, 3, 6), "Fee: GOOG", null, null);
            // Sheet ID 23
            AddTransaction(context, accountIDs, 2290000009, TransactionType.Withdraw, -300m, new DateTime(2026, 3, 7), "Stock Purchase - Account 2290000009", "I am investing for my future", null);
            // Sheet ID 24
            AddTransaction(context, accountIDs, 2290000009, TransactionType.Fee, -10m, new DateTime(2026, 3, 7), "Fee: SPY", null, null);
            // Sheet ID 25
            AddTransaction(context, accountIDs, 2290000009, TransactionType.Withdraw, -15m, new DateTime(2026, 3, 8), "Stock Purchase - Account 2290000009", null, null);
            // Sheet ID 26
            AddTransaction(context, accountIDs, 2290000009, TransactionType.Fee, -10m, new DateTime(2026, 3, 8), "Fee: FLCEX", null, null);
            // Sheet ID 27
            AddTransaction(context, accountIDs, 2290000009, TransactionType.Withdraw, -150m, new DateTime(2026, 3, 8), "Stock Purchase - Account 2290000009", null, null);
            // Sheet ID 28
            AddTransaction(context, accountIDs, 2290000009, TransactionType.Fee, -10m, new DateTime(2026, 3, 8), "Fee: AAPL", null, null);
        }

        private static void AddTransaction(AppDbContext context, Dictionary<long, int> accountIDs, long accountNumber,
            TransactionType type, decimal amount, DateTime date, string? description, string? comments, int? transferID)
        {
            if (accountIDs.ContainsKey(accountNumber) == false)
            {
                throw new Exception("Account " + accountNumber + " was not found. Seed Accounts first.");
            }

            context.Transactions.Add(new Transaction()
            {
                AccountID = accountIDs[accountNumber],
                TransactionType = type,
                Amount = amount,
                TransactionDate = date,
                Description = description,
                Comments = comments,
                TransferID = transferID,
                Status = TransactionStatus.Approved   // all supplied transactions already happened and are approved
            });

            // Each transaction is saved one at a time ON PURPOSE. That makes the database hand out
            // IDs in the same order as the spreadsheet, which the Dispute and Stock Purchase
            // seeds rely on to find the right transaction (see FindBySheetID below).
            context.SaveChanges();
        }

        // Finds the transaction for a sheet ID (1 to 28) from the supplied workbook.
        // Sheet ID 1 is the first transaction we saved, sheet ID 2 is the second, and so on.
        public static Transaction FindBySheetID(AppDbContext context, int sheetID)
        {
            List<Transaction> firstTwentyEight = context.Transactions.OrderBy(t => t.TransactionID).Take(28).ToList();

            if (firstTwentyEight.Count < 28)
            {
                throw new Exception("The transactions were not found. Seed Transactions first.");
            }

            return firstTwentyEight[sheetID - 1];
        }
    }
}

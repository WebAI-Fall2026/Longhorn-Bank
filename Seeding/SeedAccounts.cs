using LonghornBank.DAL;
using LonghornBank.Models;

namespace LonghornBank.Seeding
{
    public static class SeedAccounts
    {
        // Seeds the 28 accounts. Run "Seed People" first: every account needs its owner to exist.
        public static void SeedAllAccounts(AppDbContext context)
        {
            // The spreadsheet's "Reviewer" column says Jason White approved the investment accounts.
            // He is one of our seeded employees, so we look him up by email.
            AppUser? reviewer = context.Users.FirstOrDefault(u => u.Email == "j.white@longhornbank.neet");
            if (reviewer == null)
            {
                throw new Exception("The reviewer (Jason White) was not found. Seed People first.");
            }

            // each line is ONE row of the Accounts sheet: account number, owner email, account name,
            // type, balance, approval status, approved by. (The sheet's "Stock" type is stored as Investment.)
            AddAccount(context, 2290000001, "Dixon@aool.com", "Shan's Stock", AccountType.Investment, 0m, ApprovalStatus.Approved, reviewer);
            AddAccount(context, 2290000002, "willsheff@email.com", "William's Savings", AccountType.Savings, 40035.5m, null, null);
            AddAccount(context, 2290000003, "smartinmartin.Martin@aool.com", "Gregory's Checking", AccountType.Checking, 39779.49m, null, null);
            AddAccount(context, 2290000004, "avelasco@yaho.com", "Allen's Checking", AccountType.Checking, 47277.33m, null, null);
            AddAccount(context, 2290000005, "rwood@voyager.net", "Reagan's Checking", AccountType.Checking, 70812.15m, null, null);
            AddAccount(context, 2290000006, "nelson.Kelly@aool.com", "Kelly's Savings", AccountType.Savings, 21901.97m, null, null);
            AddAccount(context, 2290000007, "erynrice@aool.com", "Eryn's Checking", AccountType.Checking, 70480.99m, null, null);
            AddAccount(context, 2290000008, "westj@pioneer.net", "Jake's Savings", AccountType.Savings, 7916.4m, null, null);
            AddAccount(context, 2290000009, "mb@aool.com", "Michelle's Stock", AccountType.Investment, 0m, ApprovalStatus.Approved, reviewer);
            AddAccount(context, 2290000010, "jeff@ggmail.com", "Jeffrey's Savings", AccountType.Savings, 69576.83m, null, null);
            AddAccount(context, 2290000011, "nelson.Kelly@aool.com", "Kelly's Stock", AccountType.Investment, 0m, ApprovalStatus.Approved, reviewer);
            AddAccount(context, 2290000012, "erynrice@aool.com", "Eryn's Checking 2", AccountType.Checking, 30279.33m, null, null);
            AddAccount(context, 2290000013, "mackcloud@pimpdaddy.com", "Jennifer's IRA", AccountType.IRA, 53177.21m, null, null);
            AddAccount(context, 2290000014, "ss34@ggmail.com", "Sarah's Savings", AccountType.Savings, 11958.08m, null, null);
            AddAccount(context, 2290000015, "tanner@ggmail.com", "Jeremy's Savings", AccountType.Savings, 72990.47m, null, null);
            AddAccount(context, 2290000016, "liz@ggmail.com", "Elizabeth's Savings", AccountType.Savings, 7417.2m, null, null);
            AddAccount(context, 2290000017, "ra@aoo.com", "Allen's IRA", AccountType.IRA, 75866.69m, null, null);
            AddAccount(context, 2290000018, "johnsmith187@aool.com", "John's Stock", AccountType.Investment, 0m, ApprovalStatus.Approved, reviewer);
            AddAccount(context, 2290000019, "mclarence@aool.com", "Clarence's Savings", AccountType.Savings, 1642.82m, null, null);
            AddAccount(context, 2290000020, "ss34@ggmail.com", "Sarah's Checking", AccountType.Checking, 84421.45m, null, null);
            AddAccount(context, 2290000021, "cbaker@freezing.co.uk", "CBaker's Checking", AccountType.Checking, 4523m, null, null);
            AddAccount(context, 2290000022, "cbaker@freezing.co.uk", "CBaker's Savings", AccountType.Savings, 1000m, null, null);
            AddAccount(context, 2290000023, "cbaker@freezing.co.uk", "CBaker's IRA", AccountType.IRA, 1000m, null, null);
            AddAccount(context, 2290000024, "cbaker@freezing.co.uk", "CBaker's Stock", AccountType.Investment, 1m, ApprovalStatus.Approved, reviewer);
            AddAccount(context, 2290000025, "chaley@thug.com", "C-dawg's Checking", AccountType.Checking, 4.04m, null, null);
            AddAccount(context, 2290000026, "chaley@thug.com", "C-dawg's Savings", AccountType.Savings, 350m, null, null);
            AddAccount(context, 2290000027, "mgar@aool.com", "Margaret's IRA", AccountType.IRA, 3500m, null, null);
            AddAccount(context, 2290000028, "ra@aoo.com", "Allen's Checking", AccountType.Checking, 1000m, null, null);

            context.SaveChanges();
        }

        private static void AddAccount(AppDbContext context, long accountNumber, string ownerEmail, string accountName,
            AccountType accountType, decimal balance, ApprovalStatus? approvalStatus, AppUser? approvedBy)
        {
            // skip this account if the number is already in the database (prevents duplicates)
            if (context.Accounts.Any(a => a.AccountNumber == accountNumber))
            {
                return;
            }

            // find the owner by email to get their ID
            AppUser? owner = context.Users.FirstOrDefault(u => u.Email == ownerEmail);
            if (owner == null)
            {
                throw new Exception("The account owner " + ownerEmail + " was not found. Seed People first.");
            }

            context.Accounts.Add(new Account()
            {
                AccountNumber = accountNumber,
                AccountName = accountName,
                AccountType = accountType,
                Balance = balance,
                IsActive = true,                    // every account in the supplied data is active
                ApprovalStatus = approvalStatus,    // empty for accounts that never needed approval
                UserID = owner.Id,
                ApprovedByUserID = approvedBy?.Id   // empty when there is no approver
            });
        }
    }
}

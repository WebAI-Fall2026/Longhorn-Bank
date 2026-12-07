using LonghornBank.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace LonghornBank.DAL
{
    // The DbContext is our connection to the database. Each DbSet below becomes one table.
    // Inheriting from IdentityDbContext<AppUser> also creates the Identity tables
    // (AspNetUsers = our User table, AspNetRoles, etc.). Those are technical tables, not
    // extra business entities.
    public class AppDbContext : IdentityDbContext<AppUser>
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            // Always call the base method first so Identity can build its own tables
            base.OnModelCreating(builder);

            // Settings from the class template for the Azure SQL "Basic" tier
            builder.HasPerformanceLevel("Basic");
            builder.HasServiceTier("Basic");

            // ---- Relationships that EF cannot figure out on its own ----
            // When two classes are linked in MORE THAN ONE way, we must say which
            // property pairs with which foreign key.

            // Account <-> AppUser, way #1: the OWNER of the account
            builder.Entity<Account>()
                .HasOne(a => a.User)
                .WithMany(u => u.Accounts)
                .HasForeignKey(a => a.UserID);

            // Account <-> AppUser, way #2: the person who APPROVED the account (optional)
            builder.Entity<Account>()
                .HasOne(a => a.ApprovedBy)
                .WithMany(u => u.ApprovedAccounts)
                .HasForeignKey(a => a.ApprovedByUserID);

            // Dispute <-> AppUser, way #1: the customer who SUBMITTED the dispute
            builder.Entity<Dispute>()
                .HasOne(d => d.SubmittedBy)
                .WithMany(u => u.SubmittedDisputes)
                .HasForeignKey(d => d.SubmittedByUserID);

            // Dispute <-> AppUser, way #2: the admin who RESOLVED the dispute (optional)
            builder.Entity<Dispute>()
                .HasOne(d => d.ResolvedBy)
                .WithMany(u => u.ResolvedDisputes)
                .HasForeignKey(d => d.ResolvedByUserID);

            // StockPurchase <-> Transaction is ONE-TO-ONE: each purchase has exactly one funding
            // transaction, and a transaction funds at most one purchase.
            // The foreign key lives on StockPurchase.
            builder.Entity<StockPurchase>()
                .HasOne(sp => sp.FundingTransaction)
                .WithOne(t => t.StockPurchase)
                .HasForeignKey<StockPurchase>(sp => sp.FundingTransactionID);

            // StockPurchase <-> Transaction (the fee) is also ONE-TO-ONE and optional.
            // It is a second, different link between the same two classes, so it is spelled out too.
            builder.Entity<StockPurchase>()
                .HasOne(sp => sp.FeeTransaction)
                .WithOne()
                .HasForeignKey<StockPurchase>(sp => sp.FeeTransactionID);

            // ---- Turn off cascading deletes for OUR tables ----
            // By default, deleting a parent row silently deletes its children. SQL Server also
            // refuses some of our relationships because there would be several cascade paths
            // (for example User -> Account -> Transaction -> Dispute AND User -> Dispute).
            // The bank must also keep accounts and transactions, so we use Restrict:
            // a parent row cannot be deleted while child rows still point to it.
            // (Only classes in our Models namespace are changed; Identity's tables are untouched.)
            foreach (var entityType in builder.Model.GetEntityTypes()
                         .Where(e => e.ClrType.Namespace == typeof(Account).Namespace))
            {
                foreach (var foreignKey in entityType.GetForeignKeys())
                {
                    foreignKey.DeleteBehavior = DeleteBehavior.Restrict;
                }
            }
        }

        // One DbSet per business entity. There is NO DbSet<AppUser>: Identity creates that table itself.
        public DbSet<Account> Accounts { get; set; }
        public DbSet<Transaction> Transactions { get; set; }
        public DbSet<Dispute> Disputes { get; set; }
        public DbSet<StockType> StockTypes { get; set; }
        public DbSet<Stock> Stocks { get; set; }
        public DbSet<StockPurchase> StockPurchases { get; set; }
        public DbSet<SaleAllocation> SaleAllocations { get; set; }
    }
}

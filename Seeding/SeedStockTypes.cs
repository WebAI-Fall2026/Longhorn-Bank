using LonghornBank.DAL;
using LonghornBank.Models;

namespace LonghornBank.Seeding
{
    public static class SeedStockTypes
    {
        // Seeds the 5 distinct stock types found in the supplied Stocks sheet
        public static void SeedAllStockTypes(AppDbContext context)
        {
            List<String> typeNames = new List<String>()
            {
                "Ordinary",
                "ETF",
                "Futures",
                "Mutual Fund",
                "Index Fund"
            };

            foreach (String name in typeNames)
            {
                // only add the type if it is not already in the database (prevents duplicates)
                if (context.StockTypes.Any(t => t.TypeName == name) == false)
                {
                    context.StockTypes.Add(new StockType() { TypeName = name });
                }
            }

            context.SaveChanges();
        }
    }
}

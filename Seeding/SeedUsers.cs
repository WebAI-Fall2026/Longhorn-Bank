using Microsoft.AspNetCore.Identity;

using LonghornBank.Utilities;
using LonghornBank.DAL;
using LonghornBank.Models;

namespace LonghornBank.Seeding
{
    public static class SeedUsers
    {
        // Seeds all 73 users (51 customers + 22 employees) from the supplied workbook.
        // Customers and employees are all AppUser rows; UserType and the Identity role tell them apart.
        public async static Task<IdentityResult> SeedAllUsers(UserManager<AppUser> userManager, AppDbContext context)
        {
            //Create a list of AddUserModels
            List<AddUserModel> AllUsers = new List<AddUserModel>();

            // Each line below is ONE row of the spreadsheet. The values are in this order:
            // email, password, first name, middle initial, last name, street, city, state,
            // zip, phone, birthday, user type
            // ---------- 51 CUSTOMERS (sheet: Customers, in the same order as the spreadsheet) ----------
            AllUsers.Add(NewUser("cbaker@freezing.co.uk", "gazing", "Christopher", "L", "Baker", "1245 Lake Austin Blvd.", "Austin", "TX", "78733", "5125571146", new DateTime(1991, 2, 7), UserType.Customer));
            AllUsers.Add(NewUser("mb@aool.com", "banquet", "Michelle", null, "Banks", "1300 Tall Pine Lane", "San Antonio", "TX", "78261", "2102678873", new DateTime(1990, 6, 23), UserType.Customer));
            AllUsers.Add(NewUser("fd@aool.com", "666666", "Franco", "V", "Broccolo", "62 Browning Rd", "Houston", "TX", "77019", "8175659699", new DateTime(1986, 5, 6), UserType.Customer));
            AllUsers.Add(NewUser("wendy@ggmail.com", "clover", "Wendy", "L", "Chang", "202 Bellmont Hall", "Austin", "TX", "78713", "5125943222", new DateTime(1964, 12, 21), UserType.Customer));
            AllUsers.Add(NewUser("limchou@yaho.com", "austin", "Lim", null, "Chou", "1600 Teresa Lane", "San Antonio", "TX", "78266", "2107724599", new DateTime(1950, 6, 14), UserType.Customer));
            AllUsers.Add(NewUser("Dixon@aool.com", "mailbox", "Shan", "D", "Dixon", "234 Holston Circle", "Dallas", "TX", "75208", "2142643255", new DateTime(1930, 5, 9), UserType.Customer));
            AllUsers.Add(NewUser("louann@ggmail.com", "aggies", "Lou Ann", "K", "Feeley", "600 S 8th Street W", "Houston", "TX", "77010", "8172556749", new DateTime(1930, 2, 24), UserType.Customer));
            AllUsers.Add(NewUser("tfreeley@minntonka.ci.state.mn.us", "raiders", "Tesa", "P", "Freeley", "4448 Fairview Ave.", "Houston", "TX", "77009", "8173255687", new DateTime(1935, 9, 1), UserType.Customer));
            AllUsers.Add(NewUser("mgar@aool.com", "mustangs", "Margaret", "L", "Garcia", "594 Longview", "Houston", "TX", "77003", "8176593544", new DateTime(1990, 7, 3), UserType.Customer));
            AllUsers.Add(NewUser("chaley@thug.com", "region", "Charles", "E", "Haley", "One Cowboy Pkwy", "Dallas", "TX", "75261", "2148475583", new DateTime(1985, 9, 17), UserType.Customer));
            AllUsers.Add(NewUser("jeff@ggmail.com", "hungry", "Jeffrey", "T", "Hampton", "337 38th St.", "Austin", "TX", "78705", "5126978613", new DateTime(1995, 1, 23), UserType.Customer));
            AllUsers.Add(NewUser("wjhearniii@umch.edu", "logicon", "John", "B", "Hearn", "4225 North First", "Dallas", "TX", "75237", "2148965621", new DateTime(1994, 1, 8), UserType.Customer));
            AllUsers.Add(NewUser("hicks43@ggmail.com", "doofus", "Anthony", "J", "Hicks", "32 NE Garden Ln., Ste 910", "San Antonio", "TX", "78239", "2105788965", new DateTime(1990, 10, 6), UserType.Customer));
            AllUsers.Add(NewUser("bradsingram@mall.utexas.edu", "mother", "Brad", "S", "Ingram", "6548 La Posada Ct.", "Austin", "TX", "78736", "5124678821", new DateTime(1984, 4, 12), UserType.Customer));
            AllUsers.Add(NewUser("mother.Ingram@aool.com", "whimsical", "Todd", "L", "Jacobs", "4564 Elm St.", "Austin", "TX", "78731", "5124653365", new DateTime(1983, 4, 4), UserType.Customer));
            AllUsers.Add(NewUser("victoria@aool.com", "nothing", "Victoria", "M", "Lawrence", "6639 Butterfly Ln.", "Austin", "TX", "78761", "5129457399", new DateTime(1961, 2, 3), UserType.Customer));
            AllUsers.Add(NewUser("lineback@flush.net", "GoodFellow", "Erik", "W", "Lineback", "1300 Netherland St", "San Antonio", "TX", "78293", "2102449976", new DateTime(1946, 9, 3), UserType.Customer));
            AllUsers.Add(NewUser("elowe@netscrape.net", "impede", "Ernest", "S", "Lowe", "3201 Pine Drive", "San Antonio", "TX", "78279", "2105344627", new DateTime(1992, 2, 7), UserType.Customer));
            AllUsers.Add(NewUser("luce_chuck@ggmail.com", "LuceyDucey", "Chuck", "B", "Luce", "2345 Rolling Clouds", "San Antonio", "TX", "78268", "2106983548", new DateTime(1942, 10, 25), UserType.Customer));
            AllUsers.Add(NewUser("mackcloud@pimpdaddy.com", "cloudyday", "Jennifer", "D", "MacLeod", "2504 Far West Blvd.", "Austin", "TX", "78731", "5124748138", new DateTime(1965, 8, 6), UserType.Customer));
            AllUsers.Add(NewUser("liz@ggmail.com", "emarkbark", "Elizabeth", "P", "Markham", "7861 Chevy Chase", "Austin", "TX", "78732", "5124579845", new DateTime(1959, 4, 13), UserType.Customer));
            AllUsers.Add(NewUser("mclarence@aool.com", "smartinmartin", "Clarence", "A", "Martin", "87 Alcedo St.", "Houston", "TX", "77045", "8174955201", new DateTime(1990, 1, 6), UserType.Customer));
            AllUsers.Add(NewUser("smartinmartin.Martin@aool.com", "looter", "Gregory", "R", "Martinez", "8295 Sunset Blvd.", "Houston", "TX", "77030", "8178746718", new DateTime(1987, 10, 9), UserType.Customer));
            AllUsers.Add(NewUser("cmiller@mapster.com", "chucky33", "Charles", "R", "Miller", "8962 Main St.", "Houston", "TX", "77031", "8177458615", new DateTime(1984, 7, 21), UserType.Customer));
            AllUsers.Add(NewUser("nelson.Kelly@aool.com", "orange", "Kelly", "T", "Nelson", "2601 Red River", "Austin", "TX", "78703", "5122926966", new DateTime(1956, 7, 4), UserType.Customer));
            AllUsers.Add(NewUser("jojoe@ggmail.com", "victorious", "Joe", "C", "Nguyen", "1249 4th SW St.", "Dallas", "TX", "75238", "2143125897", new DateTime(1963, 1, 29), UserType.Customer));
            AllUsers.Add(NewUser("orielly@foxnets.com", "billyboy", "Bill", "T", "O'Reilly", "8800 Gringo Drive", "San Antonio", "TX", "78260", "2103450925", new DateTime(1983, 1, 7), UserType.Customer));
            AllUsers.Add(NewUser("or@aool.com", "radicalone", "Anka", "L", "Radkovich", "1300 Elliott Pl", "Dallas", "TX", "75260", "2142345566", new DateTime(1980, 3, 31), UserType.Customer));
            AllUsers.Add(NewUser("megrhodes@freezing.co.uk", "gohorns", "Megan", "C", "Rhodes", "4587 Enfield Rd.", "Austin", "TX", "78707", "5123744746", new DateTime(1944, 8, 12), UserType.Customer));
            AllUsers.Add(NewUser("erynrice@aool.com", "iloveme", "Eryn", "M", "Rice", "3405 Rio Grande", "Austin", "TX", "78705", "5123876657", new DateTime(1934, 8, 2), UserType.Customer));
            AllUsers.Add(NewUser("jorge@hootmail.com", "greedy", "Jorge", null, "Rodriguez", "6788 Cotter Street", "Houston", "TX", "77057", "8178904374", new DateTime(1989, 8, 11), UserType.Customer));
            AllUsers.Add(NewUser("ra@aoo.com", "familiar", "Allen", "B", "Rogers", "4965 Oak Hill", "Austin", "TX", "78732", "5128752943", new DateTime(1967, 8, 27), UserType.Customer));
            AllUsers.Add(NewUser("st-jean@home.com", "historical", "Olivier", "M", "Saint-Jean", "255 Toncray Dr.", "San Antonio", "TX", "78292", "2104145678", new DateTime(1950, 7, 8), UserType.Customer));
            AllUsers.Add(NewUser("ss34@ggmail.com", "guiltless", "Sarah", "J", "Saunders", "332 Avenue C", "Austin", "TX", "78705", "5123497810", new DateTime(1977, 10, 29), UserType.Customer));
            AllUsers.Add(NewUser("willsheff@email.com", "frequent", "William", "T", "Sewell", "2365 51st St.", "Austin", "TX", "78709", "5124510084", new DateTime(1941, 4, 21), UserType.Customer));
            AllUsers.Add(NewUser("sheff44@ggmail.com", "history", "Martin", "J", "Sheffield", "3886 Avenue A", "Austin", "TX", "78705", "5125479167", new DateTime(1937, 11, 10), UserType.Customer));
            AllUsers.Add(NewUser("johnsmith187@aool.com", "squirrel", "John", "A", "Smith", "23 Hidden Forge Dr.", "San Antonio", "TX", "78280", "2108321888", new DateTime(1954, 10, 26), UserType.Customer));
            AllUsers.Add(NewUser("dustroud@mail.com", "snakes", "Dustin", "P", "Stroud", "1212 Rita Rd", "Dallas", "TX", "75221", "2142346667", new DateTime(1932, 9, 1), UserType.Customer));
            AllUsers.Add(NewUser("ericstuart@aool.com", "landus", "Eric", "D", "Stuart", "5576 Toro Ring", "Austin", "TX", "78746", "5128178335", new DateTime(1930, 12, 28), UserType.Customer));
            AllUsers.Add(NewUser("peterstump@hootmail.com", "rhythm", "Peter", "L", "Stump", "1300 Kellen Circle", "Houston", "TX", "77018", "8174560903", new DateTime(1989, 8, 13), UserType.Customer));
            AllUsers.Add(NewUser("tanner@ggmail.com", "kindly", "Jeremy", "S", "Tanner", "4347 Almstead", "Houston", "TX", "77044", "8174590929", new DateTime(1982, 5, 21), UserType.Customer));
            AllUsers.Add(NewUser("taylordjay@aool.com", "instrument", "Allison", "R", "Taylor", "467 Nueces St.", "Austin", "TX", "78705", "5124748452", new DateTime(1960, 1, 8), UserType.Customer));
            AllUsers.Add(NewUser("TayTaylor@aool.com", "arched", "Rachel", "K", "Taylor", "345 Longview Dr.", "Austin", "TX", "78705", "5124512631", new DateTime(1975, 7, 27), UserType.Customer));
            AllUsers.Add(NewUser("teefrank@hootmail.com", "median", "Frank", "J", "Tee", "5590 Lavell Dr", "Houston", "TX", "77004", "8178765543", new DateTime(1968, 4, 6), UserType.Customer));
            AllUsers.Add(NewUser("tuck33@ggmail.com", "approval", "Clent", "J", "Tucker", "312 Main St.", "Dallas", "TX", "75315", "2148471154", new DateTime(1978, 5, 19), UserType.Customer));
            AllUsers.Add(NewUser("avelasco@yaho.com", "decorate", "Allen", "G", "Velasco", "679 W. 4th", "Dallas", "TX", "75207", "2143985638", new DateTime(1963, 10, 6), UserType.Customer));
            AllUsers.Add(NewUser("westj@pioneer.net", "grover", "Jake", "T", "West", "RR 3287", "Dallas", "TX", "75323", "2148475244", new DateTime(1993, 10, 14), UserType.Customer));
            AllUsers.Add(NewUser("louielouie@aool.com", "sturdy", "Louis", "L", "Winthorpe", "2500 Padre Blvd", "Dallas", "TX", "75220", "2145650098", new DateTime(1952, 5, 31), UserType.Customer));
            AllUsers.Add(NewUser("rwood@voyager.net", "decorous", "Reagan", "B", "Wood", "447 Westlake Dr.", "Austin", "TX", "78746", "5124545242", new DateTime(1992, 4, 24), UserType.Customer));
            AllUsers.Add(NewUser("dman@wdwebsolutions.com", "nasus123", "Derek", null, "Dreibrodt", "423 Brentwood Dr", "Austin", "TX", "78705", "5556409287", new DateTime(2001, 1, 1), UserType.Customer));
            AllUsers.Add(NewUser("jman@outlook.com", "pres4baseball", "Jacob", null, "Foster", "700 Fancy St", "Austin", "TX", "78705", "5558471234", new DateTime(2000, 9, 1), UserType.Customer));

            // ---------- 22 EMPLOYEES (sheet: Employees). EmpType decides Employee vs Admin. The data has no birthdays. ----------
            AllUsers.Add(NewUser("t.jacobs@longhornbank.neet", "society", "Todd", "L", "Jacobs", "4564 Elm St.", "Houston", "TX", "77003", "8176593544", null, UserType.Employee));
            AllUsers.Add(NewUser("e.rice@longhornbank.neet", "ricearoni", "Eryn", "M", "Rice", "3405 Rio Grande", "Dallas", "TX", "75261", "2148475583", null, UserType.Employee));
            AllUsers.Add(NewUser("b.ingram@longhornbank.neet", "ingram45", "Brad", "S", "Ingram", "6548 La Posada Ct.", "Austin", "TX", "78705", "5126978613", null, UserType.Employee));
            AllUsers.Add(NewUser("a.taylor@longhornbank.neet", "nostalgic", "Allison", "R", "Taylor", "467 Nueces St.", "Dallas", "TX", "75237", "2148965621", null, UserType.Admin));
            AllUsers.Add(NewUser("g.martinez@longhornbank.neet", "fungus", "Gregory", "R", "Martinez", "8295 Sunset Blvd.", "San Antonio", "TX", "78239", "2105788965", null, UserType.Employee));
            AllUsers.Add(NewUser("m.sheffield@longhornbank.neet", "longhorns", "Martin", "J", "Sheffield", "3886 Avenue A", "Austin", "TX", "78736", "5124678821", null, UserType.Admin));
            AllUsers.Add(NewUser("j.macleod@longhornbank.neet", "smitty", "Jennifer", "D", "MacLeod", "2504 Far West Blvd.", "Austin", "TX", "78731", "5124653365", null, UserType.Admin));
            AllUsers.Add(NewUser("j.tanner@longhornbank.neet", "tanman", "Jeremy", "S", "Tanner", "4347 Almstead", "Austin", "TX", "78761", "5129457399", null, UserType.Employee));
            AllUsers.Add(NewUser("m.rhodes@longhornbank.neet", "countryrhodes", "Megan", "C", "Rhodes", "4587 Enfield Rd.", "San Antonio", "TX", "78293", "2102449976", null, UserType.Admin));
            AllUsers.Add(NewUser("e.stuart@longhornbank.neet", "stewboy", "Eric", "F", "Stuart", "5576 Toro Ring", "San Antonio", "TX", "78279", "2105344627", null, UserType.Admin));
            AllUsers.Add(NewUser("l.chung@longhornbank.neet", "lisssa", "Lisa", "N", "Chung", "234 RR 12", "San Antonio", "TX", "78268", "2106983548", null, UserType.Employee));
            AllUsers.Add(NewUser("l.swanson@longhornbank.neet", "swansong", "Leon", null, "Swanson", "245 River Rd", "Austin", "TX", "78731", "5124748138", null, UserType.Admin));
            AllUsers.Add(NewUser("w.loter@longhornbank.neet", "lottery", "Wanda", "K", "Loter", "3453 RR 3235", "Austin", "TX", "78732", "5124579845", null, UserType.Employee));
            AllUsers.Add(NewUser("j.white@longhornbank.neet", "evanescent", "Jason", "M", "White", "12 Valley View", "Houston", "TX", "77045", "8174955201", null, UserType.Admin));
            AllUsers.Add(NewUser("w.montgomery@longhornbank.neet", "monty3", "Wilda", "K", "Montgomery", "210 Blanco Dr", "Houston", "TX", "77030", "8178746718", null, UserType.Admin));
            AllUsers.Add(NewUser("h.morales@longhornbank.neet", "hecktour", "Hector", "N", "Morales", "4501 RR 140", "Houston", "TX", "77031", "8177458615", null, UserType.Employee));
            AllUsers.Add(NewUser("m.rankin@longhornbank.neet", "rankmary", "Mary", "T", "Rankin", "340 Second St", "Austin", "TX", "78703", "5122926966", null, UserType.Employee));
            AllUsers.Add(NewUser("l.walker@longhornbank.neet", "walkamile", "Larry", "G", "Walker", "9 Bison Circle", "Dallas", "TX", "75238", "2143125897", null, UserType.Admin));
            AllUsers.Add(NewUser("g.chang@longhornbank.neet", "changalang", "George", "M", "Chang", "9003 Joshua St", "San Antonio", "TX", "78260", "2103450925", null, UserType.Admin));
            AllUsers.Add(NewUser("g.gonzalez@longhornbank.neet", "offbeat", "Gwen", "J", "Gonzalez", "103 Manor Rd", "Dallas", "TX", "75260", "2142345566", null, UserType.Employee));
            AllUsers.Add(NewUser("dman@longhornbank.neet", "nasus123", "Derek", null, "Dreibrodt", "423 Brentwood Dr", "Austin", "TX", "78705", "5556409287", null, UserType.Admin));
            AllUsers.Add(NewUser("jman@longhornbank.neet", "pres4baseball", "Jacob", null, "Foster", "700 Fancy St", "Austin", "TX", "78705", "5558471234", null, UserType.Admin));

            //create flag to help with errors
            String errorFlag = "Start";

            //create an identity result
            IdentityResult result = new IdentityResult();

            //call the method to seed each user
            try
            {
                foreach (AddUserModel aum in AllUsers)
                {
                    errorFlag = aum.User.Email!;
                    result = await Utilities.AddUser.AddUserWithRoleAsync(aum, userManager, context);
                }
            }
            catch (Exception ex)
            {
                throw new Exception("There was a problem adding the user with email: " + errorFlag, ex);
            }

            return result;
        }

        // Builds one AddUserModel from the spreadsheet values so the list above stays short and readable
        private static AddUserModel NewUser(string email, string password, string firstName, string? middleInitial,
            string lastName, string street, string city, string state, string zip, string phone,
            DateTime? birthday, UserType userType)
        {
            return new AddUserModel()
            {
                User = new AppUser()
                {
                    //fields that come from the IdentityUser base class (email is also the username)
                    UserName = email,
                    Email = email,
                    PhoneNumber = phone,

                    //fields we added to AppUser
                    FirstName = firstName,
                    MiddleInitial = middleInitial,
                    LastName = lastName,
                    Street = street,
                    City = city,
                    State = state,
                    ZipCode = zip,
                    Birthday = birthday,
                    UserType = userType,
                    IsActive = true     // every user in the supplied data is active
                },
                Password = password,
                RoleName = userType.ToString()   // "Customer", "Employee", or "Admin" (matches the roles we seeded)
            };
        }
    }
}

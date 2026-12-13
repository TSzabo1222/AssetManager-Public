using AssetManager.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AssetManager.Api.Data
{
    public static class DbSeeder
    {
        public static async Task SeedAdminAsync(AppDbContext context, IConfiguration configuration)
        {
            var email = configuration["Seed:AdminEmail"];
            var password = configuration["Seed:AdminPassword"];

            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
                return;

            if (await context.Users.AnyAsync(u => u.Email == email))
                return;

            context.Users.Add(new User
            {
                FullName = configuration["Seed:AdminName"] ?? "Administrator",
                Email = email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
                Role = UserRole.Admin
            });

            await context.SaveChangesAsync();
        }

        /// <summary>
        /// Fills an empty database with a small set of demo data: 7 employees, 7 assets
        /// (with assignment history), 7 inventory items and a few activity log entries.
        /// Does nothing if any of the employee / asset / inventory tables already contains data.
        /// </summary>
        public static async Task SeedDemoDataAsync(AppDbContext context)
        {
            if (await context.Employees.AnyAsync()
                || await context.Assets.AnyAsync()
                || await context.InventoryItems.AnyAsync())
                return;

            // ---- Employees -------------------------------------------------------------
            static Employee Emp(string name, string email, string department, string position, DateTime hired) => new()
            {
                FullName = name,
                Email = email,
                Department = department,
                Position = position,
                HireDate = hired
            };

            var anna = Emp("Anna Carter", "anna.carter@example.com", "IT", "Support Engineer", new DateTime(2021, 3, 1));
            var peter = Emp("Peter Nolan", "peter.nolan@example.com", "IT", "Systems Administrator", new DateTime(2019, 9, 15));
            var eszter = Emp("Esther Blake", "esther.blake@example.com", "Finance", "Financial Analyst", new DateTime(2022, 1, 10));
            var gabor = Emp("Gabriel Moore", "gabriel.moore@example.com", "Sales", "Account Manager", new DateTime(2020, 6, 1));
            var bence = Emp("Ben Walker", "ben.walker@example.com", "Engineering", "Backend Developer", new DateTime(2023, 2, 20));
            var dora = Emp("Dora Hughes", "dora.hughes@example.com", "Engineering", "Frontend Developer", new DateTime(2023, 8, 14));
            var marton = Emp("Martin Shaw", "martin.shaw@example.com", "Marketing", "Content Designer", new DateTime(2022, 5, 9));

            context.Employees.AddRange(anna, peter, eszter, gabor, bence, dora, marton);

            // ---- Assets ----------------------------------------------------------------
            var histories = new List<AssignmentHistory>();

            Asset Item(string name, string type, string serial, DateTime purchased,
                       AssetStatus status = AssetStatus.InStock, Employee? owner = null)
            {
                var asset = new Asset
                {
                    Name = name,
                    Type = type,
                    SerialNumber = serial,
                    PurchaseDate = purchased,
                    Status = owner != null ? AssetStatus.Assigned : status,
                    AssignedToEmployee = owner
                };

                if (owner != null)
                {
                    // Every currently assigned asset has exactly one open history entry.
                    histories.Add(new AssignmentHistory
                    {
                        Asset = asset,
                        Employee = owner,
                        AssignedDate = purchased.AddDays(14)
                    });
                }

                return asset;
            }

            void Past(Asset asset, Employee employee, DateTime from, DateTime to) =>
                histories.Add(new AssignmentHistory
                {
                    Asset = asset,
                    Employee = employee,
                    AssignedDate = from,
                    ReturnedDate = to
                });

            var dell = Item("Dell Latitude 5440", "Laptop", "DL-5440-A1B2C3", new DateTime(2024, 2, 12), owner: bence);
            var thinkpad = Item("Lenovo ThinkPad T14 Gen 3", "Laptop", "LN-T14-48291", new DateTime(2023, 3, 20), owner: peter);
            var macbook = Item("Apple MacBook Pro 14-inch (M3)", "Laptop", "MBP-14-M3-5521", new DateTime(2024, 1, 18), owner: marton);
            var monitor = Item("Dell UltraSharp U2723QE 27\u2033", "Monitor", "DU-2723-100451", new DateTime(2023, 5, 15), owner: dora);
            var iphone = Item("Apple iPhone 14", "Phone", "IP14-F2LX93K7", new DateTime(2023, 1, 24));
            var galaxy = Item("Samsung Galaxy A54", "Phone", "SG-A54-H3PL62V8", new DateTime(2023, 7, 19), AssetStatus.Repair);
            var elitebook = Item("HP EliteBook 840 G7", "Laptop", "HP-840G7-90142", new DateTime(2020, 10, 2), AssetStatus.Retired);

            context.Assets.AddRange(dell, thinkpad, macbook, monitor, iphone, galaxy, elitebook);

            // Earlier, already returned assignments
            Past(iphone, gabor, new DateTime(2023, 2, 6), new DateTime(2025, 6, 6));
            Past(galaxy, anna, new DateTime(2023, 8, 1), new DateTime(2025, 2, 20));
            Past(elitebook, eszter, new DateTime(2020, 10, 12), new DateTime(2023, 1, 30));

            context.AssignmentHistories.AddRange(histories);

            // ---- Inventory -------------------------------------------------------------
            static InventoryItem Stock(string name, string sku, int qty, string category, string location) => new()
            {
                Name = name,
                Sku = sku,
                Quantity = qty,
                Category = category,
                Location = location
            };

            context.InventoryItems.AddRange(
                Stock("USB-C Docking Station", "DOCK-USBC-01", 14, "Peripherals", "Warehouse A / Shelf 2"),
                Stock("Logitech MX Master 3S Mouse", "MS-MX3S-01", 25, "Peripherals", "Warehouse A / Shelf 3"),
                Stock("HDMI Cable 2 m", "CAB-HDMI-2M", 48, "Cables", "Warehouse B / Bin 7"),
                Stock("Laptop Charger 65 W USB-C", "PWR-65W-USBC", 9, "Power", "Warehouse A / Shelf 1"),
                Stock("Laptop Backpack 15.6\u2033", "ACC-BAG-156", 18, "Accessories", "Office Storage / Cabinet 1"),
                Stock("Printer Toner HP 26A Black", "TON-HP26A-BK", 5, "Consumables", "Office Storage / Cabinet 3"),
                Stock("USB Flash Drive 64 GB", "USB-FD-64", 0, "Storage", "Warehouse A / Shelf 6")
            );

            // ---- Activity log ----------------------------------------------------------
            var now = DateTime.UtcNow;
            ActivityLog Log(string action, string entityType, string entityName, double hoursAgo) => new()
            {
                UserName = "Administrator",
                Action = action,
                EntityType = entityType,
                EntityName = entityName,
                Timestamp = now.AddHours(-hoursAgo)
            };

            context.ActivityLogs.AddRange(
                Log("created", "Employee", marton.FullName, 120),
                Log("created", "Asset", macbook.Name, 118),
                Log("assigned", "Asset", $"{macbook.Name} to {marton.FullName}", 117),
                Log("returned", "Asset", iphone.Name, 48),
                Log("updated", "Asset", galaxy.Name, 30),
                Log("updated", "Inventory item", "Printer Toner HP 26A Black (-3)", 6)
            );

            await context.SaveChangesAsync();
        }
    }
}

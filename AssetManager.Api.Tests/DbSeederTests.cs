using AssetManager.Api.Data;
using AssetManager.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace AssetManager.Api.Tests
{
    public class DbSeederTests
    {
        [Fact]
        public async Task SeedDemoData_FillsEmptyDatabase()
        {
            using var context = TestHelpers.CreateContext();

            await DbSeeder.SeedDemoDataAsync(context);

            Assert.Equal(7, await context.Employees.CountAsync());
            Assert.Equal(7, await context.Assets.CountAsync());
            Assert.Equal(7, await context.InventoryItems.CountAsync());
            Assert.True(await context.ActivityLogs.AnyAsync());
        }

        [Fact]
        public async Task SeedDemoData_KeepsAssignmentsConsistent()
        {
            using var context = TestHelpers.CreateContext();

            await DbSeeder.SeedDemoDataAsync(context);

            var assigned = await context.Assets.Where(a => a.Status == AssetStatus.Assigned).ToListAsync();
            Assert.NotEmpty(assigned);

            foreach (var asset in assigned)
            {
                Assert.NotNull(asset.AssignedToEmployeeId);

                var open = await context.AssignmentHistories
                    .Where(h => h.AssetId == asset.Id && h.ReturnedDate == null)
                    .ToListAsync();

                Assert.Single(open);
                Assert.Equal(asset.AssignedToEmployeeId, open[0].EmployeeId);
            }

            // Assets that are not assigned must not point to an employee or have an open history entry.
            var notAssigned = await context.Assets.Where(a => a.Status != AssetStatus.Assigned).ToListAsync();
            foreach (var asset in notAssigned)
            {
                Assert.Null(asset.AssignedToEmployeeId);
                Assert.False(await context.AssignmentHistories.AnyAsync(h => h.AssetId == asset.Id && h.ReturnedDate == null));
            }
        }

        [Fact]
        public async Task SeedDemoData_UsesUniqueSerialNumbers()
        {
            using var context = TestHelpers.CreateContext();

            await DbSeeder.SeedDemoDataAsync(context);

            var serials = await context.Assets.Select(a => a.SerialNumber).ToListAsync();
            Assert.Equal(serials.Count, serials.Distinct().Count());
        }

        [Fact]
        public async Task SeedDemoData_RunTwice_DoesNotDuplicate()
        {
            using var context = TestHelpers.CreateContext();

            await DbSeeder.SeedDemoDataAsync(context);
            var assets = await context.Assets.CountAsync();

            await DbSeeder.SeedDemoDataAsync(context);

            Assert.Equal(assets, await context.Assets.CountAsync());
        }

        [Fact]
        public async Task SeedDemoData_SkipsWhenDataAlreadyExists()
        {
            using var context = TestHelpers.CreateContext();
            await TestHelpers.AddAssetAsync(context, "SN-EXISTING");

            await DbSeeder.SeedDemoDataAsync(context);

            Assert.Equal(1, await context.Assets.CountAsync());
            Assert.Equal(0, await context.Employees.CountAsync());
        }
    }
}

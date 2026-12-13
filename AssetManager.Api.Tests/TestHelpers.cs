using AssetManager.Api.Controllers;
using AssetManager.Api.Data;
using AssetManager.Api.Models;
using AssetManager.Api.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AssetManager.Api.Tests
{
    internal static class TestHelpers
    {
        public static AppDbContext CreateContext()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            return new AppDbContext(options);
        }

        public static AssetsController CreateAssetsController(AppDbContext context)
        {
            return new AssetsController(context, new ActivityLogger(context))
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
            };
        }

        public static InventoryController CreateInventoryController(AppDbContext context)
        {
            return new InventoryController(context, new ActivityLogger(context))
            {
                ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
            };
        }

        public static async Task<Asset> AddAssetAsync(AppDbContext context, string serial = "SN-001")
        {
            var asset = new Asset
            {
                Name = "Dell Latitude 5420",
                Type = "Laptop",
                SerialNumber = serial,
                PurchaseDate = new DateTime(2024, 1, 15)
            };

            context.Assets.Add(asset);
            await context.SaveChangesAsync();
            return asset;
        }

        public static async Task<Employee> AddEmployeeAsync(AppDbContext context)
        {
            var employee = new Employee
            {
                FullName = "Anna Carter",
                Email = "anna@example.com",
                Department = "IT",
                Position = "Support",
                HireDate = new DateTime(2023, 5, 1)
            };

            context.Employees.Add(employee);
            await context.SaveChangesAsync();
            return employee;
        }
    }
}

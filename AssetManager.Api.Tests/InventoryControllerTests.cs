using AssetManager.Api.Data;
using AssetManager.Api.DTOs;
using AssetManager.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AssetManager.Api.Tests
{
    public class InventoryControllerTests
    {
        private static async Task<InventoryItem> AddItemAsync(AppDbContext context, int quantity)
        {
            var item = new InventoryItem
            {
                Name = "USB mouse",
                Sku = "MS-001",
                Quantity = quantity,
                Category = "Peripherals",
                Location = "Shelf A"
            };

            context.InventoryItems.Add(item);
            await context.SaveChangesAsync();
            return item;
        }

        [Fact]
        public async Task AdjustQuantity_PositiveAmount_IncreasesStock()
        {
            using var context = TestHelpers.CreateContext();
            var item = await AddItemAsync(context, 5);
            var controller = TestHelpers.CreateInventoryController(context);

            var result = await controller.AdjustQuantity(item.Id, new AdjustRequest { Amount = 3 });

            Assert.IsType<OkObjectResult>(result);
            Assert.Equal(8, (await context.InventoryItems.SingleAsync()).Quantity);
        }

        [Fact]
        public async Task AdjustQuantity_MoreThanInStock_ReturnsBadRequestAndKeepsStock()
        {
            using var context = TestHelpers.CreateContext();
            var item = await AddItemAsync(context, 2);
            var controller = TestHelpers.CreateInventoryController(context);

            var result = await controller.AdjustQuantity(item.Id, new AdjustRequest { Amount = -5 });

            Assert.IsType<BadRequestObjectResult>(result);
            Assert.Equal(2, (await context.InventoryItems.SingleAsync()).Quantity);
        }

        [Fact]
        public async Task AdjustQuantity_UnknownItem_ReturnsNotFound()
        {
            using var context = TestHelpers.CreateContext();
            var controller = TestHelpers.CreateInventoryController(context);

            var result = await controller.AdjustQuantity(42, new AdjustRequest { Amount = 1 });

            Assert.IsType<NotFoundResult>(result);
        }
    }
}

using AssetManager.Api.DTOs;
using AssetManager.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AssetManager.Api.Tests
{
    public class AssetsControllerTests
    {
        [Fact]
        public async Task Create_SetsStatusToInStock_AndLogsActivity()
        {
            using var context = TestHelpers.CreateContext();
            var controller = TestHelpers.CreateAssetsController(context);

            var result = await controller.Create(new AssetRequest
            {
                Name = "Dell Latitude 5420",
                Type = "Laptop",
                SerialNumber = "SN-100",
                PurchaseDate = new DateTime(2024, 3, 1)
            });

            Assert.IsType<CreatedAtActionResult>(result.Result);
            var saved = await context.Assets.SingleAsync();
            Assert.Equal(AssetStatus.InStock, saved.Status);
            Assert.Equal(1, await context.ActivityLogs.CountAsync());
        }

        [Fact]
        public async Task Create_WithDuplicateSerialNumber_ReturnsConflict()
        {
            using var context = TestHelpers.CreateContext();
            await TestHelpers.AddAssetAsync(context, "SN-DUP");
            var controller = TestHelpers.CreateAssetsController(context);

            var result = await controller.Create(new AssetRequest
            {
                Name = "Another laptop",
                Type = "Laptop",
                SerialNumber = "SN-DUP"
            });

            Assert.IsType<ConflictObjectResult>(result.Result);
            Assert.Equal(1, await context.Assets.CountAsync());
        }

        [Fact]
        public async Task Assign_AvailableAsset_MarksAssignedAndCreatesHistory()
        {
            using var context = TestHelpers.CreateContext();
            var asset = await TestHelpers.AddAssetAsync(context);
            var employee = await TestHelpers.AddEmployeeAsync(context);
            var controller = TestHelpers.CreateAssetsController(context);

            var result = await controller.Assign(asset.Id, new AssignRequest { EmployeeId = employee.Id });

            Assert.IsType<OkObjectResult>(result);
            var saved = await context.Assets.SingleAsync();
            Assert.Equal(AssetStatus.Assigned, saved.Status);
            Assert.Equal(employee.Id, saved.AssignedToEmployeeId);

            var history = await context.AssignmentHistories.SingleAsync();
            Assert.Equal(asset.Id, history.AssetId);
            Assert.Equal(employee.Id, history.EmployeeId);
            Assert.Null(history.ReturnedDate);
        }

        [Fact]
        public async Task Assign_AlreadyAssignedAsset_ReturnsBadRequest()
        {
            using var context = TestHelpers.CreateContext();
            var asset = await TestHelpers.AddAssetAsync(context);
            var employee = await TestHelpers.AddEmployeeAsync(context);
            var controller = TestHelpers.CreateAssetsController(context);

            await controller.Assign(asset.Id, new AssignRequest { EmployeeId = employee.Id });
            var second = await controller.Assign(asset.Id, new AssignRequest { EmployeeId = employee.Id });

            Assert.IsType<BadRequestObjectResult>(second);
            Assert.Equal(1, await context.AssignmentHistories.CountAsync());
        }

        [Fact]
        public async Task Assign_UnknownEmployee_ReturnsNotFound()
        {
            using var context = TestHelpers.CreateContext();
            var asset = await TestHelpers.AddAssetAsync(context);
            var controller = TestHelpers.CreateAssetsController(context);

            var result = await controller.Assign(asset.Id, new AssignRequest { EmployeeId = 999 });

            Assert.IsType<NotFoundObjectResult>(result);
            Assert.Equal(AssetStatus.InStock, (await context.Assets.SingleAsync()).Status);
        }

        [Fact]
        public async Task Return_AssignedAsset_ClosesHistoryAndFreesAsset()
        {
            using var context = TestHelpers.CreateContext();
            var asset = await TestHelpers.AddAssetAsync(context);
            var employee = await TestHelpers.AddEmployeeAsync(context);
            var controller = TestHelpers.CreateAssetsController(context);

            await controller.Assign(asset.Id, new AssignRequest { EmployeeId = employee.Id });
            var result = await controller.Return(asset.Id);

            Assert.IsType<OkObjectResult>(result);
            var saved = await context.Assets.SingleAsync();
            Assert.Equal(AssetStatus.InStock, saved.Status);
            Assert.Null(saved.AssignedToEmployeeId);
            Assert.NotNull((await context.AssignmentHistories.SingleAsync()).ReturnedDate);
        }

        [Fact]
        public async Task Return_AssetThatIsNotAssigned_ReturnsBadRequest()
        {
            using var context = TestHelpers.CreateContext();
            var asset = await TestHelpers.AddAssetAsync(context);
            var controller = TestHelpers.CreateAssetsController(context);

            var result = await controller.Return(asset.Id);

            Assert.IsType<BadRequestObjectResult>(result);
        }

        [Fact]
        public async Task Delete_AssetWithAssignmentHistory_ReturnsConflict()
        {
            using var context = TestHelpers.CreateContext();
            var asset = await TestHelpers.AddAssetAsync(context);
            var employee = await TestHelpers.AddEmployeeAsync(context);
            var controller = TestHelpers.CreateAssetsController(context);

            await controller.Assign(asset.Id, new AssignRequest { EmployeeId = employee.Id });
            await controller.Return(asset.Id);
            var result = await controller.Delete(asset.Id);

            Assert.IsType<ConflictObjectResult>(result);
            Assert.Equal(1, await context.Assets.CountAsync());
        }
    }
}

using Inventory.Api.Controllers;
using Inventory.Api.Dtos;
using Inventory.Api.Repositories;
using Inventory.Api.Repositories.Interfaces;
using Inventory.Api.Services;
using Inventory.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace Inventory.Tests;

public sealed class HealthTests
{
    [Theory]
    [InlineData(true, 200)]
    [InlineData(false, 503)]
    public async Task ReportsDatabaseAvailability(bool available, int expectedStatus)
    {
        var controller = new HealthController(new HealthService(new Repository(available)));
        var response = await controller.Get(CancellationToken.None);
        var result = Assert.IsType<ObjectResult>(response.Result);
        Assert.Equal(expectedStatus, result.StatusCode);
        Assert.Equal(new HealthResponse(available), result.Value);
    }

    private sealed class Repository(bool available) : IHealthRepository
    {
        public Task<bool> CanConnectAsync(CancellationToken cancellationToken) =>
            Task.FromResult(available);
    }
}

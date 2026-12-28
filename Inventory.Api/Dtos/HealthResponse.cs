namespace Inventory.Api.Dtos;

/// <summary>Readiness result for the current request.</summary>
/// <param name="DatabaseConnected">True when SQL Server accepted a connection.</param>
public sealed record HealthResponse(bool DatabaseConnected);

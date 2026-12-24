using System.ComponentModel.DataAnnotations;

namespace Inventory.Api.Dtos;

/// <summary>Creates or updates a supplier record.</summary>
public sealed record SupplierInput(
    [Required, MinLength(1), MaxLength(100)] string Name,
    [Required, MinLength(1), MaxLength(100)] string ContactName,
    [Required, EmailAddress, MaxLength(256)] string ContactEmail,
    [Range(0, 365)] int LeadTimeDays);

/// <summary>Adds an effective-dated price entry for a supplier and product.</summary>
public sealed record SupplierPriceInput(
    Guid ProductId,
    [Range(0, 999999999.99)] decimal UnitPrice,
    DateOnly EffectiveFrom,
    DateOnly? EffectiveTo);

/// <summary>Delivery scorecard summary. Score is null when no delivery data exists.</summary>
public sealed record SupplierScorecard(
    Guid SupplierId,
    int TotalDeliveries,
    decimal? OnTimePercent,
    decimal? CompleteQuantityPercent,
    decimal? OverallScore);

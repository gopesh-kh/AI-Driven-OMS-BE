using System.ComponentModel.DataAnnotations;

namespace Inventory.Api.Dtos;

/// <summary>Order operations selected by the endpoint, never by an untrusted action string.</summary>
public enum OrderAction
{
    /// <summary>Confirm stock picked.</summary>
    Pick,
    /// <summary>Confirm picked stock packed.</summary>
    Pack,
    /// <summary>Record damaged returns without increasing stock.</summary>
    WriteOff,
    /// <summary>Reserve available stock for a backorder.</summary>
    Allocate,
    /// <summary>Release the remaining reservation.</summary>
    Cancel,
    /// <summary>Ship a specified quantity.</summary>
    Dispatch,
    /// <summary>Restock shipped units.</summary>
    Return,
    /// <summary>Ship the remaining reservation.</summary>
    Ship
}

/// <summary>Positive unit count and unique movement reference.</summary>
public sealed record OrderMovement([Range(1, int.MaxValue)] int Quantity, Guid Reference);

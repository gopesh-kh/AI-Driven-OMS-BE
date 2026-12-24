using Inventory.Api.Helpers;
using Inventory.Api.Services;

namespace Inventory.Tests;

public sealed class RuleEngineTests
{
    [Theory]
    [InlineData(99.99, 100, false)]
    [InlineData(100, 100, false)]
    [InlineData(100.01, 100, true)]
    public void EvaluatesBelowEqualAndAboveThreshold(
        decimal value,
        decimal threshold,
        bool expectedRequiresApproval)
    {
        Assert.Equal(expectedRequiresApproval, RuleService.ExceedsThreshold(value, threshold));
    }

    [Theory]
    [InlineData("UnknownRule")]
    [InlineData("stockthreshold")]
    public void RejectsInvalidRuleKind(string kind)
    {
        Assert.Throws<WorkflowError>(() => RuleService.ParseKind(kind));
    }
}

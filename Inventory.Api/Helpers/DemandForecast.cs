using Inventory.Api.Dtos;

namespace Inventory.Api.Helpers;

internal static class DemandForecast
{
    // Dampen short-term spikes and limit the seasonal adjustment to 25% in either direction.
    private static decimal Estimate(long current, long previous, long seasonal, long baseline)
    {
        if (previous == 0 || current == 0) return current;
        var trend = Math.Clamp((current - previous) / 2m, -current / 2m, current / 2m);
        var adjustment = baseline > 0 && seasonal > 0 ? Math.Clamp(seasonal / (decimal)baseline, .75m, 1.25m) : 1m;
        return (current + trend) * adjustment;
    }

    internal static decimal Units(DemandHistory row, int days) =>
        decimal.Round(Estimate(row.Recent, row.Previous, row.YearAgo, row.PriorSeason) * days / 28m, 2);

    // The recent period is held out. Its observations never enter the prediction.
    internal static decimal? AbsoluteError(DemandHistory row) =>
        row.Older == 0 || row.Previous == 0 ? null :
            Math.Abs(Estimate(row.Previous, row.Older, row.PriorSeason, row.BeforePriorSeason) - row.Recent);
}

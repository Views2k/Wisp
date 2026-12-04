using System.Globalization;
using Wisp.Core;
using Wisp.Core.Tunes;

namespace Wisp.App.Tunes;

public sealed record TuneCategoryOption(TuneCategory Category, string Label);
public sealed record TuneSortOption(TuneSort Sort, string Label);
public enum TuneSort { Newest, Oldest, NameAscending, NameDescending }
public enum TuneWorkspace { Current, Saved, Compare }

public sealed record TuneDisplayRow(string Label, string Value, string Range, string OtherValue,
    string Difference, bool Changed, bool HasRange, double RangePosition)
{
    public bool IsPerformance { get; init; }
}

internal static class TunePresentation
{
    // The benchmarks are the game's (60 and 100 mph); their distances and the top speed follow the
    // speed unit chosen in Wisp.
    internal static IEnumerable<TuneDisplayRow> PerformanceRows(TunePerformance? a, TunePerformance? b, bool comparison,
        SpeedUnit unit = SpeedUnit.MilesPerHour)
    {
        var metric = unit == SpeedUnit.KilometersPerHour;
        var (distanceFactor, distanceUnit) = metric ? (1d, " m") : (1 / 0.3048, " ft");
        var (speedFactor, speedUnit) = metric ? (3.6, " km/h") : (1 / 0.44704, " mph");
        yield return PerformanceRow("Braking · 60–0 mph", a?.Braking60MphMetres, b?.Braking60MphMetres, distanceFactor, 1, distanceUnit, comparison);
        yield return PerformanceRow("Braking · 100–0 mph", a?.Braking100MphMetres, b?.Braking100MphMetres, distanceFactor, 1, distanceUnit, comparison);
        yield return PerformanceRow("Lateral G · 60 mph", a?.LateralG60Mph, b?.LateralG60Mph, 1, 2, " g", comparison);
        yield return PerformanceRow("Lateral G · 120 mph", a?.LateralG120Mph, b?.LateralG120Mph, 1, 2, " g", comparison);
        yield return PerformanceRow("Acceleration · 0–60 mph", a?.Acceleration60MphSeconds, b?.Acceleration60MphSeconds, 1, 3, " s", comparison);
        yield return PerformanceRow("Acceleration · 0–100 mph", a?.Acceleration100MphSeconds, b?.Acceleration100MphSeconds, 1, 3, " s", comparison);
        yield return PerformanceRow("Top speed", a?.TopSpeedMetresPerSecond, b?.TopSpeedMetresPerSecond, speedFactor, 1, speedUnit, comparison);
        yield return PerformanceRow("Mechanical balance", a?.MechanicalBalance, b?.MechanicalBalance, 1, 2, "", comparison);
        yield return PerformanceRow("Aero balance", a?.AeroBalance, b?.AeroBalance, 1, 2, "", comparison);
        yield return PerformanceRow("Aero efficiency", a?.AeroEfficiency, b?.AeroEfficiency, 1, 3, "", comparison);
    }

    private static TuneDisplayRow PerformanceRow(string label, float? a, float? b, double factor, int decimals, string unit, bool comparison)
    {
        string Format(float? value) => value is { } number
            ? Math.Round(number * factor, decimals, MidpointRounding.AwayFromZero).ToString($"F{decimals}", CultureInfo.CurrentCulture) + unit : "—";
        var delta = a is { } first && b is { } second ? Math.Round((second - (double)first) * factor, decimals) : (double?)null;
        var format = "0." + new string('0', decimals);
        var difference = comparison && delta is { } change
            ? change.ToString($"+{format};-{format};{format}", CultureInfo.CurrentCulture) + unit : "";
        return new(label, Format(a), "", comparison ? Format(b) : "", difference,
            comparison && a is not null && b is not null && delta != 0, false, 0)
        { IsPerformance = true };
    }

    internal static string Car(TuneSnapshot snapshot) => snapshot.CarName ?? $"Car {snapshot.Identity.CarOrdinal}";

    internal static string DefaultName(TuneSnapshot snapshot)
    {
        var name = snapshot.CarName ?? $"Car {snapshot.Identity.CarOrdinal} · {snapshot.CapturedAtUtc.ToLocalTime():MMM d HH:mm}";
        return name.Length <= TuneStore.MaximumNameLength ? name : name[..(TuneStore.MaximumNameLength - 1)] + "…";
    }

    internal static string CaptureStatus(TuneSnapshot snapshot)
    {
        if (snapshot.Fields.Any(field => field.Status == TuneFieldStatus.UnsupportedUnit))
            return "Tune reading needs imperial game units; Forza is set to another unit system. Set Forza's units to imperial, then refresh.";
        if (snapshot.Fields.Any(field => field.Status == TuneFieldStatus.UnsupportedConversion))
            return "Some tune values use a conversion that is still being added. Saving is available once every value reads.";
        var unmapped = snapshot.Fields
            .Where(field => field is { Status: TuneFieldStatus.Available, Unit: TuneUnit.GameDefined, UnitId: not null })
            .Select(field => field.UnitId!.Value).Distinct().Order().ToArray();
        if (unmapped.Length != 0)
            return snapshot.IsComplete
                ? $"Tune read. Forza reports unit IDs this build does not name yet ({string.Join(", ", unmapped)}); the values use the game's own conversion and only the unit label is missing."
                : "Some tune values could not be read. Refresh to try again; saving is available when all values are read.";
        return snapshot.IsComplete ? "Tune read. Save a copy to keep it in Wisp."
            : "Some tune values could not be read. Refresh to try again; saving is available when all values are read.";
    }

    internal static string Category(TuneCategory category) => category == TuneCategory.AntirollBars ? "Antiroll Bars" : category.ToString();

    internal static string Label(TuneFieldId id) => id switch
    {
        TuneFieldId.FrontTirePressure => "Front pressure",
        TuneFieldId.RearTirePressure => "Rear pressure",
        TuneFieldId.FinalDrive => "Final drive",
        >= TuneFieldId.Gear1 and <= TuneFieldId.Gear10 => $"Gear {(int)id - (int)TuneFieldId.Gear1 + 1}",
        TuneFieldId.FrontCamber => "Front camber",
        TuneFieldId.RearCamber => "Rear camber",
        TuneFieldId.FrontToe => "Front toe",
        TuneFieldId.RearToe => "Rear toe",
        TuneFieldId.FrontCaster => "Front caster angle",
        TuneFieldId.FrontAntiroll => "Front",
        TuneFieldId.RearAntiroll => "Rear",
        TuneFieldId.FrontSprings => "Front spring rate",
        TuneFieldId.RearSprings => "Rear spring rate",
        TuneFieldId.FrontRideHeight => "Front ride height",
        TuneFieldId.RearRideHeight => "Rear ride height",
        TuneFieldId.FrontRebound => "Front rebound",
        TuneFieldId.RearRebound => "Rear rebound",
        TuneFieldId.FrontBump => "Front bump",
        TuneFieldId.RearBump => "Rear bump",
        TuneFieldId.FrontDownforce => "Front downforce",
        TuneFieldId.RearDownforce => "Rear downforce",
        TuneFieldId.BrakeBalance => "Balance",
        TuneFieldId.BrakePressure => "Pressure",
        TuneFieldId.FrontDiffAcceleration => "Front acceleration",
        TuneFieldId.FrontDiffDeceleration => "Front deceleration",
        TuneFieldId.RearDiffAcceleration => "Rear acceleration",
        TuneFieldId.RearDiffDeceleration => "Rear deceleration",
        TuneFieldId.CenterDiffBalance => "Center balance (% rear)",
        _ => id.ToString()
    };

    internal static string Value(TuneField? field) => field?.Status switch
    {
        TuneFieldStatus.Available => $"{field.DisplayText ?? field.DisplayValue?.ToString($"F{field.DisplayDecimals}", CultureInfo.CurrentCulture)}{Unit(field.Unit)}",
        TuneFieldStatus.NotApplicable => "Not applicable",
        TuneFieldStatus.NotAdjustable => "Not adjustable",
        TuneFieldStatus.UnsupportedUnit => "Imperial units required",
        TuneFieldStatus.UnsupportedConversion => "Unsupported conversion",
        TuneFieldStatus.UnresolvedPartLevel => "Part setting not read",
        TuneFieldStatus.UnresolvedDefault => "Default not read",
        _ => "Unavailable"
    };

    private static string Unit(TuneUnit? unit) => unit switch
    {
        TuneUnit.Percent => "%",
        TuneUnit.Psi => " psi",
        TuneUnit.Degrees => "°",
        TuneUnit.PoundsPerInch => " lb/in",
        TuneUnit.Inches => " in",
        TuneUnit.Pounds => " lb",
        _ => ""
    };

    internal static TuneDisplayRow Row(TuneField? field, TuneField? other, TuneFieldId id, bool comparison, double? displayDelta = null, bool rawEqual = false)
    {
        var hasRange = !comparison && field is { Status: TuneFieldStatus.Available, Minimum: { } min, Maximum: { } max, RangeValue: { } value } && max > min;
        var range = hasRange ? $"{field!.Minimum!.Value:0.##} – {field.Maximum!.Value:0.##}" : "";
        // The source range is not necessarily in the player's display units. Only the
        // marker uses it; labels stay qualitative until endpoint conversion is verified.
        if (hasRange) range = "Low                              High";
        var position = hasRange ? Math.Clamp((field!.RangeValue!.Value - field.Minimum!.Value) / (field.Maximum!.Value - field.Minimum!.Value) * 100, 0, 100) : 0;
        var comparable = comparison && displayDelta is not null && field is { Status: TuneFieldStatus.Available } && other is { Status: TuneFieldStatus.Available };
        var changed = comparison && !rawEqual;
        var difference = "";
        if (comparable)
        {
            var delta = displayDelta!.Value;
            var decimals = Math.Max(field!.DisplayDecimals, other!.DisplayDecimals);
            var decimalFormat = decimals == 0 ? "0" : $"0.{new string('0', decimals)}";
            if (Math.Round(delta, decimals) != 0) difference = $"{delta.ToString($"+{decimalFormat};-{decimalFormat};0", CultureInfo.CurrentCulture)}{Unit(field.Unit)}";
            else if (!rawEqual) difference = delta == 0 ? "Raw setting differs" : "Below display precision";
        }
        return new(Label(id), Value(field), range, comparison ? Value(other) : "", difference, changed, hasRange, position);
    }
}

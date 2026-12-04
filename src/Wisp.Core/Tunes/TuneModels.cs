using System.Collections.Immutable;
using System.Text.Json.Serialization;

namespace Wisp.Core.Tunes;

public enum TuneCategory { Tires, Gearing, Alignment, AntirollBars, Springs, Damping, Aero, Brake, Differential, Performance }
public enum TuneDrivetrain { FrontWheelDrive, RearWheelDrive, AllWheelDrive }
public enum TuneQuantity { Number, Percentage, Pressure, Angle, SpringRate, RideHeight, Downforce }
// The original imperial values keep their positions. Metric units are appended so
// existing saved tunes and comparisons keep deserializing unchanged. GameDefined marks a
// scale unit the game named with an ID this build does not map yet: the value still reads
// through the game's own conversion factor, only the unit label is unknown.
public enum TuneUnit
{
    None, Percent, Psi, Degrees, PoundsPerInch, Inches, Pounds,
    Bar, KiloPascal, KilogramsPerMillimeter, NewtonsPerMillimeter, Centimeters, Millimeters, KilogramsForce,
    GameDefined
}
public enum TuneFieldStatus
{
    Available, NotApplicable, NotAdjustable, UnresolvedPartLevel, UnresolvedDefault,
    UnsupportedConversion, UnsupportedUnit
}
public enum TuneFieldId
{
    FrontTirePressure, RearTirePressure, FinalDrive,
    Gear1, Gear2, Gear3, Gear4, Gear5, Gear6, Gear7, Gear8, Gear9, Gear10,
    FrontCamber, RearCamber, FrontToe, RearToe, FrontCaster,
    FrontAntiroll, RearAntiroll, FrontSprings, RearSprings, FrontRideHeight, RearRideHeight,
    FrontRebound, RearRebound, FrontBump, RearBump, FrontDownforce, RearDownforce,
    BrakeBalance, BrakePressure, FrontDiffAcceleration, FrontDiffDeceleration,
    RearDiffAcceleration, RearDiffDeceleration, CenterDiffBalance
}
public enum TunePartId
{
    Engine, Drivetrain, CarBody, Motor, Brakes, SpringDamper, FrontAntiroll, RearAntiroll,
    RearAero, Transmission, Differential, FrontAero
}

public sealed record TuneIdentity(string GameVersion, string? ExecutableSha256, string ReaderVersion,
    int CarOrdinal, TuneDrivetrain Drivetrain, int ForwardGearCount)
{
    public TuneVerification? Verification { get; init; }
}
public sealed record TunePart(TunePartId Kind, int InstalledId, int? Level);
public readonly record struct TuneRange(float Minimum, float Maximum);
public sealed record TuneConversion(int UnitId, double Factor, bool HasCallback);
public sealed record TuneGlobalBounds(TuneRange FinalDrive, TuneRange GearRatio, TuneRange TirePressure,
    TuneRange CamberDegrees, TuneRange ToeDegrees, TuneRange CasterDegrees);
public sealed record TuneFormatConstants(float DegreesToRadians, double PositiveHalf,
    double NegativeHalf, double OneTenth, double Ten);

public sealed record TuneField(TuneFieldId Id, TuneCategory Category, TuneQuantity Quantity,
    TuneFieldStatus Status, uint NormalizedBits, bool? Adjustable,
    float? Minimum, float? Maximum, float? RangeValue, int? UnitId,
    TuneUnit? Unit, double? ConversionFactor, double? DisplayValue,
    int DisplayDecimals, string? DisplayText);

public sealed record TuneSnapshot(Guid Id, DateTimeOffset CapturedAtUtc, TuneIdentity Identity,
    int UnitPreference, ImmutableArray<TunePart> Parts, ImmutableArray<TuneField> Fields)
{
    public const int SchemaVersion = 1;
    public string? CarName { get; init; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TunePerformance? Performance { get; init; }
    public bool IsComplete => !Parts.IsDefaultOrEmpty && Parts.All(part => part?.Level is not null) &&
        !Fields.IsDefault && TuneDecoder.TryGetDefinitions(Identity?.ReaderVersion, out var definitions) &&
        Fields.Length == definitions.Length && Fields.All(entry => entry is not null && entry.Status is
        TuneFieldStatus.Available or TuneFieldStatus.NotApplicable or TuneFieldStatus.NotAdjustable);
}

// The native reader supplies only stable, bounded observations. No process pointers are persisted.
public sealed record TuneDecodeInput
{
    public required DateTimeOffset CapturedAtUtc { get; init; }
    public required string GameVersion { get; init; }
    public required string? ExecutableSha256 { get; init; }
    public required bool ExecutableVerified { get; init; }
    public TuneVerification? Verification { get; init; }
    public string? CarName { get; init; }
    public TunePerformance? Performance { get; init; }
    [JsonIgnore] public string? PerformanceSetupKey { get; init; }
    public bool CompatibilityDescriptorVerified { get; init; }
    public bool RuntimeLayoutVerified { get; init; }
    public required bool CaptureComplete { get; init; }
    public required bool Coherent { get; init; }
    public required int LocalProviderCount { get; init; }
    public required int CarOrdinal { get; init; }
    public required TuneDrivetrain Drivetrain { get; init; }
    public required int ObservedGearEntryCount { get; init; }
    public required int UnitPreference { get; init; }
    // Current actor payload, checked for temporal stability by the native reader.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public ImmutableArray<uint> ActiveNormalizedWords { get; init; }
    // Historical capture inputs only; cannot be combined with the active source.
    public required ImmutableArray<ImmutableArray<uint>> NormalizedCopies { get; init; }
    public required TuneGlobalBounds Bounds { get; init; }
    public required ImmutableDictionary<TuneQuantity, TuneConversion> Conversions { get; init; }
    public required TuneFormatConstants Format { get; init; }
    public required ImmutableDictionary<TuneFieldId, TuneRange> CarRanges { get; init; }
    public required float SpringScale { get; init; }
    public required bool PartLevelsResolved { get; init; }
    // The validated game asset can resolve some installed parts even when another row is missing.
    [JsonIgnore] public bool VerifiedPartProjection { get; init; }
    public required ImmutableArray<TunePart> Parts { get; init; }
}

public enum TuneDecodeFailure
{
    None, IncompleteCapture, UnsupportedBuild, UnverifiedExecutable, AmbiguousVehicle,
    IncoherentCapture, InvalidIdentity, InvalidStructure, InvalidValue, InvalidRange,
    InvalidParts, InvalidConversion, InvalidFormatter
}

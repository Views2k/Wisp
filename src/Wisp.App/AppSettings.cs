using System.IO;
using System.Security;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Windows.Input;
using Wisp.Core;

namespace Wisp.App;

public enum HudLayoutMode
{
    Minimal = 0,
    Combined = 1,
    SeparateBoxes = 2,
    Native = 3
}

public enum NativeGaugeMode
{
    Digital = 0,
    Analogue = 1
}

public enum GearDisplayMode
{
    Manual = 0,
    Automatic = 1
}

public enum TireTemperatureUnit
{
    Fahrenheit = 0,
    Celsius = 1
}

public enum BoostPressureUnit
{
    Psi = 0,
    Bar = 1
}

public sealed record PowerTorqueGaugeRange(double PowerMaximum, double TorqueMaximumNm);

public sealed class AppSettings
{
    private const int CurrentSettingsRevision = 9;

    public int SettingsRevision { get; set; }
    public int UdpPort { get; set; } = 5500;
    public SpeedUnit SpeedUnit { get; set; } = SpeedUnit.MilesPerHour;
    // English is the source language; Simplified Chinese is applied to the UI at runtime.
    public string Language { get; set; } = "en";
    public TorqueUnit TorqueUnit { get; set; } = global::Wisp.App.TorqueUnit.NewtonMeters;
    public SpeedSourceMode SpeedSource { get; set; } = SpeedSourceMode.WheelIndicated;
    public WheelAggregationMode AggregationMode { get; set; } = WheelAggregationMode.RawDrivenWheels;
    public double OverlayWidthScale { get; set; } = 1.0;
    public double OverlayHeightScale { get; set; } = 1.0;
    public double OverlayOpacity { get; set; } = 1.0;
    public double Smoothing { get; set; }
    public bool OverlayLocked { get; set; } = true;
    public bool GForceEnabled { get; set; } = true;
    public bool GForceAttached { get; set; } = true;
    public bool BoostGaugeEnabled { get; set; } = true;
    public bool BoostGaugeAttached { get; set; } = true;
    public bool BoostGaugeColorNumber { get; set; }
    public bool DigitalBoostGaugeColorNumber { get; set; }
    public bool DigitalBoostGaugeStockColors { get; set; }
    public bool ShowBoostVacuum { get; set; }
    public double BoostMaximumPsi { get; set; } = 70;
    public BoostPressureUnit BoostPressureUnit { get; set; } = BoostPressureUnit.Psi;
    public double BoostGaugeScale { get; set; } = 1.0;
    public bool TireTemperatureGaugeEnabled { get; set; } = true;
    public bool TireTemperatureGaugeAttached { get; set; } = true;
    public bool TireTemperatureReactiveColors { get; set; } = true;
    public TireTemperatureUnit TireTemperatureUnit { get; set; } = TireTemperatureUnit.Fahrenheit;
    public double TireTemperatureGaugeScale { get; set; } = 1.0;
    public bool PowerGaugeEnabled { get; set; }
    public bool TorqueGaugeEnabled { get; set; }
    public bool PowerGaugeAttached { get; set; } = true;
    public bool TorqueGaugeAttached { get; set; } = true;
    public double PowerTorqueSmoothingMilliseconds { get; set; } = 250;
    public bool PowerTorqueShowNegative { get; set; }
    public bool AccelerationShiftCueEnabled { get; set; }
    public string? ShiftCueGreenColor { get; set; }
    public string? ShiftCueYellowColor { get; set; }
    public string? ShiftCueRedColor { get; set; }
    public bool PowerTorqueDriftMode { get; set; }
    public double PowerTorqueDriftFlashFrequencyHz { get; set; } = 1.25;
    public string? PowerTorqueDriftFlashColor { get; set; }
    public bool PowerGaugeColorNumber { get; set; }
    public bool TorqueGaugeColorNumber { get; set; }
    public string? CustomPowerLowColor { get; set; }
    public string? CustomPowerMidColor { get; set; }
    public string? CustomPowerHighColor { get; set; }
    public string? CustomTorqueLowColor { get; set; }
    public string? CustomTorqueMidColor { get; set; }
    public string? CustomTorqueHighColor { get; set; }
    // Retain the shared v2.1 value as the fallback for settings and profiles
    // written before each gauge had its own size. Explicit sizes always win.
    public double PowerTorqueGaugeScale { get; set; } = 1;
    private double? _powerGaugeScale;
    private double? _torqueGaugeScale;
    public double PowerGaugeScale
    {
        get => _powerGaugeScale ?? PowerTorqueGaugeScale;
        set => _powerGaugeScale = value;
    }
    public double TorqueGaugeScale
    {
        get => _torqueGaugeScale ?? PowerTorqueGaugeScale;
        set => _torqueGaugeScale = value;
    }
    public double PowerGaugeMaximum { get; set; } = 1000;
    public double TorqueGaugeMaximumNm { get; set; } = 1200;
    public Dictionary<int, PowerTorqueGaugeRange> PowerTorqueGaugeRanges { get; set; } = new();
    public double GForceGaugeScale { get; set; } = 1.0;
    public double GForceWidthScale { get; set; } = 1.0;
    public double GForceHeightScale { get; set; } = 1.0;
    public HudLayoutMode LayoutMode { get; set; } = HudLayoutMode.Minimal;
    public NativeGaugeMode NativeGaugeMode { get; set; } = NativeGaugeMode.Digital;
    public GearDisplayMode GearDisplayMode { get; set; } = GearDisplayMode.Manual;
    public bool InvertLateralG { get; set; } = true;
    public bool InvertLongitudinalG { get; set; }
    public bool StartWithWindows { get; set; } = true;
    public bool StartWithForza { get; set; }
    public bool StartMinimizedWithForza { get; set; }
    public bool BackgroundParticlesEnabled { get; set; } = true;
    public bool IsWinterModeEnabled { get; set; } = true;
    public bool AnimatedBackground { get; set; } = true;
    public bool AutomaticApplicationUpdateChecks { get; set; } = true;
    public DateTimeOffset? LastApplicationUpdateCheckUtc { get; set; }
    public bool CpuRenderingEnabled { get; set; }
    // Off by default: the game keeps the GPU unless the user chooses otherwise.
    public bool HudGpuPriority { get; set; }
    public bool DebugLoggingEnabled { get; set; }
    public DateTimeOffset? DebugLoggingExpiresAtUtc { get; set; }
    public string ColorTheme { get; set; } = AppColorThemes.DefaultName;
    public string BackgroundTheme { get; set; } = AppBackgroundThemes.DefaultName;
    public string HudBorderTheme { get; set; } = AppColorThemes.DefaultName;
    public string BoostGaugeTheme { get; set; } = BoostGaugeThemes.DefaultName;
    public string? CustomAccentColor { get; set; }
    public string? CustomBackgroundColor { get; set; }
    public string? CustomParticleColor { get; set; }
    public string? CustomWinterParticleColor { get; set; }
    public AppStyleSettings ApplicationStyle { get; set; } = new();
    public string? CustomHudBorderColor { get; set; }
    public string? CustomBoostLowColor { get; set; }
    public string? CustomBoostMidColor { get; set; }
    public string? CustomBoostHighColor { get; set; }
    public string? CustomTractionCueColor { get; set; }
    public string? CustomGForceColor { get; set; }
    public string? CustomGForceTrailColor { get; set; }
    public List<HudPreset> HudPresets { get; set; } = new();
    public bool SidebarCollapsed { get; set; }
    public bool UseLegacyInterface { get; set; }
    public string? CompletedFeatureTourId { get; set; }
    public DateTimeOffset? LastSupportReminderShownUtc { get; set; }
    public string? DismissedWhatsNewId { get; set; }
    public string? DismissedDashboardBannerKey { get; set; }
    public bool ResizableDashboardDisplay { get; set; }
    public bool GameAwareVisibility { get; set; } = true;
    public bool OverlayHotkeyEnabled { get; set; }
    public OverlayHotkeyModifiers OverlayHotkeyModifiers { get; set; } =
        OverlayHotkeyModifiers.Control | OverlayHotkeyModifiers.Shift;
    public Key OverlayHotkeyKey { get; set; } = Key.H;
    public Wisp.Core.Runs.RunPurpose RunPurpose { get; set; }
    public Runs.RunWorkspaceSettings RunWorkspace { get; set; } = new();
    public global::Wisp.App.Clips.ClipsSettings Clips { get; set; } = new();
    public Runs.RunStatisticsView RunStatisticsView { get; set; }
    public bool LapMapEnabled { get; set; }
    public bool LapReviewRecordingEnabled { get; set; }
    public Guid? LapReviewBenchmarkRunId { get; set; }
    public int LapReviewBenchmarkLapNumber { get; set; }
    public int LapReviewBenchmarkSampleIndex { get; set; }
    public LapTimingMode LapReviewBenchmarkTimingMode { get; set; }
    public double LapMapScale { get; set; } = 1;
    public string? LapDeltaAheadColor { get; set; }
    public string? LapDeltaBehindColor { get; set; }
    public string? LapMapTrackColor { get; set; }
    public string? LapMapCarColor { get; set; }
    public string? LapMapBackgroundColor { get; set; }
    public LapTimingMode LapTimingMode { get; set; }
    public bool LapDeltaEnabled { get; set; }
    public LapDeltaReference LapDeltaReference { get; set; }
    public bool LapDeltaShowBar { get; set; } = true;
    public double LapDeltaScale { get; set; } = 1;
    public Dictionary<string, OverlayPlacement> LapDeltaPlacements { get; set; } = new();
    public Dictionary<string, OverlayPlacement> LapMapPlacements { get; set; } = new();
    public string? LastLapMapPlacementKey { get; set; }
    public string? LastLapDeltaPlacementKey { get; set; }
    public bool DriftGaugeEnabled { get; set; }
    public bool DriftGaugeDarkMode { get; set; }
    public bool DriftGaugeBackgroundEnabled { get; set; }
    public double DriftGaugeBackgroundOpacity { get; set; } = 0.5;
    public DriftGaugeGuidanceMode DriftGaugeGuidanceMode { get; set; } = global::Wisp.Core.DriftGaugeGuidanceMode.DriftZoneAngleBonus;
    public double DriftTargetDegrees { get; set; } = 40;
    public double DriftToleranceDegrees { get; set; } = 10;
    public double DriftGaugeScale { get; set; } = 1;
    public bool RecordingShortcutEnabled { get; set; }
    public OverlayHotkeyModifiers RecordingShortcutModifiers { get; set; } =
        OverlayHotkeyModifiers.Control | OverlayHotkeyModifiers.Shift;
    public Key RecordingShortcutKey { get; set; } = Key.R;
    public int RecordingCountdownSeconds { get; set; }
    public int RecordingStopAfterSeconds { get; set; }
    public bool MarkerShortcutEnabled { get; set; }
    public OverlayHotkeyModifiers MarkerShortcutModifiers { get; set; } =
        OverlayHotkeyModifiers.Control | OverlayHotkeyModifiers.Shift;
    public Key MarkerShortcutKey { get; set; } = Key.M;
    public bool AutoMinimizeOnTelemetry { get; set; } = true;
    public bool TractionCueEnabled { get; set; } = true;
    public bool HasCompletedSetup { get; set; }
    public SetupCompletionRecord? SetupCompletion { get; set; }

    [JsonIgnore]
    internal bool InstallerSetupRequired { get; private set; }

    [JsonIgnore]
    internal bool PrivateSetupSkippedForSession { get; private set; }

    private bool VerifiedSetupRequired => InstallerSetupRequired || SetupCompletion?.IsValid != true;

    [JsonIgnore]
    public bool RequiresSetup => PrivateSetupPolicy.RequiresSetup(
        VerifiedSetupRequired, PrivateSetupSkippedForSession);

    internal bool TrySkipSetupForPrivateSession()
    {
        if (!PrivateSetupPolicy.IsAvailable) return false;
        PrivateSetupSkippedForSession = true;
        return true;
    }

    public Dictionary<string, OverlayPlacement> Placements { get; set; } = new();
    public Dictionary<string, OverlayPlacement> GForcePlacements { get; set; } = new();
    public Dictionary<string, OverlayPlacement> BoostGaugePlacements { get; set; } = new();
    public Dictionary<string, OverlayPlacement> TireTemperatureGaugePlacements { get; set; } = new();
    public Dictionary<string, OverlayPlacement> DriftGaugePlacements { get; set; } = new();
    public Dictionary<string, OverlayPlacement> PowerGaugePlacements { get; set; } = new();
    public Dictionary<string, OverlayPlacement> TorqueGaugePlacements { get; set; } = new();
    public string? LastOverlayPlacementKey { get; set; }
    public string? LastGForcePlacementKey { get; set; }
    public string? LastBoostGaugePlacementKey { get; set; }
    public string? LastTireTemperatureGaugePlacementKey { get; set; }
    public string? LastDriftGaugePlacementKey { get; set; }
    public string? LastPowerGaugePlacementKey { get; set; }
    public string? LastTorqueGaugePlacementKey { get; set; }
    public List<CalibrationSnapshot> Calibrations { get; set; } = new();

    [JsonPropertyName("OverlayScale")]
    public double? LegacyOverlayScale { get; set; }

    [JsonPropertyName("GForceScale")]
    public double? LegacyGForceScale { get; set; }

    public void MigrateLegacySizing()
    {
        Placements ??= new Dictionary<string, OverlayPlacement>();
        GForcePlacements ??= new Dictionary<string, OverlayPlacement>();
        BoostGaugePlacements ??= new Dictionary<string, OverlayPlacement>();
        TireTemperatureGaugePlacements ??= new Dictionary<string, OverlayPlacement>();

        if (LegacyOverlayScale is { } overlayScale)
        {
            OverlayWidthScale = overlayScale;
            OverlayHeightScale = overlayScale;
            LegacyOverlayScale = null;
        }

        if (LegacyGForceScale is { } gForceScale)
        {
            GForceWidthScale = gForceScale;
            GForceHeightScale = gForceScale;
            LegacyGForceScale = null;
        }

        foreach (var placement in Placements.Values.Concat(GForcePlacements.Values).Concat(BoostGaugePlacements.Values)
                     .Concat(TireTemperatureGaugePlacements.Values)
                     .Where(value => value is not null))
        {
            placement.MigrateLegacySizing();
        }
    }

    public void MigrateSettings()
    {
        MigrateLegacySizing();
        if (SettingsRevision < 2)
        {
            // Earlier releases silently selected an outlier-limited value that
            // was not the literal mechanical driven-wheel average.
            AggregationMode = WheelAggregationMode.RawDrivenWheels;
            if (Math.Abs(Smoothing - 0.18) < 0.0001)
            {
                Smoothing = 0.08;
            }
        }

        if (SettingsRevision < 3 && Math.Abs(Smoothing - 0.08) < 0.0001)
        {
            // The former default added avoidable latency to the physical
            // driven-wheel reading. Preserve other explicit user values.
            Smoothing = 0;
        }

        if (SettingsRevision < 4)
        {
            // Calibration records written by earlier physics models do not
            // identify their schema or, in some releases, their drivetrain.
            // Relearn them rather than silently trusting incompatible data.
            Calibrations = new List<CalibrationSnapshot>();
            // Restore the literal per-frame reading for this accuracy release.
            // Smoothing remains available as an explicit post-migration choice.
            Smoothing = 0;
        }

        if (SettingsRevision < 7 && LayoutMode == HudLayoutMode.Native)
        {
            // Native assets now retain their source material alpha correctly.
            // Reset the former whole-window attenuation once so an upgraded
            // Native HUD starts at FH6's authored opacity. The slider remains
            // fully user-adjustable after migration.
            OverlayOpacity = 1.0;
        }

        SettingsRevision = CurrentSettingsRevision;
        Normalize();
    }

    private void Normalize()
    {
        ColorTheme = AppColorThemes.NormalizeName(ColorTheme);
        BackgroundTheme = AppBackgroundThemes.NormalizeName(BackgroundTheme);
        HudBorderTheme = AppColorThemes.NormalizeName(HudBorderTheme);
        BoostGaugeTheme = BoostGaugeThemes.NormalizeName(BoostGaugeTheme);
        CustomAccentColor = ColorCustomization.NormalizeAccent(CustomAccentColor);
        CustomBackgroundColor = ColorCustomization.NormalizeBackground(CustomBackgroundColor);
        CustomParticleColor = ColorCustomization.NormalizeParticle(CustomParticleColor);
        CustomWinterParticleColor = ColorCustomization.NormalizeParticle(CustomWinterParticleColor);
        ApplicationStyle ??= new AppStyleSettings();
        ApplicationStyle.Normalize();
        RunWorkspace ??= new Runs.RunWorkspaceSettings();
        RunWorkspace.Normalize();
        Clips ??= new global::Wisp.App.Clips.ClipsSettings();
        Clips.Normalize();
        if (!Enum.IsDefined(RunStatisticsView)) RunStatisticsView = Runs.RunStatisticsView.Cards;
        NormalizeLapDeltaSettings();
        NormalizeDriftGaugeSettings();
        NormalizePowerTorqueGaugeSettings();
        CustomHudBorderColor = ColorCustomization.NormalizeHudBorder(CustomHudBorderColor);
        CustomBoostLowColor = ColorCustomization.NormalizeGauge(CustomBoostLowColor);
        CustomBoostMidColor = ColorCustomization.NormalizeGauge(CustomBoostMidColor);
        CustomBoostHighColor = ColorCustomization.NormalizeGauge(CustomBoostHighColor);
        CustomTractionCueColor = ColorCustomization.NormalizeTractionCue(CustomTractionCueColor);
        CustomGForceColor = ColorCustomization.NormalizeGauge(CustomGForceColor);
        CustomGForceTrailColor = ColorCustomization.NormalizeGauge(CustomGForceTrailColor);

        if (UdpPort is < 1024 or > 65535 or >= 5200 and <= 5300)
        {
            UdpPort = 5500;
        }

        Language = Language?.StartsWith("zh", StringComparison.OrdinalIgnoreCase) == true
            ? "zh-CN"
            : "en";

        if (!Enum.IsDefined(SpeedUnit))
        {
            SpeedUnit = SpeedUnit.MilesPerHour;
        }

        if (!Enum.IsDefined(TorqueUnit))
        {
            TorqueUnit = global::Wisp.App.TorqueUnit.NewtonMeters;
        }

        if (!Enum.IsDefined(SpeedSource))
        {
            SpeedSource = SpeedSourceMode.WheelIndicated;
        }

        if (!Enum.IsDefined(AggregationMode))
        {
            AggregationMode = WheelAggregationMode.RawDrivenWheels;
        }

        if (!Enum.IsDefined(LayoutMode))
        {
            LayoutMode = HudLayoutMode.Minimal;
        }

        if (!Enum.IsDefined(NativeGaugeMode))
        {
            NativeGaugeMode = NativeGaugeMode.Digital;
        }

        if (!Enum.IsDefined(GearDisplayMode))
        {
            GearDisplayMode = GearDisplayMode.Manual;
        }

        if (!OverlayHotkeyChord.TryCreate(
                OverlayHotkeyModifiers,
                OverlayHotkeyKey,
                out _,
                out _))
        {
            OverlayHotkeyEnabled = false;
            OverlayHotkeyModifiers = OverlayHotkeyChord.Default.Modifiers;
            OverlayHotkeyKey = OverlayHotkeyChord.Default.Key;
        }

        if (!Enum.IsDefined(RunPurpose))
        {
            RunPurpose = Wisp.Core.Runs.RunPurpose.General;
        }
        if (!OverlayHotkeyChord.TryCreate(RecordingShortcutModifiers, RecordingShortcutKey, out _, out _))
        {
            RecordingShortcutEnabled = false;
            RecordingShortcutModifiers = OverlayHotkeyModifiers.Control | OverlayHotkeyModifiers.Shift;
            RecordingShortcutKey = Key.R;
        }
        if (RecordingCountdownSeconds is not (0 or 3 or 5 or 10)) RecordingCountdownSeconds = 0;
        if (RecordingStopAfterSeconds is not (0 or 30 or 60 or 120 or 300 or 600)) RecordingStopAfterSeconds = 0;
        if (!OverlayHotkeyChord.TryCreate(MarkerShortcutModifiers, MarkerShortcutKey, out _, out _))
        {
            MarkerShortcutEnabled = false;
            MarkerShortcutModifiers = OverlayHotkeyModifiers.Control | OverlayHotkeyModifiers.Shift;
            MarkerShortcutKey = Key.M;
        }

        var debugLoggingNowUtc = DateTimeOffset.UtcNow;
        if (!DebugLoggingEnabled ||
            DebugLoggingExpiresAtUtc is not { } debugLoggingExpiry ||
            debugLoggingExpiry <= debugLoggingNowUtc ||
            debugLoggingExpiry > debugLoggingNowUtc + TimeSpan.FromHours(24))
        {
            DebugLoggingEnabled = false;
            DebugLoggingExpiresAtUtc = null;
        }

        OverlayWidthScale = NormalizeScale(OverlayWidthScale);
        OverlayHeightScale = NormalizeScale(OverlayHeightScale);
        GForceGaugeScale = NormalizeScale(GForceGaugeScale);
        GForceWidthScale = NormalizeScale(GForceWidthScale);
        GForceHeightScale = NormalizeScale(GForceHeightScale);
        BoostGaugeScale = NormalizeScale(BoostGaugeScale);
        TireTemperatureGaugeScale = NormalizeScale(TireTemperatureGaugeScale);
        OverlayOpacity = double.IsFinite(OverlayOpacity)
            ? Math.Clamp(OverlayOpacity, 0.35, 1.0)
            : 1.0;
        Smoothing = double.IsFinite(Smoothing)
            ? Math.Clamp(Smoothing, 0, 1)
            : 0;
        Placements ??= new Dictionary<string, OverlayPlacement>();
        GForcePlacements ??= new Dictionary<string, OverlayPlacement>();
        BoostGaugePlacements ??= new Dictionary<string, OverlayPlacement>();
        TireTemperatureGaugePlacements ??= new Dictionary<string, OverlayPlacement>();
        Calibrations ??= new List<CalibrationSnapshot>();
        HudPresets ??= new List<HudPreset>();
        HudPreset.NormalizeList(HudPresets);
        if (!Enum.IsDefined(TireTemperatureUnit))
        {
            TireTemperatureUnit = TireTemperatureUnit.Fahrenheit;
        }
        BoostMaximumPsi = BoostPressureUnits.NormalizeMaximumPsi(BoostMaximumPsi);
        if (!Enum.IsDefined(BoostPressureUnit))
        {
            BoostPressureUnit = BoostPressureUnit.Psi;
        }
        // Older releases set this flag on the first packet. Only an explicit,
        // versioned wizard completion can now satisfy the startup gate.
        HasCompletedSetup = !VerifiedSetupRequired;
        Calibrations = Calibrations
            .Where(snapshot =>
                snapshot is not null &&
                snapshot.CarOrdinal > 0 &&
                snapshot.CalibrationRevision == RollingRadiusEstimator.CurrentCalibrationRevision &&
                snapshot.Drivetrain is { } drivetrain &&
                Enum.IsDefined(drivetrain) &&
                snapshot.SampleCount >= CalibrationOptions.DefaultMinimumSamples &&
                RollingRadiusEstimator.TrySnapshotRadii(snapshot, drivetrain, out _))
            .GroupBy(snapshot => snapshot.CarOrdinal)
            .Select(group => group.Last())
            .ToList();
        NormalizePlacements(Placements);
        NormalizePlacements(GForcePlacements);
        NormalizePlacements(BoostGaugePlacements);
        NormalizePlacements(TireTemperatureGaugePlacements);

        if (LastOverlayPlacementKey is not null && !Placements.ContainsKey(LastOverlayPlacementKey))
        {
            LastOverlayPlacementKey = null;
        }

        if (LastGForcePlacementKey is not null && !GForcePlacements.ContainsKey(LastGForcePlacementKey))
        {
            LastGForcePlacementKey = null;
        }

        if (LastBoostGaugePlacementKey is not null && !BoostGaugePlacements.ContainsKey(LastBoostGaugePlacementKey))
        {
            LastBoostGaugePlacementKey = null;
        }

        if (LastTireTemperatureGaugePlacementKey is not null &&
            !TireTemperatureGaugePlacements.ContainsKey(LastTireTemperatureGaugePlacementKey))
        {
            LastTireTemperatureGaugePlacementKey = null;
        }
    }

    internal void NormalizePowerTorqueGaugeSettings()
    {
        PowerTorqueSmoothingMilliseconds = NormalizePowerTorqueSmoothing(PowerTorqueSmoothingMilliseconds);
        PowerTorqueDriftFlashFrequencyHz = NormalizePowerTorqueDriftFlashFrequency(PowerTorqueDriftFlashFrequencyHz);
        PowerTorqueDriftFlashColor = ColorCustomization.NormalizePowerTorqueDriftFlash(PowerTorqueDriftFlashColor);
        CustomPowerLowColor = ColorCustomization.NormalizeGauge(CustomPowerLowColor);
        CustomPowerMidColor = ColorCustomization.NormalizeGauge(CustomPowerMidColor);
        CustomPowerHighColor = ColorCustomization.NormalizeGauge(CustomPowerHighColor);
        CustomTorqueLowColor = ColorCustomization.NormalizeGauge(CustomTorqueLowColor);
        CustomTorqueMidColor = ColorCustomization.NormalizeGauge(CustomTorqueMidColor);
        CustomTorqueHighColor = ColorCustomization.NormalizeGauge(CustomTorqueHighColor);
        PowerGaugePlacements ??= new Dictionary<string, OverlayPlacement>();
        TorqueGaugePlacements ??= new Dictionary<string, OverlayPlacement>();
        NormalizePlacements(PowerGaugePlacements);
        NormalizePlacements(TorqueGaugePlacements);
        if (LastPowerGaugePlacementKey is not null && !PowerGaugePlacements.ContainsKey(LastPowerGaugePlacementKey)) LastPowerGaugePlacementKey = null;
        if (LastTorqueGaugePlacementKey is not null && !TorqueGaugePlacements.ContainsKey(LastTorqueGaugePlacementKey)) LastTorqueGaugePlacementKey = null;
        PowerTorqueGaugeScale = NormalizeScale(PowerTorqueGaugeScale);
        PowerGaugeScale = NormalizeScale(PowerGaugeScale);
        TorqueGaugeScale = NormalizeScale(TorqueGaugeScale);
        PowerGaugeMaximum = NormalizePowerGaugeMaximum(PowerGaugeMaximum);
        TorqueGaugeMaximumNm = NormalizeTorqueGaugeMaximum(TorqueGaugeMaximumNm);
        PowerTorqueGaugeRanges ??= new Dictionary<int, PowerTorqueGaugeRange>();
        foreach (var (carOrdinal, range) in PowerTorqueGaugeRanges.ToArray())
        {
            if (carOrdinal <= 0 || range is null)
            {
                PowerTorqueGaugeRanges.Remove(carOrdinal);
                continue;
            }
            var power = NormalizePowerGaugeMaximum(range.PowerMaximum);
            var torque = NormalizeTorqueGaugeMaximum(range.TorqueMaximumNm);
            if (power != range.PowerMaximum || torque != range.TorqueMaximumNm)
                PowerTorqueGaugeRanges[carOrdinal] = new PowerTorqueGaugeRange(power, torque);
        }
    }

    internal static double NormalizePowerGaugeMaximum(double value) =>
        double.IsFinite(value) ? Math.Clamp(value, 100, 5000) : 1000;

    internal static double NormalizePowerTorqueDriftFlashFrequency(double value) =>
        double.IsFinite(value) ? Math.Clamp(value, 0.5, 3) : 1.25;

    internal static double NormalizePowerTorqueSmoothing(double value) =>
        double.IsFinite(value) ? Math.Clamp(value, 0, 1500) : 250;

    internal static double NormalizeTorqueGaugeMaximum(double value) =>
        double.IsFinite(value) ? Math.Clamp(value, 100, 10000) : 1200;

    internal void NormalizeLapDeltaSettings()
    {
        LapMapScale = double.IsFinite(LapMapScale) ? Math.Clamp(LapMapScale, .5, 3) : 1;
        LapDeltaAheadColor = ColorCustomization.NormalizeGauge(LapDeltaAheadColor);
        LapDeltaBehindColor = ColorCustomization.NormalizeGauge(LapDeltaBehindColor);
        LapMapTrackColor = ColorCustomization.NormalizeGauge(LapMapTrackColor);
        LapMapCarColor = ColorCustomization.NormalizeGauge(LapMapCarColor);
        LapMapBackgroundColor = ColorCustomization.NormalizeParticle(LapMapBackgroundColor);
        LapDeltaScale = NormalizeScale(LapDeltaScale);
        if (!Enum.IsDefined(LapTimingMode)) LapTimingMode = global::Wisp.Core.LapTimingMode.GameLaps;
        if (!Enum.IsDefined(LapDeltaReference)) LapDeltaReference = global::Wisp.Core.LapDeltaReference.SessionBest;
        LapMapPlacements ??= new();
        NormalizePlacements(LapMapPlacements);
        if (LapMapPlacements.Count > 32) LapMapPlacements = LapMapPlacements.TakeLast(32).ToDictionary(p => p.Key, p => p.Value);
        if (LastLapMapPlacementKey is not null && !LapMapPlacements.ContainsKey(LastLapMapPlacementKey)) LastLapMapPlacementKey = null;
        LapDeltaPlacements ??= new();
        NormalizePlacements(LapDeltaPlacements);
        if (LapDeltaPlacements.Count > 32) LapDeltaPlacements = LapDeltaPlacements.TakeLast(32).ToDictionary(p => p.Key, p => p.Value);
        if (LastLapDeltaPlacementKey is not null && !LapDeltaPlacements.ContainsKey(LastLapDeltaPlacementKey)) LastLapDeltaPlacementKey = null;
    }

    internal void NormalizeDriftGaugeSettings()
    {
        DriftGaugeBackgroundOpacity = double.IsFinite(DriftGaugeBackgroundOpacity) ? Math.Clamp(DriftGaugeBackgroundOpacity, 0, 1) : 0.5;
        if (!Enum.IsDefined(DriftGaugeGuidanceMode)) DriftGaugeGuidanceMode = global::Wisp.Core.DriftGaugeGuidanceMode.DriftZoneAngleBonus;
        DriftTargetDegrees = double.IsFinite(DriftTargetDegrees) ? Math.Clamp(DriftTargetDegrees, 10, 75) : 40;
        DriftToleranceDegrees = double.IsFinite(DriftToleranceDegrees) ? Math.Clamp(DriftToleranceDegrees, 2, 15) : 10;
        DriftGaugeScale = NormalizeScale(DriftGaugeScale);
        DriftGaugePlacements ??= new Dictionary<string, OverlayPlacement>();
        NormalizePlacements(DriftGaugePlacements);
        if (DriftGaugePlacements.Count > 32)
            DriftGaugePlacements = DriftGaugePlacements.TakeLast(32).ToDictionary(pair => pair.Key, pair => pair.Value);
        if (LastDriftGaugePlacementKey is not null && !DriftGaugePlacements.ContainsKey(LastDriftGaugePlacementKey)) LastDriftGaugePlacementKey = null;
    }

    private static void NormalizePlacements(Dictionary<string, OverlayPlacement> placements)
    {
        foreach (var key in placements
                     .Where(pair => string.IsNullOrWhiteSpace(pair.Key) || pair.Value is null || !pair.Value.Normalize())
                     .Select(pair => pair.Key)
                     .ToArray())
        {
            placements.Remove(key);
        }
    }

    private static double NormalizeScale(double value) =>
        double.IsFinite(value) ? Math.Clamp(value, 0.5, 2.0) : 1.0;

    internal void MarkInstallerSetupRequired()
    {
        InstallerSetupRequired = true;
        HasCompletedSetup = false;
    }

    internal void ClearInstallerSetupRequirement() => InstallerSetupRequired = false;

}

public sealed record SetupCompletionRecord
{
    public const int CurrentVersion = 1;
    public const int MinimumPackets = 12;
    public const int MinimumMovingPackets = 3;
    public const int MinimumElapsedMilliseconds = 500;
    public const int TestTimeoutSeconds = 45;

    public int Version { get; init; }
    public DateTimeOffset CompletedAtUtc { get; init; }
    public int ValidatedUdpPort { get; init; }
    public int ValidatedPackets { get; init; }
    public int MovingPackets { get; init; }
    public double ValidatedElapsedMilliseconds { get; init; }
    public bool DataOutConfirmed { get; init; }
    public bool DisplayModeConfirmed { get; init; }
    public bool StockHudConfirmed { get; init; }

    [JsonIgnore]
    public bool IsValid =>
        Version == CurrentVersion &&
        CompletedAtUtc > DateTimeOffset.UnixEpoch &&
        ValidatedUdpPort is >= 1024 and <= 65535 and not (>= 5200 and <= 5300) &&
        ValidatedPackets >= MinimumPackets &&
        MovingPackets >= MinimumMovingPackets && MovingPackets <= ValidatedPackets &&
        double.IsFinite(ValidatedElapsedMilliseconds) &&
        ValidatedElapsedMilliseconds >= MinimumElapsedMilliseconds &&
        DataOutConfirmed && DisplayModeConfirmed && StockHudConfirmed;
}

public sealed class OverlayPlacement
{
    public OverlayPlacement()
    {
    }

    public OverlayPlacement(double left, double top, double widthScale, double heightScale)
    {
        Left = left;
        Top = top;
        WidthScale = widthScale;
        HeightScale = heightScale;
    }

    public double Left { get; set; }
    public double Top { get; set; }
    public double WidthScale { get; set; } = 1.0;
    public double HeightScale { get; set; } = 1.0;

    [JsonPropertyName("Scale")]
    public double? LegacyScale { get; set; }

    public void MigrateLegacySizing()
    {
        if (LegacyScale is not { } scale)
        {
            return;
        }

        WidthScale = scale;
        HeightScale = scale;
        LegacyScale = null;
    }

    public bool Normalize()
    {
        if (!double.IsFinite(Left) || !double.IsFinite(Top))
        {
            return false;
        }

        WidthScale = double.IsFinite(WidthScale) ? Math.Clamp(WidthScale, 0.5, 2.0) : 1.0;
        HeightScale = double.IsFinite(HeightScale) ? Math.Clamp(HeightScale, 0.5, 2.0) : 1.0;
        return true;
    }
}

internal sealed record SettingsLoadFailure(string Reason, uint Code);

public sealed class SettingsService
{
    internal const string SetupRequiredMarkerFileName = "setup-required";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly string _settingsPath;
    private readonly string _setupRequiredMarkerPath;

    internal string DataDirectory => Path.GetDirectoryName(_settingsPath)!;
    internal string LoadOutcome { get; private set; } = "unknown";
    internal SettingsLoadFailure? LoadFailure { get; private set; }
    // The last successful load or save is kept beside the settings file and restored when the file cannot be read.
    internal bool RestoredFromBackup { get; private set; }
    private string BackupPath => _settingsPath + ".bak";

    public SettingsService(string? settingsPath = null)
    {
        if (settingsPath is not null)
        {
            _settingsPath = Path.GetFullPath(settingsPath);
        }
        else
        {
            var directory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Wisp");
            _settingsPath = Path.Combine(directory, "settings.json");
        }

        _setupRequiredMarkerPath = Path.Combine(
            Path.GetDirectoryName(_settingsPath)!,
            SetupRequiredMarkerFileName);
    }

    public AppSettings Load()
    {
        LoadOutcome = "unknown";
        LoadFailure = null;
        RestoredFromBackup = false;
        try
        {
            var text = File.ReadAllText(_settingsPath);
            var settings = JsonSerializer.Deserialize<AppSettings>(text, JsonOptions);
            if (settings is null) throw new JsonException();
            var prepared = PrepareForLoad(settings);
            LoadOutcome = "success";
            if (!File.Exists(BackupPath)) WriteBackup(System.Text.Encoding.UTF8.GetBytes(text));
            return prepared;
        }
        catch (Exception error) when (error is FileNotFoundException or DirectoryNotFoundException)
        {
            LoadOutcome = "none";
            return PrepareForLoad(new AppSettings
            {
                BackgroundTheme = AppBackgroundThemes.FreshInstallName,
                LayoutMode = HudLayoutMode.Native,
                NativeGaugeMode = NativeGaugeMode.Analogue,
                GForceEnabled = true,
                BoostGaugeEnabled = true,
                TireTemperatureGaugeEnabled = true,
                PowerGaugeEnabled = true,
                TorqueGaugeEnabled = true,
                DriftGaugeEnabled = true
            });
        }
        catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException or SecurityException)
        {
            LoadOutcome = "failure";
            var reason = error switch
            {
                JsonException => "invalid-data",
                UnauthorizedAccessException or SecurityException => "access-denied",
                PathTooLongException => "path-too-long",
                IOException when (error.HResult & 0xffff) is 32 or 33 => "file-in-use",
                _ => "storage"
            };
            LoadFailure = new(reason, unchecked((uint)error.HResult));
            KeepUnreadableCopy();
            if (LoadBackup() is { } restored)
            {
                RestoredFromBackup = true;
                return restored;
            }
            return PrepareForLoad(new AppSettings());
        }
    }

    // The file that could not be read is kept beside the settings, so a layout written by another
    // build or a hand edit can be recovered after the next save replaces the original. Best effort.
    internal string UnreadablePath => _settingsPath + ".unreadable";

    private void KeepUnreadableCopy()
    {
        try
        {
            if (File.Exists(_settingsPath)) File.Copy(_settingsPath, UnreadablePath, overwrite: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or SecurityException) { }
    }

    public void Save(AppSettings settings)
    {
        settings.ColorTheme = AppColorThemes.NormalizeName(settings.ColorTheme);
        settings.BackgroundTheme = AppBackgroundThemes.NormalizeName(settings.BackgroundTheme);
        settings.HudBorderTheme = AppColorThemes.NormalizeName(settings.HudBorderTheme);
        settings.BoostGaugeTheme = BoostGaugeThemes.NormalizeName(settings.BoostGaugeTheme);
        settings.CustomAccentColor = ColorCustomization.NormalizeAccent(settings.CustomAccentColor);
        settings.CustomBackgroundColor = ColorCustomization.NormalizeBackground(settings.CustomBackgroundColor);
        settings.CustomParticleColor = ColorCustomization.NormalizeParticle(settings.CustomParticleColor);
        settings.CustomWinterParticleColor = ColorCustomization.NormalizeParticle(settings.CustomWinterParticleColor);
        settings.ApplicationStyle ??= new AppStyleSettings();
        settings.ApplicationStyle.Normalize();
        settings.RunWorkspace ??= new Runs.RunWorkspaceSettings();
        settings.RunWorkspace.Normalize();
        settings.Clips ??= new global::Wisp.App.Clips.ClipsSettings();
        settings.Clips.Normalize();
        if (!Enum.IsDefined(settings.RunStatisticsView)) settings.RunStatisticsView = Runs.RunStatisticsView.Cards;
        settings.NormalizeLapDeltaSettings();
        settings.NormalizeDriftGaugeSettings();
        settings.NormalizePowerTorqueGaugeSettings();
        settings.CustomHudBorderColor = ColorCustomization.NormalizeHudBorder(settings.CustomHudBorderColor);
        settings.CustomBoostLowColor = ColorCustomization.NormalizeGauge(settings.CustomBoostLowColor);
        settings.CustomBoostMidColor = ColorCustomization.NormalizeGauge(settings.CustomBoostMidColor);
        settings.CustomBoostHighColor = ColorCustomization.NormalizeGauge(settings.CustomBoostHighColor);
        settings.CustomTractionCueColor = ColorCustomization.NormalizeTractionCue(settings.CustomTractionCueColor);
        settings.CustomGForceColor = ColorCustomization.NormalizeGauge(settings.CustomGForceColor);
        settings.CustomGForceTrailColor = ColorCustomization.NormalizeGauge(settings.CustomGForceTrailColor);
        settings.HudPresets ??= new List<HudPreset>();
        HudPreset.NormalizeList(settings.HudPresets);
        var directory = Path.GetDirectoryName(_settingsPath)!;
        Directory.CreateDirectory(directory);
        var bytes = JsonSerializer.SerializeToUtf8Bytes(settings, JsonOptions);
        var temporaryPath = Path.Combine(
            directory,
            $".{Path.GetFileName(_settingsPath)}-{Guid.NewGuid():N}.tmp");
        try
        {
            using (var stream = new FileStream(
                       temporaryPath,
                       FileMode.CreateNew,
                       FileAccess.Write,
                       FileShare.None,
                       4096,
                       FileOptions.WriteThrough))
            {
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }

            File.Move(temporaryPath, _settingsPath, overwrite: true);
            WriteBackup(bytes);
        }
        finally
        {
            try
            {
                File.Delete(temporaryPath);
            }
            catch (Exception exception) when (
                exception is IOException or UnauthorizedAccessException or SecurityException)
            {
                // Staging files are never loaded; a later save uses a unique name.
            }
        }
    }

    private AppSettings? LoadBackup()
    {
        try
        {
            var restored = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(BackupPath), JsonOptions);
            return restored is null ? null : PrepareForLoad(restored);
        }
        catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException or SecurityException)
        {
            return null;
        }
    }

    // Best effort: a backup that cannot be written changes nothing about the save.
    private void WriteBackup(byte[] bytes)
    {
        var temporaryPath = Path.Combine(Path.GetDirectoryName(_settingsPath)!, $".{Path.GetFileName(BackupPath)}-{Guid.NewGuid():N}.tmp");
        try
        {
            File.WriteAllBytes(temporaryPath, bytes);
            File.Move(temporaryPath, BackupPath, overwrite: true);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or SecurityException) { }
        finally
        {
            try { File.Delete(temporaryPath); }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException or SecurityException) { }
        }
    }

    internal void SaveCompletedSetup(AppSettings settings)
    {
        if (settings.SetupCompletion?.IsValid != true || !settings.HasCompletedSetup)
        {
            throw new InvalidOperationException("Setup completion must be valid before it can be persisted.");
        }

        // The marker is the install transaction's startup gate. It is removed
        // only after the completed wizard state has reached settings.json.
        Save(settings);
        File.Delete(_setupRequiredMarkerPath);
        settings.ClearInstallerSetupRequirement();
    }

    private AppSettings PrepareForLoad(AppSettings settings)
    {
        settings.MigrateSettings();
        if (File.Exists(_setupRequiredMarkerPath))
        {
            settings.MarkInstallerSetupRequired();
        }

        return settings;
    }
}

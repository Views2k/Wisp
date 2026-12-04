using System.Buffers.Binary;
using System.Collections.Immutable;
using System.IO;
using Wisp.Core.Tunes;

namespace Wisp.App.Tunes;

internal static class NativeTuneCapture
{
    internal const string SupportedHash = "FEC4A63CDEAD26F6528564F0E33C3D7FD02CD887337ED6E1AEACA79EB2843FCD";
    internal static bool Supports(NativeHudCompatibilityPack pack) =>
        pack.Tune is not null || (pack.GameVersion == "6.440.853.0" && pack.ExecutableLength == 184055768 &&
        pack.ImageSize == 188497920 && string.Equals(pack.ExecutableSha256, SupportedHash, StringComparison.OrdinalIgnoreCase)) ||
        (pack.GameVersion == "3.440.853.0" && pack.ImageSize == 188420096 &&
        pack.StoreIdentity is { TimeDateStamp: 1788432457, PackageFullName: "Microsoft.ForteBaseGame_3.440.853.0_x64__8wekyb3d8bbwe" });

    internal static TuneDecodeInput Read(INativeHudProcessMemory memory, TuneAssetMetadata metadata,
        CancellationToken cancellationToken, NativeTuneLayout? layout = null)
    {
        var verifyLayout = layout is null;
        layout ??= NativeTuneLayout.Resolve(memory, cancellationToken);
        var pack = memory.CompatibilityPack;
        var read = new NativeTuneRead(memory, cancellationToken);
        var module = memory.ModuleBase;
        var fields = pack.Fields;
        var (source, selected) = ReadLocalCar(memory, read);
        var ordinal = read.Int32(source + fields.SourceCarOrdinal);
        read.Require(ordinal > 0, TuneReadCheck.CarOrdinal);
        var drive = read.Int32(selected + 0xB9C);
        read.Require(drive is >= 0 and <= 2, TuneReadCheck.Drivetrain);
        var gearCount = read.Int32(selected + 0x24);
        read.Require(gearCount is >= 2 and <= 11, TuneReadCheck.GearCount);
        for (var i = 0; i < gearCount; i++)
        {
            var ratio = BitConverter.Int32BitsToSingle(read.Int32(selected + 0x28 + (ulong)i * 20));
            read.Require(float.IsFinite(ratio) && Math.Abs(ratio) < 30 && (i == 0 ? ratio < 0 : ratio > 0), TuneReadCheck.GearRatio);
        }
        read.Require(read.Single(selected + 0xB68) is > 0 and < 30, TuneReadCheck.FinalDrive);
        var wheels = new HashSet<ulong>();
        var wheelIds = new HashSet<uint>();
        foreach (var offset in new[] { fields.FirstWheelPointer, fields.SecondWheelPointer,
                     fields.ThirdWheelPointer, fields.ThirdWheelPointer + 8 })
        {
            var wheel = read.Pointer(selected + offset);
            var id = read.UInt32(wheel + fields.WheelId);
            read.Require(id < 4 && wheels.Add(wheel) && wheelIds.Add(id), TuneReadCheck.WheelIdentity);
        }

        var descriptor = read.Pointer(source + 0x2E0);
        read.Require(read.Int32(descriptor) == ordinal, TuneReadCheck.DescriptorCar);
        // The current-car Tune model uses actor attributes + 0x6EE4. Descriptor
        // payloads may retain sentinels; VerifyStable rechecks this active block.
        var activeWords = Words(read.Bytes(source + 0x71F4, 0xB8));

        var global = read.Pointer(module + layout.Rva(0xA7DB9E8));
        TuneRange Range(ulong owner, ulong low, ulong high) => new(read.Single(owner + low), read.Single(owner + high));
        var bounds = new TuneGlobalBounds(Range(global, 0x43C, 0x440), Range(global, 0x444, 0x448),
            Range(global, 0x47C, 0x480), Range(global, 0x484, 0x488),
            Range(global, 0x48C, 0x490), Range(global, 0x494, 0x498));
        var attributes = source + 0x310;
        var carRanges = ImmutableDictionary.CreateBuilder<TuneFieldId, TuneRange>();
        foreach (var (id, low, high) in CarRanges)
            carRanges.Add(id, Range(attributes, low, high));
        read.Require(selected >= 0x570, TuneReadCheck.SpringOwner);
        var scale = read.Single(selected - 0x570 + 8);
        read.Require(scale is > 0 and < 10000000, TuneReadCheck.SpringScale);

        var locale = read.Pointer(module + layout.Rva(0xA862060));
        var preference = read.Int32(locale + 0x34);
        if (preference == -1)
        {
            // "Default" units follow the active locale profile. Its index is not limited to the handful of
            // profiles this reader was first written against: the 3.483.970.0 store build reports 10. Read
            // that profile's own unit preference and, when it is not one of the table rows, use the imperial
            // row instead of reporting the whole car as not ready.
            var profileIndex = read.Int32(locale + 0x28);
            read.RequireReady(profileIndex is >= 0 and < 64, TuneReadCheck.UnitProfile, profileIndex);
            preference = read.Int32(locale + (ulong)profileIndex * 0x94 + 0x9C);
            if (preference is < 0 or > 6) preference = 0;
        }
        read.Require(preference is >= 0 and < 7, TuneReadCheck.UnitPreference);
        var conversions = ReadUnitConversions(memory, read, layout, preference);
        var format = new TuneFormatConstants(read.Single(module + layout.Rva(0x64BA6E8)), read.Double(module + layout.Rva(0x6446D18)),
            read.Double(module + layout.Rva(0x65AC730)), read.Double(module + layout.Rva(0x64FBE80)), read.Double(module + layout.Rva(0x640EE78)));
        var indices = read.Pointer(module + layout.Rva(0x8F12A78));
        var installed = ImmutableArray.CreateBuilder<TunePart>();
        foreach (var (kind, category) in PartCategories)
        {
            var index = read.Int32(indices + category * 4);
            read.Require(index is >= 0 and < 100, TuneReadCheck.PartIndex);
            installed.Add(new TunePart(kind, read.Int32(descriptor + 0x10 + (ulong)index * 4), null));
        }
        var resolved = metadata.Resolve(ordinal, installed.ToImmutable());
        var performance = NativeTunePerformance.TryRead(memory, source, cancellationToken, out var performanceSetupKey);
        read.VerifyStable();
        if (verifyLayout) layout.Verify(memory, cancellationToken);
        return new TuneDecodeInput
        {
            CapturedAtUtc = DateTimeOffset.UtcNow,
            GameVersion = pack.GameVersion,
            ExecutableSha256 = pack.StoreIdentity is null ? pack.ExecutableSha256 : null,
            ExecutableVerified = pack.StoreIdentity is null,
            Verification = layout.Provenance(pack),
            CompatibilityDescriptorVerified = layout.Descriptor is not null && !pack.IsRuntimeValidated,
            RuntimeLayoutVerified = layout.Descriptor is not null && pack.IsRuntimeValidated,
            CaptureComplete = true,
            Coherent = true,
            LocalProviderCount = 1,
            CarOrdinal = ordinal,
            Drivetrain = (TuneDrivetrain)drive,
            ObservedGearEntryCount = gearCount,
            UnitPreference = preference,
            ActiveNormalizedWords = activeWords,
            NormalizedCopies = [],
            Bounds = bounds,
            Conversions = conversions,
            Format = format,
            CarRanges = carRanges.ToImmutable(),
            SpringScale = scale,
            PartLevelsResolved = resolved.All(part => part.Level.HasValue),
            VerifiedPartProjection = true,
            Parts = resolved,
            Performance = performance,
            PerformanceSetupKey = performanceSetupKey
        };
    }

    internal static (ulong Actor, ulong Provider) ReadLocalCar(INativeHudProcessMemory memory, NativeTuneRead read)
    {
        var pack = memory.CompatibilityPack;
        var module = memory.ModuleBase;
        var fields = pack.Fields;
        var sourceVector = read.Bytes(module + pack.SourceVectorRva, 24);
        var begin = BinaryPrimitives.ReadUInt64LittleEndian(sourceVector);
        var end = BinaryPrimitives.ReadUInt64LittleEndian(sourceVector.AsSpan(8));
        var capacity = BinaryPrimitives.ReadUInt64LittleEndian(sourceVector.AsSpan(16));
        if (begin == 0 && end == 0 && capacity == 0)
        {
            read.VerifyStable();
            throw new TuneCarSelectionException(0);
        }
        read.Require(begin <= end && end <= capacity && end - begin <= 1024 &&
            begin % 8 == 0 && end % 8 == 0 && capacity % 8 == 0 &&
            NativeHudProcessMemory.IsValidReadSpan(begin, 8) && NativeHudProcessMemory.IsValidReadSpan(capacity, 8), TuneReadCheck.CarVector);
        var candidates = new List<(ulong Actor, ulong Provider)>();
        var unverifiedProvider = false;
        var pendingProviders = 0;
        if (begin != end)
        {
            var sources = read.Bytes(begin, checked((int)(end - begin)));
            for (var index = 0; index < sources.Length; index += 8)
            {
                var actor = BinaryPrimitives.ReadUInt64LittleEndian(sources.AsSpan(index));
                read.Require(NativeHudProcessMemory.IsValidReadSpan(actor, 0x8000), TuneReadCheck.CarAddress);
                var provider = read.UInt64(actor + fields.SourceProvider);
                // An actor whose provider is not attached yet is a car the game is still setting up.
                if (!NativeHudProcessMemory.IsValidReadSpan(provider, 0xC000)) { pendingProviders++; continue; }
                var table = read.UInt64(provider);
                if (table != module + pack.LeadVtableRva) continue;
                var valid = true;
                foreach (var slot in pack.RequiredVtableSlots)
                    valid &= read.UInt64(table + slot.Key) == module + slot.Value;
                unverifiedProvider |= !valid;
                if (valid && read.Bytes(provider + fields.LocalPlayerFlag, 1)[0] == 1 &&
                    read.Bytes(provider + fields.LocalPlayerProviderFlag, 1)[0] == 1)
                    candidates.Add((actor, provider));
            }
        }
        if (candidates.Count != 1)
        {
            // A lead provider whose vtable slots do not match is not evidence that the player is in a menu,
            // and neither is an actor that has no provider yet: that car is not ready.
            read.Require(candidates.Count != 0 || !unverifiedProvider, TuneReadCheck.CarProvider);
            read.RequireReady(candidates.Count != 0 || pendingProviders == 0, TuneReadCheck.CarProvider, pendingProviders);
            read.VerifyStable();
            throw new TuneCarSelectionException(candidates.Count);
        }
        return candidates[0];
    }

    internal static ImmutableDictionary<TuneQuantity, TuneConversion> ReadUnitConversions(
        INativeHudProcessMemory memory, NativeTuneRead read, NativeTuneLayout layout, int preference)
    {
        var module = memory.ModuleBase;
        var units = read.Pointer(module + layout.Rva(0xA862058));
        read.Require(read.Bytes(module + layout.Rva(0xA861342), 1)[0] == 1, TuneReadCheck.ConversionReady);
        var conversions = ImmutableDictionary.CreateBuilder<TuneQuantity, TuneConversion>();
        foreach (var (quantity, category) in Quantities)
        {
            var unitOverride = read.Int32(units + 0x14D0 + category * 4);
            ulong entry;
            if (unitOverride != -1)
            {
                read.Require(unitOverride is >= 0 and < 256, TuneReadCheck.UnitOverride);
                entry = read.Pointer(units + 0x1568) + (ulong)unitOverride * 20;
            }
            else entry = units + ((ulong)preference * 0x26 + category) * 20 + 8;
            var unitId = read.Int32(entry + 4);
            read.Require(unitId is >= 0 and < 128, TuneReadCheck.UnitIndex);
            var conversion = module + layout.Rva(0xA861470) + (ulong)unitId * 40;
            read.Require(read.Int32(conversion) == unitId, TuneReadCheck.UnitIdentity);
            var factor = read.Double(conversion + 0x10);
            var callback = read.UInt64(conversion + 0x18);
            read.Require(callback == 0 || callback >= module && callback < module + memory.CompatibilityPack.ImageSize, TuneReadCheck.UnitCallback);
            conversions.Add(quantity, new TuneConversion(unitId, factor, callback != 0));
        }
        return conversions.ToImmutable();
    }

    private static ImmutableArray<uint> Words(byte[] bytes)
    {
        var words = ImmutableArray.CreateBuilder<uint>(46);
        for (var i = 0; i < bytes.Length; i += 4)
            words.Add(BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(i)));
        return words.MoveToImmutable();
    }
    private static readonly (TuneFieldId Id, ulong Low, ulong High)[] CarRanges =
    [
        (TuneFieldId.FrontDownforce, 0x3A4, 0x3AC), (TuneFieldId.RearDownforce, 0x404, 0x40C),
        (TuneFieldId.FrontRideHeight, 0x534, 0x538), (TuneFieldId.RearRideHeight, 0x688, 0x68C),
        (TuneFieldId.FrontSprings, 0x554, 0x558), (TuneFieldId.RearSprings, 0x6A8, 0x6AC),
        (TuneFieldId.FrontBump, 0x560, 0x564), (TuneFieldId.RearBump, 0x6B4, 0x6B8),
        (TuneFieldId.FrontRebound, 0x584, 0x588), (TuneFieldId.RearRebound, 0x6D8, 0x6DC),
        (TuneFieldId.FrontAntiroll, 0x5F0, 0x5F4), (TuneFieldId.RearAntiroll, 0x744, 0x748)
    ];
    private static readonly (TuneQuantity Quantity, ulong Category)[] Quantities =
    [
        (TuneQuantity.Number, 0), (TuneQuantity.Percentage, 1), (TuneQuantity.RideHeight, 8),
        (TuneQuantity.Pressure, 0x14), (TuneQuantity.Angle, 0x16),
        (TuneQuantity.SpringRate, 0x1B), (TuneQuantity.Downforce, 0x1E)
    ];
    private static readonly (TunePartId Kind, ulong Category)[] PartCategories =
    [
        (TunePartId.Engine, 0), (TunePartId.Drivetrain, 1), (TunePartId.CarBody, 2), (TunePartId.Motor, 3),
        (TunePartId.Brakes, 4), (TunePartId.SpringDamper, 5), (TunePartId.FrontAntiroll, 6),
        (TunePartId.RearAntiroll, 7), (TunePartId.RearAero, 9), (TunePartId.Transmission, 0x1F),
        (TunePartId.Differential, 0x21), (TunePartId.FrontAero, 0x22)
    ];
}

internal enum TuneCarSelectionFailure { NoCar, AmbiguousCar }

internal sealed class TuneCarSelectionException : IOException
{
    internal TuneCarSelectionException(int candidates) : base("The current car could not be selected.")
    {
        if (candidates is < 0 or 1 or > 128) throw new ArgumentOutOfRangeException(nameof(candidates));
        CandidateCount = candidates;
        Failure = candidates == 0 ? TuneCarSelectionFailure.NoCar : TuneCarSelectionFailure.AmbiguousCar;
    }
    internal int CandidateCount { get; }
    internal TuneCarSelectionFailure Failure { get; }
}

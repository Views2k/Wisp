# Validation

The current source targets .NET 10 (LTS, supported through November 2028) and ships
its serviced runtime. The [.NET 10 migration record](DOTNET-10-MIGRATION.md) keeps the
migration's acceptance gates; it does not change the release gates below.

## Release gate

A clean Windows Release build is Wisp's release boundary. The
gate covers source formatting, dependency auditing, the complete .NET solution,
the offline compatibility audit, Native asset identity, WPF layout checks,
the Direct3D11 renderer, and installer staging. The native build requires
Visual Studio C++ build tools for x64 and a Windows SDK containing `fxc.exe`.

A release artifact is acceptable only when the following commands pass against
the exact source revision being packaged and the installer reports the version
declared by `src/Wisp.App/Wisp.App.csproj`:

```[WINDOWS POWERSHELL]
dotnet restore Wisp.sln --locked-mode -p:NuGetAudit=true -p:NuGetAuditMode=all
dotnet format Wisp.sln --verify-no-changes --no-restore --verbosity minimal
dotnet test Wisp.sln --configuration Release --no-restore --nologo --disable-build-servers -m:1 -p:UseSharedCompilation=false
.\src\Wisp.NativeRenderer\Build-NativeRenderer.ps1 -RunContractTests
dotnet build tools/Wisp.UiReview/Wisp.UiReview.csproj --configuration Release --no-restore --nologo --disable-build-servers -m:1 -p:UseSharedCompilation=false
python -m unittest discover -s tools/tests -p "test_*.py" -v
```

The native pixel and presentation command requires a hardware GPU on a Windows
desktop. It remains a required manual release check: record the exact source
commit and result alongside the release evidence. Normal CI and installer
packaging build the native DLL but do not run `-RunContractTests`; their success
alone does not satisfy this part of the release gate.

Packaging must additionally verify the staged executable version, PE identity,
update-helper identity, the staged `Wisp.NativeRenderer.dll`, Native asset
manifest, bundled .NET 10.0.13 notices, and the installer/checksum pair before
promotion.

### Steam and Xbox verification

Every change must assess both Steam and Xbox app / Microsoft Store on Windows
PC. Record each platform separately; a Steam result never establishes Xbox
compatibility, or vice versa.

For native compatibility or game-process changes, verify the affected behavior
on both platforms against their own exact game identities. Shared changes need
appropriate regression coverage for both platform paths. Keep checks scoped to
the change: documentation or unrelated UI edits do not require a full gameplay
matrix.

Before release, record for each platform:

- the Wisp source revision and tested artifact, plus the game version and
  validated build identity when a live check is relevant;
- the affected features, checks performed, results, and evidence location;
- any checks not run, why they were not run, and the resulting support limits.

For a game-update compatibility fix, check HUD and Tune separately and verify a
short Clips save, video decode, and game-audio capture on each platform. Passing
offline contracts or configuring the recorder without capturing media does not
replace these live checks. Outstanding affected-platform checks remain release
gaps and must be resolved or explicitly accepted before publication; do not mark
them passed or omit the platform.

## Automated coverage

### Core

- driven-wheel selection for FWD, RWD, and AWD;
- initial and replacement tire-radius consensus;
- wheel-speed conversion, units, smoothing, and invalid-state handling;
- G-force scaling and over-range behavior;
- telemetry freshness, visibility, and state transitions.

### Telemetry

- exact packet offsets and 324-byte packet length;
- malformed, non-finite, and invalid enum data;
- physical gear semantics;
- loopback listener start, restart, backlog drain, bind failure, and disposal.

### Application

- settings defaults, normalization, migration, and durable replacement;
- first-install setup gating and completion persistence;
- controller and startup-companion lifecycle;
- WPF resources, responsive layout, bindings, and accessibility labels;
- Native asset manifest hashes, decoded pixels, geometry, and shader contracts;
- compositor lifetime, recorded tachometer traces, and bounded Native needle
  playback/reset behavior;
- Analogue scene geometry against the arranged WPF control, stock asset/alpha
  selection, native angle/blur handoff, and raw gear RPM versus sampled number RPM;
- DirectComposition ownership, cancellation, hidden-window suspension, resume,
  device failure, and native renderer resource contracts;
- process-memory permission boundaries and identity guards;
- Store package origin/path validation, same-file alias binding, and bounded
  loaded-image identity checks, including mismatch and partial-read rejection;
- compatibility contract, signature, cache, update, and failure behavior;
- latest-release parsing, semantic-version ordering, bounded downloads,
  redirect policy, byte-length checks, and SHA-256 rejection paths;
- staged update-request validation, exact parent-process binding, installer and
  installed-app identity checks, silent apply arguments, and restart ordering;
- build-identity-gated EV digits, fade flags, gears, power/regeneration, needle,
  and invalid-field rejection;
- menu/loading/cutscene visibility while telemetry remains active;
- dashboard horsepower/torque formatting and unavailable-state behavior;
- installer staging, executable validation, promotion, and rollback contracts.

### Compatibility audit

The Python suite exercises strict PE and contract parsing, fingerprint checks,
bounded address validation, malformed input, and the read-only command-line
workflow. Capstone-dependent discovery tests are optional and remain separate
from the Wisp runtime.

## UI review

The opt-in review tool constructs the real compiled WPF pages with isolated
settings and deterministic sample state. The main matrix covers seven pages at
five viewport sizes, plus three supplementary Native and Combined Appearance
captures: 38 PNGs in total. Separate bounded modes cover:

- all four setup steps at multiple viewport and DPI combinations;
- native-control render subscription and hidden-state behavior;
- scrolling geometry and transform stability on Diagnostics, Profiles, and
  Release Notes at two viewport sizes: six comparisons;
- the loaded sidebar and accent/background resource combinations.

Reports check missing resources, binding failures, unexpected clipping, label
overflow, required control bounds, DPI behavior, and Native asset identity.

Software `RenderTargetBitmap` does not execute WPF PS 3.0 effects, so those PNGs
are layout evidence rather than proof of live shader output. Synthetic WPF
hosts also do not establish live FH6 offsets, GPU frame time, or exact visual
parity.

The live HUD uses Direct3D11 and DirectComposition across Analogue, Digital, EV,
supplementary gauges, G-force, and text layouts. Appearance previews remain WPF. Compare the existing WPF gauge's hardware
output with native GPU readback for matching frames, signed blur, gear/assist
states, units, traction color, opacity, and DPI/scale. Check the real overlay
separately for focus behavior and smoothness: successful `Present` submissions
are not proof of physical display cadence.

## CI and packaging

Pull requests run one `Build and test` job on `windows-latest`, capped at ten
minutes. It restores locked dependencies, builds the solution, and runs
`Test-AppBehavior.ps1`: fast data/settings, telemetry, security, HUD/needle and
update safeguards plus the behavioral tests named after a changed file or using
a changed type by name (a type used by more than twelve test classes counts as
a hub and relies on the name rule alone). It builds no installer.
There is no push-to-main rerun after a successful protected PR.

Full UI/layout checks, full-race simulations and isolated allocation checks run
nightly. Failures create or update a GitHub issue and do not gate merges.

Release tags retain the packaging and installer lifecycle gates. A manual run
on main can validate a release candidate; UI captures remain explicitly opt-in
through `capture_ui`. Release checks use the same fast behavioral safeguards;
nightly owns the broad visual and performance sweeps.

The local packaging script adds a separate installer gate. It runs the release
behavioral checks, creates a self-contained untrimmed `win-x64` application publish and
a separate single-file update-helper publish, validates both PE files and their
versions, and invokes Inno Setup in a unique staging directory. The real Inno
artifact must then pass both runtime installer validators; TRX counters require
each exact filtered test to execute and pass once. Packaging generates the
installer checksum, creates and reopens the two-entry release archive, generates
the archive checksum, and promotes all four files as one recoverable release
transaction. A durable marker is written after all previous artifacts have
verified backups and before the first destination changes. A later packaging
run restores an interrupted transaction before doing new work.

Public packaging requires a clean Git worktree and a resolvable source commit.
`Build-Installer.ps1 -AllowDirty` exists only for private test artifacts and is
not an acceptable release path.

Before publication, the verified installer and its checksum are placed alone
in `Wisp-Setup-<version>.zip`. The archive is reopened before promotion; its entry
names, entry count, installer bytes, and inner checksum are validated. A
separate SHA-256 file covers the complete ZIP. The installer, inner checksum,
ZIP, and outer checksum retain verified recovery copies if any destination
cannot be replaced.
GitHub's source ZIP and TAR.GZ are generated from the same release tag.

For the in-application updater, the published release must be neither a draft
nor a prerelease and must be immutable. It must contain
exactly one uploaded `Wisp-Setup-<version>.exe` asset whose GitHub metadata
includes the byte length and SHA-256 digest. Numeric tags must match the
normalized installer version; the exact tag and asset filename define the
allowed initial download URL. Publication retains canonical `vX.Y.Z` tags and
three-part filenames for older-client compatibility, independently of the
display label (for example, Wisp 1.1). This anonymous update path requires
a public repository and public release assets. The local packaging script does
not publish GitHub releases.

The installer job runs the shipped x64 installer on a clean Windows 11 desktop.
The standard `windows-11-arm` runner uses Windows x64 emulation. The release
workflow checks per-application network isolation on Windows 11 before building
the candidate. The installer job installs into a unique
`RUNNER_TEMP` directory, verifies the installed identities and current-user
registration, launches the installed application and waits for the real
`Wisp Setup` window, then closes it within a bounded timeout. The canary seeds a
valid completed-setup record, applies the same package with `/WISPUPDATE`, proves
that settings remain byte-identical and setup is not required again, runs the
real uninstaller, and verifies that the application and uninstall registration
are gone. It refuses to run outside GitHub Actions CI or over existing Wisp user
state. A second isolated canary downloads the previous immutable public installer,
verifies its GitHub asset digest and size, installs it, and invokes its real update
helper against the candidate. It first requires rejection of an incorrect digest
while Wisp remains open, then closes Wisp only after the helper signals a verified
handoff. It verifies upgrade, application restart,
completed setup, saved settings and user-file preservation. It also repeats the
manual reinstall and uninstall checks on the upgraded installation.

The worker verifies that the setup window, the published app and the restarted
app each stay open and responsive for 15 seconds. Closing at first paint can
leave the executable in use when the next installer replaces it. After setup
and again after the restarted app exits, the worker checks for exclusive
read/write access without modifying the file. It waits up to ten seconds for
a sharing violation to clear. Other file errors fail immediately.
The stage log records the window checks and file release times. Both scenarios
retain their stage logs and run with the installed application's outbound access blocked.
The supervisor keeps the worker console hidden and drains both output streams
concurrently. Public diagnostics come from the sanitized stage log.
The installer is not Authenticode-signed; packaging emits a SHA-256 file
beside it.

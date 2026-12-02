[![Watch the Wisp demonstration in Forza Horizon 6](docs/images/wisp-demo-thumbnail.jpg)](https://www.youtube.com/watch?v=RCR6KQ1_OlQ)

<p align="center">
  <strong>A customizable HUD, gameplay clips, tune viewing and lap analysis for Forza Horizon 6.</strong><br>
  Supports Steam and Xbox app / Microsoft Store editions on Windows PC.<br>
<br><strong>This is the only official GitHub repository for Wisp. Downloads from unofficial sources may contain malware. I am not responsible for any loss or damage caused by unofficial downloads. <br></strong>
  
  <a href="https://github.com/Views2k/Wisp/releases/latest"><strong>Download the latest Wisp release</strong></a> ·
  <a href="https://wispoverlay.com/">Official Website</a> ·
  <a href="CHANGELOG.md">Changelog</a> ·
  <a href="docs/HOW-WISP-WAS-BUILT.md">Architecture</a><br><br>
  Support Wisp: <a href="https://ko-fi.com/views2k">Ko-fi</a> ·
  <a href="https://buymeacoffee.com/Views2k">Buy Me a Coffee</a>
</p>

## Wisp 2.7

Wisp 2.7 is a reliability update. Clips keep recording when the graphics card is busy, game audio records on more PCs, Wisp stays open when Windows restarts its desktop display, and updates are checked and installed more dependably.

[Clips](#clips) · [Tune](#tune) · [Lap review](#lap-review) · [Live map and lap delta](#live-map-and-lap-delta) · [Install](#install) · [2.7 release notes](docs/releases/Wisp-2.7.0-release-notes.md)

### Wisp 2.7.8

Wisp 2.7.8 restores Tune readings on the current Xbox app build of Forza Horizon 6 and fixes HUD, Clips and update errors reported from 2.7.7. See the [2.7.8 release notes](docs/releases/Wisp-2.7.8-release-notes.md).

### Wisp 2.7.7

Wisp 2.7.7 adds falling snow to the dashboard and checks Drift Zone scoring curves on newer Forza Horizon 6 builds. See the [2.7.7 release notes](docs/releases/Wisp-2.7.7-release-notes.md).

### Wisp 2.7.6

Wisp 2.7.6 restores Drift Zone angle-bonus guidance on the current Forza build and lets HUD gauges sit against any edge of the screen. See the [2.7.6 release notes](docs/releases/Wisp-2.7.6-release-notes.md).

### Wisp 2.7.5

Wisp 2.7.5 improves automatic update retries, recognizes completed clip requests during recorder shutdown, and adds sleep and lock context to session diagnostics. See the [2.7.5 release notes](docs/releases/Wisp-2.7.5-release-notes.md).

### Wisp 2.7.4

Wisp 2.7.4 reads Forza's own speedometer again on the November 5 Forza build, names the step of a failed tune read, and stops reporting normal shutdowns, slow setup tests and an offline launch as problems.

### Wisp 2.7.3

Wisp 2.7.3 shows a completed update as installed and makes tune read and crash reports more precise. See the [2.7.3 release notes](docs/releases/Wisp-2.7.3-release-notes.md).

### Wisp 2.7.2

Wisp 2.7.2 ships every fix from the 2.7.1 audits: HUD layouts return to the right monitor, a clip that is already saving finishes when Forza or Wisp closes, recording waits for a library save, saved tunes stay readable across reader versions, and updates and diagnostics report what happened. See the [2.7.2 release notes](docs/releases/Wisp-2.7.2-release-notes.md).

### Wisp 2.7.1

Wisp 2.7.1 runs on .NET 10. A gauge image or display driver failure no longer ends Wisp, the setup wizard keeps listening for Data Out, Wisp falls back to the next free UDP port when another app holds its port, and an update that keeps failing stops retrying and points at the full installer. See the [2.7.1 release notes](docs/releases/Wisp-2.7.1-release-notes.md).

### Clips

Enable clipping to keep a rolling recording, then press **Save clip** or your shortcut to keep a moment. Saved clips stay in Wisp, ready to watch or export as MP4. Choose the filename and folder when exporting. For HDR and lossless clips, Wisp first explains the two choices: a compatible SDR H.264 copy for sharing, or the original recording.

| Recording option | Choices |
| --- | --- |
| Clip length | 30 seconds to 5 minutes, in 30-second steps. Default: one minute. |
| Resolution | 360p, 480p, 720p, 1080p, 1440p or 2160p. Default: 1080p. |
| Frame rate | 30 or 60 fps. Default: 60 fps. |
| Compressed video quality | 10–100. Default: 75. |
| Lossless video | Optional, off by default; requires a supported NVIDIA encoder. |
| HDR video | Optional 10-bit HDR on supported NVIDIA hardware. Off by default; normal recording uses SDR H.264, including on HDR screens. |
| Audio | Forza audio by default, or all app and system audio. Microphone input is not recorded. |
| Shortcuts | Separate optional shortcuts to toggle clipping and save a clip. |
| Shortcut sounds | Optional sounds for shortcut results. On by default. |
| Reminders | Dashboard reminders for new clips, on by default. |
| Export folder | Choose a default local folder, or another destination when exporting. |

Clipping is off by default. Turn it off before changing recording settings. It records the screen containing fullscreen or borderless-fullscreen Forza, including the Wisp HUD and anything else visible there. Switching away or minimizing pauses recording and keeps available footage ready to save. Ultrawide and 16:10 recordings keep their proportions with black bars.

Saves contain up to the selected length of available history. Lossless preserves the prepared full-color video after scaling and color conversion; audio remains compressed. It can use substantial storage, and the available history depends on the scene and free space.

Browse saved clips by thumbnail and see which are new, viewed or exported. Saved clips appear first on the Clips page, with recording settings folded below them. Playback waits for **Play**; pause, seek, adjust volume or export from the player. HDR lossless clips prepare a reusable playback copy with visible progress while keeping the original recording.

Search clips by name, date, resolution, frame rate, HDR or lossless. To rename or delete a clip, right-click it, select it and press F2 or Delete, or use the player's buttons. Each name can be used once, and deleting asks first.

![Clips in Wisp 2.6](docs/images/wisp-2.6.5-clips.webp)

### Tune

View the tuning settings fitted to your current car, **including locked tunes**. Save a named setup with a description, open it later in Wisp, or compare saved setups or the current car side by side. Comparisons highlight changed values. Delete saved tunes you no longer need; snapshots attached to runs are kept.

Browse tires, gearing, alignment, antiroll bars, springs, damping, aero, brakes and differential settings. Attach a checked tune snapshot when recording a run to keep its setup with the results.

Open Forza's Tune screen, wait for its performance results, then select **Refresh** in Wisp. The **Performance** category shows braking distance, lateral G, acceleration, top speed, mechanical balance, aero balance and aero efficiency. These results stay with saved tunes and appear in comparisons.

Current-car reading requires **imperial game units**. Saved setups are local snapshots for viewing and comparison, and can be opened with the game closed. Wisp checks for updated Forza support automatically.

![Tune in Wisp 2.6](docs/images/wisp-2.6.5-tune.webp)

### Lap review

Open a saved run in **Runs → Lap review** to inspect the line you drove in **2D or 3D**. The 3D view preserves recorded elevation at the same scale as horizontal distance. Rotate, pan and zoom the map, color it by speed, inputs, G-force, RPM, gear, wheel readings, horsepower, torque or elevation, and follow the selected point in the graph. Choose a section and compare its time, distance and inputs with another lap or a pinned benchmark. Events mark braking, throttle pickup and shifts.

Optional **Shared space** places two laps beside each other with one camera and color scale. Focus either track, move both cursors together or inspect A and B independently, then return to the overview. Resize the map and use **Save PNG** to share the current view and legend. Contact markers distinguish recorded object evidence and saved annotations from possible-contact estimates; they do not identify every collision. [Read the lap-review guide](docs/LAP-REVIEW.md).

![Wisp lap review comparing two recorded laps in Shared space with a common speed color scale](docs/images/wisp-2.6.5-lap-review-shared-space.png)

*Shared space: two recorded laps with one speed color scale.*

Turn on **Save completed laps automatically** to keep laps for later review, grouped by day and car. It uses the timing mode selected in HUD settings while Wisp is running. Choosing Run B takes priority over a compatible pinned benchmark.

### Live map and lap delta

The **live track map** follows your car around the circuit learned from your first full lap. **Lap delta** compares your progress with your session best or previous lap at the same place on the track. Negative means ahead; positive means behind.

Both remain beta features. Enable them in **Appearance → Gauges → Lap delta** and adjust their colors, size and position. Choose Race / Rivals timing, or Time Attack at Legend Island, Hokubu, Soni and Sekibe.

HUD profiles now include driving settings and saved gauge positions. The optional quick tour introduces Clips, Tune, live map, lap delta and lap review.

## Wisp 2.6.1

Fixes for clip recording, playback, exports and Tune reading, clearer error reports, and preparing clips without closing Forza. [Release notes](docs/releases/Wisp-2.6.1-release-notes.md).

## Wisp 2.5.3

A new HUD now starts on Forza's monitor when the game is detected. If your HUD is already saved on the wrong screen, focus Forza once, then use **Reset HUD positions** in Wisp. Saved layouts stay unchanged until you move or reset them. [Release notes](docs/releases/Wisp-2.5.3-release-notes.md).

## Wisp 2.5.2

The HUD keeps working when Forza restarts, telemetry survives oversized packets, and saved runs, reference laps, updates and renderer status behave as shown. [Release notes](docs/releases/Wisp-2.5.2-release-notes.md).

## Wisp 2.5.1

Time Attack attempts now end when Forza ends them, reference laps survive a Wisp restart, and the lap delta panel shows the reference lap's time. The lap overlays redraw only when their content changes, and HUD profiles keep more of your colors. [Release notes](docs/releases/Wisp-2.5.1-release-notes.md).

## Wisp 2.5

Adds **lap delta (beta)**: see how far ahead or behind your session best or previous lap you are, compared at the same place on the track, in races, Rivals and Time Attack. A **live track map (beta)** follows your car around the circuit. Turn both on in Appearance under Lap delta. [Release notes](docs/releases/Wisp-2.5.0-release-notes.md).

## Wisp 2.4.1

Fixes Drift Zone angle-bonus guidance showing **UNVERIFIED BUILD** on Xbox app / Microsoft Store FH6 3.440.853.0 on Windows PC. Clarifies beta shift guidance's supported build in settings. [Release notes](docs/releases/Wisp-2.4.1-release-notes.md).

## Wisp 2.4 performance hotfix

Wisp 2.4 improves analogue needle motion with G-SYNC while Forza has focus. When the main HUD fits on one monitor, it uses a monitor-sized native window. The overlay requests passive composition updates, and needle animation receives telemetry independently of the interface. The update also fixes queued playback, readiness checks, and worker waits, and reuses render command storage and unchanged needle pixels.

[Read the investigation, fixes, troubleshooting and credits](docs/releases/Wisp-2.4.0-release-notes.md). Thanks to [fredemmott for sharing Microsoft's Direct3D-team guidance](https://github.com/OpenKneeboard/OpenKneeboard/issues/677#issuecomment-3250237599) on transparent overlays and variable refresh rate.

### Included from Wisp 2.3.4

Changing the app accent color on another tab no longer crashes Wisp. The dashboard oval returns in the selected color when you switch back. Supplementary gauges stay separate in digital layouts. If an update cannot start, Wisp stays open and shows repair instructions.

**Shift guidance is beta and off by default.** Calibrate each supported combustion car and tune with a rolling full-throttle pull and a confirming upshift. Green, yellow and flashing red stages show the approach to a calibrated RPM target. The beta supports combustion cars on Steam FH6 build **6.440.853.0**. It is not available on the Xbox app / Microsoft Store (Game Pass) edition.

The boost and tire-temperature Appearance preview fixes from 2.3.2 are included.

### Included from Wisp 2.3

**Drift mode** holds the power and torque numbers and needles through brief
combustion-engine power cuts. The numbers pulse in a color you choose, with a
**Flash frequency** slider from **0.5 to 3 Hz**. The default is **1.25 Hz**.

Enable it in **Appearance > Gauges > Engine output > More options** and choose
**Drift cut flash** under **Appearance > Colors**. Drift mode is off by default;
its settings save with HUD profiles. Recorded telemetry and peak readings keep
their original values.

[Read the Wisp 2.3.4 hotfix release notes](docs/releases/Wisp-2.3.4-release-notes.md).

The shared native renderer, smaller attached EV gauges, and Appearance preview
fixes from [Wisp 2.2](docs/releases/Wisp-2.2.0-release-notes.md) are included.

### Gauge sizing from 2.1.1

The four supplementary combustion analogue dials match at 100% and stay aligned when resized.
Power and torque have separate size sliders, boost and tire sizing works while
attached, and a **50–200% G-force meter size** control applies across attached,
detached, and Combined layouts. Previews follow these settings, including saved
gauge sizes and positions.

Wisp 2.1 introduced the power and torque gauges described below.

[Power & torque](#power-and-torque-gauges) · [Dashboard](#dashboard-and-interface) · [Drift gauge](#drift-angle-guidance) ·
[Runs](#a-more-useful-runs-workspace) · [Appearance](#make-the-interface-yours) ·
[Gallery](#gallery) · [Install](#install)

### Power and torque gauges

See live **BHP** and **torque** beside the speedometer, with native-style dials,
needles, peak markers, and peak readouts. Turn either gauge on or off in
**Appearance > Gauges > Engine output**. Attach each one to the speedometer,
or detach it and use **Edit HUD layout** to place it separately. Torque follows
your **Nm** or **lb-ft** preference. [See the gauges in gameplay](#gallery).

Use the separate **Power gauge size** and **Torque gauge size** sliders to resize
each dial. Under **More options**, adjust smoothing and a fixed range for each
car. **Set from this run** uses the peaks Wisp has observed plus 10%; the scale
then stays fixed while driving. After retuning, reset the peaks and make another
pull before setting the range again.

The **Gauge start**, **Gauge middle**, and **Gauge end** colors apply across boost,
tire temperature, power, and torque. Optional colored numbers follow the same
palette. Smoothing defaults to **250 ms**; negative output is hidden unless you
enable **Show negative power and torque**. Recorded telemetry retains its original values.

Fresh installations start with **Native Analogue** and all gauges enabled, with
matching sizes for the four supplementary dials. Updates preserve existing
settings, profiles, tire calibration, and saved runs.

[Read the Wisp 2.1 release notes](docs/releases/Wisp-2.1.0-release-notes.md).

## Dashboard and interface

The dashboard shows a curved tachometer, large speed
and gear readings, and live power and torque. Use **Display mode** as a borderless
dashboard on a second monitor. Fill the screen or resize it to share the monitor
with something else. Press **F11** from Dashboard to switch modes, or **Esc** to leave.
Driver assists distinguish **Disabled**, **Enabled**, and **Active**.

![Wisp dashboard with live RPM, speed, gear, power, torque, and grouped vehicle telemetry](docs/images/wisp-2.0-dashboard.png)

### Drift angle guidance

Add a drift gauge to see your angle and the share of the
Drift Zone angle bonus you are using. The scoring-angle range starts
at **10°** and the angle bonus reaches its ceiling at **59.4°**. A **20–40°** drift
already corresponds to roughly **80–90%** of that maximum angle bonus. Balance
your angle with speed and line while the game is awarding points.


Choose the guidance in **Appearance > Gauges**. Adjust its size and position,
enable dark shading for bright skies, or add a black background with adjustable
opacity. The gauge keeps its ticks and readings without an outer frame.
Below **5 mph ground speed** (about **8 km/h**), it hides the angle, marker, and
bonus so a stationary car on a slope or spinning its wheels does not show
misleading drift guidance.

![Wisp drift gauge showing 43.7 degrees and 92 percent of maximum angle bonus above Forza Horizon 6 gameplay](docs/images/wisp-2.0-drift-gameplay.jpg)

<a id="a-more-useful-runs-workspace"></a>

### Record and compare runs

Record a drive from Dashboard or Runs, or use a recording shortcut. Set a
countdown or timed stop, mark moments while driving, then add a name, tune label,
and notes. Recordings stay on your PC and can last up to ten minutes.

Search saved runs by name or tune label. Names, tune labels, and notes save
automatically, with a **Saving… / Saved** indicator. Switching runs keeps
your pending edits; if saving fails, **Retry** lets you try again.

Select **Show graphs** to open the workspace. **Overview**, **Engine**, and
**Tires & handling** group related measurements. Show or hide graphs, reorder
them, and choose their width. Review statistics as cards or a table. A shared
cursor and selectable time range make it easier to inspect the same moment
across speed, inputs, RPM, power, torque, boost, G-force, and tire temperatures.

Compare two runs overlaid or side by side, with distinct colors and line styles.
Match an acceleration speed range, inspect power and torque against RPM, or
compare tire heat and cornering load. Summaries explain the measured differences
and call out gaps or different starting conditions.

Use **Import runs** for individual `.wisprun` files or a Wisp library ZIP.
**Export all** backs up the library, and **Delete all** has confirmation and Undo.
Use the **Export** menu for a shareable run file or raw CSV, and **Save image**
for a graph report. Imports skip identical runs and reject conflicting duplicates
without overwriting existing data.

<a id="make-the-interface-yours"></a>

### Appearance

Appearance groups **Layout**, **Gauges**, **Colors**, and **Behaviour** beside
the live HUD preview. Set your accent, backgrounds, text, borders, glow,
surface opacity, corner rounding, and spacing. G-force dot and trail colors are
independent, and the G-force meter can be disabled in every layout.

Optional background particles follow your accent or a separate color. Pause or
hide them at any time. The dashboard adds accent lighting and particles along
its rim. Fresh installations use the setup wizard's palette; updates retain your
colors and saved data. Prefer the previous interface? Enable **Use legacy
interface** in **Appearance > Layout**, then restart Wisp.

Common settings stay visible, with detailed adjustments under **More options**.
Click the connection status to check game detection, incoming telemetry, and
HUD visibility. The panel includes help for the current connection state.

An optional quick tour introduces Clips, Tune, live map, lap delta and lap
review. Start from the welcome banner or choose **Replay the quick tour**
in Release Notes.

[Download the latest Wisp release](https://github.com/Views2k/Wisp/releases/latest) ·
[2.6.8 release notes](docs/releases/Wisp-2.6.8-release-notes.md) ·
[Changelog](CHANGELOG.md)

Older interface screenshots retain their original version labels. The gameplay
gallery also shows the 2.1 gauges.

## Wheel-indicated speed

Wisp shows the speed implied by the driven wheels rather than only the car's
ground speed. The difference becomes visible during wheelspin, burnouts,
drifting, lockup, and loss of grip.

FH6 Data Out supplies the local telemetry stream. Wisp learns the effective
rolling radius of the current tires and calculates speed from the driven wheels
for FWD, RWD, or AWD. The result appears in the Windows overlay.

## Features

- [Clips](#clips): save recent gameplay, watch it in Wisp and export an MP4.
- [Tune](#tune): view current settings, including locked tunes, save setups and compare them.
- [Lap review](#lap-review): inspect your line and telemetry, compare sections and save completed laps automatically when enabled.

- Wheel-indicated speed with separate front and rear calibration for staggered
  AWD setups.
- Digital and Analogue Native HUD layouts for combustion and electric cars.
- A live boost gauge for turbocharged and supercharged cars. Digital mode adds a
  rail below the tachometer, while Analogue mode uses a circular dial. Choose a
  maximum from 20 to 200 PSI; the scale and tick marks adjust for PSI or bar.
- PSI or bar readouts, a learned per-car color scale, optional colored pressure
  numbers, attached or detached Analogue placement, a custom three-point gauge
  gradient, and an independent Digital option that uses the stock tachometer material.
- Front and rear tire-temperature gauges for both Native layouts. Digital mode
  uses two markers in one neutral rail with no colored fill, while Analogue mode
  uses two solid-color needles in one dial. Values support Fahrenheit and Celsius.
- Separate power and torque dials with live BHP, Nm or lb-ft,
  peak markers, attached or detached placement, adjustable smoothing, and fixed
  ranges saved per car.
- Live RPM, gear, driver assists, electric power, regeneration, and redline
  state when the installed FH6 build supports those sources.
- Standalone or Native-attached G-force display with a longer motion trail.
- A borderless second-screen dashboard with a resizable Display mode.
- Lap delta against your best or previous lap, and a live track map (both in beta).
- Drift angle and angle-bonus guidance, or a custom target and tolerance.
- Application styling, individual G-force dot and trail colors, and saved HUD
  profiles for HUD and driving settings, gauge colors and positions.
- Local run recording, configurable graphs, overlaid or side-by-side comparisons,
  report images, CSV, shareable run files, and whole-library backup and import.
- Automatic updates that wait until Forza closes and your current work is saved.
- A customizable HUD visibility shortcut, and local debug logging with storage
  limits and ZIP export for issue reports.

## Gallery

Actual Wisp captures with custom colors. Click the 2.1 gameplay image to inspect
the original-resolution HUD. The 2.0 interface captures retain their prerelease
version labels.

<table>
  <tr>
    <td colspan="2">
      <a href="docs/images/wisp-2.1-power-torque-gameplay.webp"><img src="docs/images/wisp-2.1-power-torque-gameplay.webp" alt="Wisp 2.1 in Forza Horizon 6: power and torque dials beside boost and tire temperature, with drift angle guidance at the top of the screen"></a>
      <br><sub>Wisp 2.1: live power and torque alongside the Native Analogue speedometer and Drift Zone angle gauge.</sub>
    </td>
  </tr>
  <tr>
    <td width="50%">
      <img src="docs/images/wisp-2.0-display-mode.png" alt="Wisp borderless Display mode with its curved tachometer and large dashboard readings">
      <br><sub>Display mode for a dedicated screen or a resizable part of your second monitor.</sub>
    </td>
    <td width="50%">
      <img src="docs/images/wisp-2.0-runs.png" alt="Wisp Runs workspace comparing recorded telemetry with different run colors">
      <br><sub>Configurable graphs and comparisons, with a separate color for each run.</sub>
    </td>
  </tr>
  <tr>
    <td width="50%">
      <img src="docs/images/wisp-2.0-appearance.png" alt="Wisp Appearance colors and particle controls beside a live Native Analogue HUD preview">
      <br><sub>Live HUD preview, gauge controls, colors, and application styling.</sub>
    </td>
    <td width="50%">
      <img src="docs/images/wisp-2.0-diagnostics.png" alt="Wisp Diagnostics showing telemetry reception, tire calibration, Native HUD capabilities, and debug controls">
      <br><sub>Live telemetry, tire calibration, Native HUD capabilities, and local debug controls.</sub>
    </td>
  </tr>
  <tr>
    <td width="50%">
      <img src="docs/images/wisp-2.0-profiles.png" alt="Wisp Profiles showing saved HUD layouts and color combinations">
      <br><sub>Saved HUD profiles with their own layouts and colors.</sub>
    </td>
    <td width="50%">
      <img src="docs/images/wisp-2.0-extras.png" alt="Wisp Extras with startup and application update settings">
      <br><sub>Startup behavior and application updates.</sub>
    </td>
  </tr>
</table>

## HUD rendering

To try software rendering for the live HUD, enable **CPU rendering** in
**Diagnostics**. Right-click Wisp's tray icon, choose **Exit Wisp**, then reopen
it to apply the change. CPU mode reuses unchanged dial-background pixels while
the needle and live readings continue updating.

GPU rendering remains the default. CPU mode can increase CPU usage, and Windows
still uses the GPU to compose the overlay. Live HUD gauges share the native
renderer; Appearance previews and the fallback retain WPF rendering.

## Requirements

- Windows 10 or Windows 11, 64-bit.
- Forza Horizon 6 for Windows PC from Steam, the Xbox app, or Microsoft Store,
  with Data Out enabled.
- Set Forza Horizon 6's display mode to **Fullscreen**.

Native process-derived HUD state supports Steam FH6 builds `6.461.691.0` and `6.440.853.0`, and
Xbox app / Microsoft Store PC builds `3.461.691.0` and `3.440.853.0`. Previous bundled maps remain
available for installations that have not updated FH6. See
[Compatibility and Update Safety](docs/COMPATIBILITY.md#current-support) for the
complete bundled-build list and validation rules. Data Out reception and dashboard
calculations remain independent of those contracts. Wisp runs alongside a local
Windows PC installation of the game.

The installer is self-contained, installs for the current user without
administrator access, and includes its .NET runtime.

## Install

1. Download the Windows installer from the [latest release](https://github.com/Views2k/Wisp/releases/latest).
2. Run the installer.
3. Complete the required setup wizard on first launch.

The [release page](https://github.com/Views2k/Wisp/releases/latest) also provides the installer checksum and a ZIP containing the same installer. To verify the download, compare its SHA-256 with the `.sha256` file:

**[WINDOWS POWERSHELL]**

```powershell
$installer = Get-ChildItem .\Wisp-Setup-*.exe | Select-Object -First 1
(Get-FileHash -LiteralPath $installer.FullName -Algorithm SHA256).Hash
```

Compare the result with the value in the adjacent `.sha256` file. The current
installer is unsigned, so Windows may show an unfamiliar-publisher warning.

## Application updates

Starting with 2.6.9, Wisp checks for updates whenever it opens and every 15 minutes
while running, including in the tray. It installs the latest stable release and
restarts automatically after Forza closes and your current recording, export or
unsaved run is finished. **Extras** shows the update status and lets you check
immediately.

Wisp verifies the installer's size and SHA-256 checksum before installation,
then checks the installed version before restarting. Updates preserve completed
setup, saved settings and your local data. If an update needs another attempt,
Wisp shows its status and retries automatically.

## Connect FH6

In **Settings > HUD and Gameplay**:

1. Enable **Data Out**.
2. Set the IP address to `127.0.0.1`.
3. Set the port to `5500`, or to the listener port selected in Wisp.
4. Keep the car moving briefly while the setup wizard validates the stream.

The wizard also confirms the display mode and stock HUD setting before it opens
the dashboard or driving overlays.

## Speed sources

**Wheel-indicated** is the default. Wisp learns effective rolling radius from
clean, straight driving with grip, then enables wheel-indicated speed once the
current tire profile passes calibration.

**FH6 speed** uses the packet's vehicle-speed value directly.
See [Wheel-Speed Model](docs/WHEEL-SPEED-MODEL.md) for the complete
calibration and drivetrain rules.

## Native HUD compatibility

Native HUD layouts start at FH6's bottom-right HUD position. Disable the stock
speedometer to avoid overlap, then use **Edit HUD layout** if a custom display
needs different placement or scale.

The Native provider opens the supported FH6 process with query/read
access only. It does not inject code, hook rendering, call game functions, or
write process memory. Changed or unknown game build identities disable the
affected process-derived state rather than reusing data from another build.

See [Compatibility and Update Safety](docs/COMPATIBILITY.md) for the supported
builds, validation boundary, and update behavior.

<a id="privacy-and-limitations"></a>

## Privacy and compatibility

- Forza sends telemetry to Wisp over the local loopback connection.
- Settings and tire profiles remain in the current user's local application data.
- Wisp sends automatic diagnostics with app health, performance measurements,
  Windows, graphics-driver, display and Wisp configuration details. Recent performance
  context helps investigate failures. Activity summaries include session time,
  estimated distance and speed. Random installation and session identifiers link reports.
  Client and support details expire after 30 days; download history is kept separately.
  See the [privacy details](https://wispoverlay.com/legal/#privacy).
- Wisp checks for Forza compatibility updates automatically.
- Relearn the current tires after changing wheel or tire diameter.

## Build from source

Use a Git checkout and the .NET 10 SDK selected by `global.json`. Building the
native renderer also requires Visual Studio C++ build tools for x64 and a
Windows SDK containing `fxc.exe`; the application build compiles and copies
`Wisp.NativeRenderer.dll` automatically. Python 3.12 or later runs the offline
compatibility-audit tests; CI pins Python 3.14.7. Inno Setup 6 is needed only to
package an installer.

Review the [contribution and permission requirements](CONTRIBUTING.md) before
preparing changes. Installer packaging requires Git and a clean checkout;
a downloaded source ZIP is not sufficient. See [Validation](docs/VALIDATION.md)
for the packaging checks and [Shaders](docs/SHADERS.md) for rebuilding shader
bytecode after HLSL changes.

**[WINDOWS POWERSHELL]**

```powershell
dotnet restore Wisp.sln --locked-mode -p:NuGetAudit=true -p:NuGetAuditMode=all
dotnet format Wisp.sln --verify-no-changes --no-restore --verbosity minimal
dotnet test Wisp.sln --configuration Release --no-restore --nologo --disable-build-servers -m:1 -p:UseSharedCompilation=false
python -m unittest discover -s tools/tests -p "test_*.py" -v
```

To build the self-contained installer:

**[WINDOWS POWERSHELL]**

```powershell
.\installer\Build-Installer.ps1
```

## Documentation

- [Wisp 2.6.11 release notes](docs/releases/Wisp-2.6.11-release-notes.md)
- [Wisp 2.6.10 release notes](docs/releases/Wisp-2.6.10-release-notes.md)
- [Wisp 2.6.9 release notes](docs/releases/Wisp-2.6.9-release-notes.md)
- [Wisp 2.6.8 release notes](docs/releases/Wisp-2.6.8-release-notes.md)
- [Wisp 2.6.7 release notes](docs/releases/Wisp-2.6.7-release-notes.md)
- [Wisp 2.6.5 release notes](docs/releases/Wisp-2.6.5-release-notes.md)
- [Wisp 2.6.4 release notes](docs/releases/Wisp-2.6.4-release-notes.md)
- [Wisp 2.6.3 release notes](docs/releases/Wisp-2.6.3-release-notes.md)
- [Wisp 2.6.2 release notes](docs/releases/Wisp-2.6.2-release-notes.md)
- [Wisp 2.6.1 release notes](docs/releases/Wisp-2.6.1-release-notes.md)

- [Boost Gauge](docs/BOOST-GAUGE.md)
- [Tire Temperature](docs/TIRE-TEMPERATURE.md)
- [Run files and library archives](docs/run-library-format.md)
- [Wisp 2.4 release notes](docs/releases/Wisp-2.4.0-release-notes.md)
- [Wisp 2.3.4 release notes](docs/releases/Wisp-2.3.4-release-notes.md)
- [Wisp 2.3.2 release notes](docs/releases/Wisp-2.3.2-release-notes.md)
- [Wisp 2.2 release notes](docs/releases/Wisp-2.2.0-release-notes.md)
- [Wisp 2.1.1 release notes](docs/releases/Wisp-2.1.1-release-notes.md)
- [Wisp 2.1 release notes](docs/releases/Wisp-2.1.0-release-notes.md)
- [Wisp 2.0 release notes](docs/releases/Wisp-2.0.0-release-notes.md)
- [How Wisp Was Built](docs/HOW-WISP-WAS-BUILT.md)
- [Wheel-Speed Model](docs/WHEEL-SPEED-MODEL.md)
- [Compatibility and Update Safety](docs/COMPATIBILITY.md)
- [Validation](docs/VALIDATION.md)
- [Shader maintenance](docs/SHADERS.md)
- [Contributing](CONTRIBUTING.md)
- [Security Policy](SECURITY.md)

## License and game content

Wisp is proprietary, source-available software. Official unmodified binaries
may be used personally and non-commercially under the
[Wisp Proprietary Source License](LICENSE).

Forza Horizon 6 © Microsoft Corporation. Wisp is an unofficial community
project and is not endorsed by or affiliated with Microsoft.

The Native HUD content under `src/Wisp.App/Assets/Native` is based on publicly
circulated Forza Horizon 6 material. I claim no ownership of Microsoft
Game Content. See [Third-party notices](THIRD-PARTY-NOTICES.md) and the
[Microsoft Game Content Usage Rules](https://www.xbox.com/en-us/developers/rules).

# Changelog

Notable changes to Wisp are recorded here.

## 2.7.9 - 2026-12-24

- With the G-force meter hidden, the native dial stays at the saved edge of your monitor. Turning the meter on keeps both gauges in view.
- After you pause a silent clip and drag the timeline to the end, press Play to restart it.
- Wisp uses an updated decoder for lossless clip thumbnails.
- Automatic app health reports now include feature availability for the native gauge, Drift Zone guidance, shift guidance, Tune reading and Tune performance on each verified game build.

## 2.7.8 - 2026-12-01

- Reading the current car’s tune works again on Forza Horizon 6 build 3.498.592.0 (Xbox app / Microsoft Store).
- When Wisp cannot verify the Tune reader for a game build, it checks for a compatibility update without waiting for the next scheduled check.
- The HUD recovers when Windows restarts desktop composition while a frame is being shown.
- Recording starts on graphics cards that change the video output format before the first encoded frame.
- A recorder failure is reported with its original cause when the recorder closes during a request.
- Starting the update helper by itself no longer replaces the result of an installation that is waiting to be reported.

## 2.7.7 - 2026-11-26

- Winter mode is on by default. Ice-blue snowflakes fall and fade behind the dashboard readouts. Turn Winter mode off in Extras to return to wisps.
- Select Background particles in Appearance to change the color of the active effect. Snowflakes and wisps each keep their own color.
- On newer Forza Horizon 6 builds, Drift Zone angle-bonus guidance turns on when Wisp recognizes the game’s scoring curve.
- Crash reports can name a library that failed to load. Tune reports can identify a failed length or alignment check when reading tune data.

## 2.7.6 - 2026-11-19

- Drift Zone angle-bonus guidance works again on Forza Horizon 6 builds 6.483.970.0 and 3.483.970.0.
- A Center at top button in Drift Angle settings centers the gauge near the top edge.
- HUD gauges can be placed against any edge of the screen.
- A tune that Forza is still loading is read on the next refresh.
- A clip recorder stop is reported once, with its cause.

## 2.7.5 - 2026-11-16

- Automatic updates retry after slow or interrupted downloads and temporarily refused updater launches.
- Update installation waits while Windows is signing out or shutting down.
- Completed clip requests are recognized when the recorder closes immediately afterward.
- Session diagnostics include sleep and lock context and identify the first HUD frame after a window retry.

## 2.7.4 - 2026-11-07

- When Forza's own speedometer is shown, Wisp reads it again on Forza Horizon 6 builds 6.483.970.0 and 3.483.970.0.
- A compatibility check that is still running is shown as checking, not as an unsupported game build.
- A tune read failure report names the check that rejected the car, and a car with an unresolved part level is read as an incomplete snapshot instead of failing.
- Tune Performance results stay with the current setup while the parts and settings are unchanged.
- The gauge reader waits 250 ms between attempts when the game's own speedometer is hidden.
- On the Microsoft Store build, a HUD window whose host window failed at alt-tab or game attach is rebuilt at the next attach; the report names the failing Windows call.
- A run that ended with a Windows shutdown or sign-out no longer shows a crash card.
- The setup wizard's Data Out test no longer records its 45-second guidance checkpoint as a failed test.
- An update check that runs before the PC is connected is retried after two minutes and not reported as a failure.

## 2.7.3 - 2026-10-27

- An update that installed completely is shown as installed, even when the installer process ends with an error code afterwards.
- A tune read failure report names the step of the tune reader that failed.
- Crash reports name the module where a crash happened, so crashes in Wisp's renderer, the graphics driver or other software loaded into Wisp are tracked separately.

## 2.7.2 - 2026-10-25

- HUD windows move to the monitor their layout was saved on before taking their saved position, so layouts on monitors with different scaling come back on the right screen.
- The gauge update loop stops and says so when one of its passes fails five times in a row, even while the other passes keep working.
- The HUD stays hidden once its update loop has stopped, whichever hotkey or setting asks for it.
- The HUD window and renderer are rebuilt together when the renderer fails while the window is already being retried, and the window is retried when a display or the game changes while it is being updated.
- Boost and tire gauge artwork draws from its real images again as soon as they load after a temporary read failure.
- The analog tire gauge draws the minus sign of a below-freezing temperature.
- A gauge image that is missing or unreadable is reported once and drawn as a placeholder for the rest of the session; an image another program holds is retried.
- Wisp keeps running when a lossless clip's video surface cannot be created; the clip closes with its playback message.
- Recording starts once an automatic lap save or a details save has finished, from the Record button, the shortcut, the countdown or a tune-attached start.
- A run whose final save failed is recovered and listed in Runs at once; recovered runs say "Recovered from the recording's journal".
- Saved tunes and attached tunes stay readable across future versions of the tune reader.
- A saved-runs warning is shown with the action it belongs to; the next refresh starts clean.
- Leftover recording files that hold nothing to recover are removed.
- Export all exports every saved run that can be read and reports how many unreadable files were kept in place.
- Tune performance distances show in metres and top speed in km/h when Wisp is set to km/h; the game's 60 and 100 mph benchmarks keep their names.
- The Tune page says plainly that tune reading needs imperial game units when Forza uses another unit system.
- After a Forza update, the Tune page says that tune reading is waiting for a compatibility update, which Wisp checks for automatically.
- A tune read interrupted by a car or session change reports the change and asks for a refresh.
- A clip that is already saving finishes when Forza closes, the display changes, clipping is turned off or Wisp closes.
- Clip recording stops within its time limit on slow drives instead of reporting a recorder failure.
- The Clips page shows the state of the clip shortcuts after a clip-recording pause is lifted.
- When the saved UDP port could not be bound at startup, applying a corrected port in Connection finishes starting the HUD, hotkeys, Runs and Clips.
- The setup wizard's port guidance reads as written.
- The packet-rate display and listener restarts stay on schedule after the PC clock is set back.
- Automatic download attempts stop after three failures for the same release, and the update card points at Update and the full installer; a newer release gets fresh attempts, and a PC without a connection waits instead of spending an attempt.
- Running the full installer by hand over an existing installation keeps the completed setup.
- An update whose automatic restart fails is recorded as installed; the next launch runs the new version.
- A completed update's staged installer is deleted at the next launch.
- A connection report names the telemetry listener failure even after the automatic restart brought the listener back.
- Delete local logs removes native fault records as well.
- The latest native fault is recorded, so the one that ended Wisp is the one the next launch reports.
- A Windows shutdown that ends Wisp is classified from the Windows stop record when Wisp's own shutdown notice is unavailable.

## 2.7.1 - 2026-10-24

- Build on .NET 10 and ship the .NET 10.0.13 runtime and Windows Desktop runtime; .NET 8 support ends on November 10, 2026.
- Report a gauge image that fails to load and draw it transparent instead of closing Wisp.
- Ignore a visibility update for a gauge window that was already closed instead of closing Wisp.
- Draw the dashboard in software on the launch after a render thread failure ended a run; the HUD and clips keep using the graphics card.
- Explain how to exclude Wisp in RivaTuner Statistics Server while its hooks are loaded inside Wisp.
- Build the HUD renderer again after the graphics device is removed, reset or hung.
- Keep the setup wizard's Data Out test listening with repeated guidance instead of giving up after 45 seconds.
- Listen on the next free UDP port when another app holds the saved one at startup, and say which port to set in Forza.
- Wait for the network before the first update check when Wisp starts with Windows.
- Stop automatic update attempts after three failed handoffs for the same release and point at the full installer.
- Record a Windows shutdown or sign-out as a close request from a window on its own thread, and classify a shutdown that ended a run as Windows ending it.
- Show the game unit code Forza reports on the Tune page when it is not imperial.
- Report a failed pass of the gauge update loop and keep going; stop the loop after five failures in a row and say so.
- Restart the telemetry listener after an unexpected socket error, up to five times with growing delays.
- Back up settings on every save and restore the last good copy when the file cannot be read.
- Record a stalled dashboard thread and its length in the run's diagnostics.
- Add crash breadcrumbs for HUD show and hide, tune reads, update handoffs and listener restarts.
- Say that Wisp and Forza must run at the same privilege level when the game process denies access.
- Name the process holding a locked program file in the local report.
- Report a feature-control policy Wisp rejected or could not keep as its own diagnostic, instead of an unclassified failure report.
- Report a current tune Wisp could not read as a tune read failure in diagnostics, instead of an export validation failure.
- Report an update that could not be staged on this PC on the update card instead of closing Wisp when it is confirmed.
- Keep the dashboard open and report the failure when a HUD window or the feature-control client cannot start, or the runtime start fails.
- Report a background startup task that fails as soon as it fails.
- Look up the process holding a locked program file off the dashboard thread.
- Save one report per minute for a recovered failure that repeats, so other failures keep their place in the crash store.
- Return the dashboard to the graphics card two weeks after a render thread failure switched it to software drawing.
- Place HUD windows again after a monitor is unplugged, turned off or changes resolution: at their saved layout when there is one, otherwise inside the nearest display.
- Finish setup after a Data Out test that listened for more than 45 seconds before the car moved.
- Show the port Wisp listens on after a port fallback, and treat a port Windows reserves as taken.
- Give a newer release automatic install attempts after an earlier release failed its handoff three times.
- Report a connection lost while reading the release service or downloading the installer as a connection failure.
- Start update checks and automatic installs after the setup wizard has finished.
- Close within seconds when a shift capture or a tune read is still open, instead of waiting ten seconds and ending the process.
- Report a disposal that failed at exit instead of ending the process silently.
- Withdraw the Windows shutdown intent when Windows cancels the shutdown, and count a shutdown as ending the run only within 90 seconds of its last checkpoint.
- Keep the clipping preference when the recorder could not be started at launch, and start it again when a pause is lifted.
- Hide the HUD when its update loop stops, retry the HUD window when a display or the game changes under it, and keep retrying the renderer while the driver restarts.
- Show a gauge image again after a temporary read failure instead of leaving it transparent, and report the failure once a minute.
- Allow the HUD on spanned desktops wider than 8192 pixels.
- Keep an unreadable settings file beside the restored copy, and write the restored copy back once.
- Close a notice or a published banner without bringing another one back.
- Keep startup failure reports classified, and name the operation in repeated recovered-failure reports.
- Start recording after a pending name or notes save instead of refusing the shortcut or the countdown.
- Keep a run recorded while the PC clock was ahead readable after the clock is corrected.
- Remove a run's unsaved details draft together with the run.

## 2.7.0 - 2026-10-21

- Keep clip recording going when the graphics card is busy instead of restarting every few seconds; clips stay in step with the game and its audio.
- Keep a slow drive from holding up clip recording.
- Record game audio in clips on PCs where recording previously stopped with an audio capture error.
- Keep Wisp running when Windows restarts its desktop display, for example after a graphics driver reset; the HUD restores its transparent overlay on its own.
- In circuit races started from the grid, learn the first lap from the start line: the track map follows the car on that lap, the lap delta appears on the next lap, and saved laps include it.
- Stop automatic update attempts when this copy of Wisp cannot update itself automatically, and show how to install the update with the full installer from wispoverlay.com. Install update remains available from the dashboard.
- Make update checks more dependable on shared internet connections and during network outages.
- Make diagnostics tell a Windows power loss or system crash apart from a problem in Wisp.
- Give crash reports time to include Windows crash details when Windows is slow to respond right after sign-in.
- Report game access and compatibility problems once per game session.

## 2.6.13 - 2026-10-17

- Keep the HUD renderer running when a native graphics allocation fails; report the failure and restart the renderer instead of closing Wisp.
- End the process at once when a shutdown wait expires instead of finishing the shutdown under a worker that is still inside a driver call; the next run reports an incomplete shutdown rather than a crash.
- Show the update repair instructions once and stop automatic update attempts for the session when the update helper is missing. Install update remains available from the dashboard.
- Report the drift gauge setting in environment snapshots.
- Crash reports name the faulting module, its version and offset, and include the call stack Wisp captured at the fault.

## 2.6.12 - 2026-10-16

- Add Prioritize HUD updates on the GPU, a HUD setting that is off by default so the game keeps the GPU; turn it on to give HUD updates priority when the GPU is under heavy load.
- Keep tune performance results with the current tune after leaving Forza's Tune screen, as long as the car, parts and settings are unchanged.
- Report feature pauses from Wisp Tools when they apply and when a policy is rejected or cannot be cached.
- Let Chat with Views messages carry a subject.
- Complete application exit promptly even when a renderer thread is busy.
- Report clip action problems on the Clips page and allow a retry.

## 2.6.11 - 2026-10-15

- Chat with Views in a compact popup with a chronological message history, replies and earlier messages.
- Keep your draft when reopening chat and retry a message safely if its delivery is interrupted.
- Review optional recent diagnostics before attaching them to a message.
- Keep available updates visible and actionable on the dashboard while preserving announcement dismissal and expiry.
- Improve update progress reporting through the restart into the new version.

## 2.6.10 - 2026-10-14

- View Forza's braking distances, lateral G, acceleration, top speed and balance measurements in Tune. Save performance results with a tune and compare them side by side.
- Pause Clips after three failed recording attempts and show how to re-enable recording. Keep normal resolution changes separate from recording failures.
- Include the graphics adapter selected for capture and encoding in copied Clips error details.

## 2.6.9 - 2026-10-14

- Check for updates on launch and every 15 minutes. Install and restart automatically after Forza closes and current recordings, exports and unsaved runs are finished.
- Add a Maximum boost slider from 20 to 200 PSI, with matching scale labels and tick marks in PSI or bar. Save the maximum with settings and HUD profiles.
- Refresh news and announcements about every 30 seconds.
- Improve Forza build and storefront identification in compatibility reports.
- Allow temporary feature pauses for specific Forza builds or graphics-hardware groups, with automatic expiry.

## 2.6.8 - 2026-10-12

- Dismissible dashboard announcements have a close button. Your choice is remembered when Wisp restarts.
- New or changed announcements appear again.
- Temporary feature pauses preserve your settings and show a reason beside affected controls.
- Features become available again when the pause ends.

## 2.6.7 - 2026-10-11

- Improved diagnostic details for Clips, Tune, saved data, settings, updates and the HUD.
- Preserve recent health measurements after an interrupted session and match reports to the originating run.
- Distinguish requested shutdowns, Windows shutdowns and update restarts when recovering the previous session.

## 2.6.6 - 2026-10-11

- Add News and feedback in Extras for Diagnostics, Suggestions and Feedback, with a message preview and confirmation reference. Accept one message per day and show when another can be sent.
- Use a live API for automatic diagnostics, combining app health, performance measurements, configuration details and recent failure context to help investigate issues.
- Include session time, estimated distance, average speed and peak observed speed in activity summaries.
- Refresh A note from Views, news, known issues and troubleshooting automatically. Show temporary dashboard announcements and restore the automatic update notice when they end.
- Improve spacing in the unexpected-shutdown notice.

## 2.6.5 - 2026-10-07

- Add an optional 3D lap-review map with recorded elevation and mouse controls for rotation, pan and zoom. Keep the existing 2D view.
- Add Shared space to compare two lap maps with the same color scale, focus either lap and move their cursors together or independently.
- Add power and torque channels, a color legend, contact markers and PNG export. Distinguish recorded object contacts from estimated possible contacts.
- Move lap-position controls above the map and add a resizable map area with a camera reset button.

## 2.6.4 - 2026-10-06

- Improve HUD and Tune compatibility with Forza updates.
- Fix Drift Zone angle-bonus guidance on the latest Forza builds.
- Show ANGLE ONLY on the drift gauge when bonus guidance is unavailable.
- Add a GitHub star reminder, shown when you open Wisp and once a day while it stays open. Close it with X.

## 2.6.3 - 2026-10-05

- Restore the HUD and Tune reading after the latest Forza update.
- Recheck compatibility automatically while waiting for support for a game build.
- Make compatibility status messages clearer and remove repeated text.

## 2.6.2 - 2026-10-04

- Show saved clips first on the Clips page and fold Recording settings below the library, closed by default.
- Rename and delete clips in Wisp from a clip's right-click menu, F2 and Delete, or the player. Deleting asks for confirmation; a clip another program holds open is kept with an explanation, and errors appear beside the action.
- Keep clip names unique, ignoring case and characters that export to the same file name. Store names beside the clip index so earlier Wisp versions can still open the library.
- Search saved clips by name, date, resolution, frame rate, HDR or lossless. Searching and managing other clips keep the open clip playing.
- Explain the compatible copy and the original recording before the save dialog opens for HDR and lossless clips. The dialog offers the chosen format and suggests the clip's name, adding its ID when that file name is already in the folder.
- Show focus outlines only after keyboard navigation, not after clicking.
- Release cursor confinement left by a game and refresh the pointer when Wisp becomes the active app.

## 2.6.1 - 2026-10-03

- Fix the recorder shutdown error that could leave clipping unavailable after closing Forza until Wisp restarted.
- Retry delayed shutdown automatically and resume clipping when Forza is ready. Keep clipping off if it is disabled during recovery.
- Show a loading spinner in the clip player and keep Play and seeking unavailable while the player prepares or buffers. Keep paused clips paused when loading finishes.
- Prepare and reuse compressed HDR playback copies for HDR lossless clips, with visible progress and the original recording preserved. Opening a clip prepares it while Forza stays running.
- Handle small audio-clock differences and recoverable audio discontinuities without resetting the clip buffer. Preserve an established recording when audio is temporarily unavailable after returning to Forza.
- Keep normal recording on SDR H.264 by default, including on HDR screens. Offer optional 10-bit HDR on supported NVIDIA hardware, with an SDR fallback for normal recording when HDR encoding is unsupported.
- Export compatible SDR H.264 copies from HDR or lossless clips, with the original preserved in Wisp. Fix inspection of large lossless sources and provide specific export failure details.
- Remove confirmed deleted clip files from the gallery on refresh or returning to Clips, while retaining temporarily inaccessible files.
- Dismiss Clips dashboard notices, turn off new-clip reminders without hiding recording errors, and remember dismissed unfinished-save notices after restarting Wisp.
- Read compatible Tune databases without requiring an identical database size or upgrade-table contents. Keep structural and current-car checks, and provide Copy details when a read fails.
- Read the live car's Tune values instead of rejecting reads when stored setup data differs, while keeping read stability checks. Explain when a player needs to drive in the open world before refreshing.
- Keep bounded local crash reports with recent performance and operation history. Show Copy crash details on the next launch, and include the reports in Export debug ZIP even when detailed logging is off.
- Recover evidence of unexpected exits on the next launch, distinguishing a matching Windows application fault from an unexplained exit.
- Ignore lap-review cursor keys when no lap points are available.

## 2.6.0 - 2026-10-01

- Save recent gameplay with Clips, watch it in Wisp and export an MP4 with a chosen filename and location. Select 30 seconds to 5 minutes, 360p to 2160p, 30 or 60 fps, quality, audio scope, shortcuts and reminders. Supported NVIDIA encoders also offer lossless video.
- Keep recorded footage and in-progress saves when switching away from Forza. Preserve ultrawide and 16:10 proportions, add optional shortcut sounds and recover unfinished saves.
- View current tuning values, including locked tunes, save or delete named setups, compare saved tunes or the current car, and attach a checked snapshot to a run. Current-car reading requires imperial game units. An unsuccessful optional tune check no longer blocks recording.
- Review recorded laps on the driven line with linked telemetry graphs, section statistics, events and reference-lap comparisons. Save completed laps automatically when enabled.
- Group automatic laps by day and car, and respect an explicit Run B choice before a pinned benchmark.
- Save HUD and driving settings, including gauge positions, in profiles. Preserve first-time Forza-monitor placement and manual placement on other monitors.
- Keep shift-calibration status steady and save measured higher-gear targets independently of missing first-gear coverage.
- Update the feature tour for Clips, Tune, live map, lap delta and lap review.

## 2.5.3 - 2026-09-30

- Place a HUD without a saved position on Forza's monitor when the game is first detected. Do not save the temporary startup position before that detection.
- Make Reset HUD positions move the main HUD to the last detected Forza window's monitor. Existing saved layouts remain unchanged until moved or reset.

## 2.5.2 - 2026-09-29

- Keep the HUD working when Forza restarts while Wisp stays open. When the game closed, Windows cleared the HUD window's owner, and Wisp treated that as a renderer failure that turned the HUD off until Wisp restarted.
- Keep receiving telemetry after a packet larger than 2,048 bytes reaches Wisp's port; it is rejected instead of stopping the listener.
- Save name, tune and note changes to a run imported again after it was removed.
- Remove a run that was imported again after an earlier removal; the earlier recovery copy is kept under its own name.
- Reset reference laps clears them at once, including laps kept from before a Wisp restart and their saved copy.
- Write the latest reference laps before Wisp closes, so they return when Wisp restarts while Forza keeps running.
- Install the version shown when you confirm an update; a newer release found meanwhile is shown for its own confirmation.
- Diagnostics shows a HUD window's renderer failure even while other HUD windows run normally.
- The Runs layout message says Saving layout… until the layout is written, and says when it could not be saved.

## 2.5.1 - 2026-09-26

- End a Time Attack attempt, as Forza does, when the car stays stopped for five seconds or, once two laps agree on the circuit, stays off it or goes the wrong way for five seconds.
- Keep lap delta reference laps when Wisp restarts or updates while Forza keeps running.
- Show the reference lap's time next to SESSION BEST or PREVIOUS LAP.
- Redraw the lap delta panel and track map only when what they show changes, instead of at the display's refresh rate.
- Save the background particle color, the app border and text colors, and the drift gauge's visibility, size, dark mode and black background in HUD profiles. Profiles saved earlier leave these settings and the lap delta settings as they are; before, a profile from before 2.5 turned lap delta and the track map off and switched Time Attack to race timing.

## 2.5.0 - 2026-09-26

- Add lap delta (beta): a live delta against your session best or previous lap, compared at the same place on the track, with an optional bar. Race and Rivals laps use the game's lap clocks; Time Attack laps at Legend Island, Hokubu, Soni and Sekibe are timed from start-line crossings. Laps continue through pauses and rewinds.
- Add a live track map (beta) that follows your car around the circuit outline built from your first full lap.
- Introduce the new beta features with a one-time Dashboard banner.

## 2.4.1 - 2026-09-25

- Enable Drift Zone angle-bonus guidance on Xbox app / Microsoft Store FH6 3.440.853.0 on Windows PC. Keep native compatibility checks and the existing Steam profile.
- Mark beta shift guidance as unavailable on the Xbox app / Microsoft Store (Game Pass) edition.

## 2.4.0 - 2026-09-23

- Fix the focused-game G-SYNC/VRR needle issue with a monitor-sized native host for the contained main HUD and passive-update requests on overlay windows.
- Animate the analogue needle through an independent DirectComposition worker and device, reusing unchanged needle pixels while preserving blur and layer order.
- Deliver accepted RPM and native-angle history independently of UI publication, with car, scale and session guards. Reduce the minimum analogue playback buffer to 20 ms while retaining adaptive protection.
- Consume queued history before advancing playback after waits, and use the consumption clock for supplementary-gauge updates.
- Fix fractional-timeout reader spinning, startup and replacement-swapchain readiness, occlusion recovery and hidden-window deactivation.
- Reuse render command storage, reduce process-memory diagnostic overhead, and apply opacity handling appropriate to each composition layout.
- Expand motion, wait, build-provenance and passive-update diagnostics. Preserve settings, HUD profiles, tire calibration and saved runs.
- Credit fredemmott for sharing Microsoft's Direct3D-team guidance; include the investigation, earlier CPU-rendering context and troubleshooting in the [2.4 release notes](docs/releases/Wisp-2.4.0-release-notes.md).

## 2.3.4 - 2026-09-21

- Fix a crash when changing the app accent color while the dashboard is on an inactive tab.
- Restore the dashboard oval effect in the selected color when returning to the dashboard.
- Include supplementary-gauge placement and update recovery improvements, preserving settings, profiles and saved runs.
- Add optional **beta** calibrated shift guidance, off by default. Calibration is required for each car and tune; shift targets are still being validated.

## 2.3.3 - 2026-09-21

- Add beta calibration-based full-load shift guidance for supported combustion cars and tunes, using a rolling full-throttle pull and a confirming upshift.
- Compare measured output in adjacent gears and show configurable approach, prepare and flashing shift colors. Require matching calibration and sufficient RPM coverage; distinguish an upper-range target from an acceleration crossover.
- Keep power and torque gauges separate in Minimal, Combined, Box and Native Digital, preserving attachment preferences for Native Analogue.
- Account for the separate G-force meter when placing supplementary gauges by default, and try a side placement when the space above overlaps.
- Give repair instructions for a missing update helper, clean up failed update handoffs without closing Wisp, and ask users to exit a running copy before installation.

## 2.3.2 - 2026-09-20

- Show enabled standalone boost and tire-temperature gauges in the Minimal, Combined and Box Appearance previews, in both app interfaces.
- Match the selected gauge colors, independent sizes and tire-gauge style; fit the preview to the available space and keep speed text visible when scaled down.
- Preserve in-game gauge behavior, Native previews, attachment preferences and saved data.

## 2.3.1 - 2026-09-20

- Allow standalone boost and tire-temperature gauges in Minimal, Combined and Box layouts, including when the saved Native attachment setting is on.
- Disable attachment controls where attachment is unsupported. Preserve the preference when switching back to Native, and keep the Native Digital boost rail unchanged.
- Preserve existing gauge rendering, sizes, colors, smoothing and saved positions.

## 2.3.0 - 2026-09-19

- Add optional Drift mode for the power and torque gauges. Hold both numbers and needles during brief combustion-engine power cuts, with a color pulse on the numbers.
- Add a Flash frequency slider from 0.5 to 3 Hz, defaulting to 1.25 Hz. Preserve the pulse phase when its frequency changes.
- Add a Drift cut flash color in Appearance > Colors. Preserve the numbers' opacity and save the selected color and frequency with HUD profiles.
- Keep recorded telemetry, peaks, signed-output behavior, and EV regeneration unchanged. Drift mode is off by default.

## 2.2.0 - 2026-09-18

- Extend the native renderer to the EV and Digital HUDs, supplementary gauges, G-force meter, and text layouts. Preserve artwork, colors, needle behavior, smoothing controls, and the WPF fallback.
- Store G-force trails in force space so scale changes reproject the whole trail together, and interpolate the displayed dot between telemetry samples.
- Move attached EV tire-temperature, power, and torque gauges closer to the speedometer's right side and reduce their default size. Retain individual size controls and detached placement.
- Share the EV attachment geometry between the live HUD and Appearance preview, and retain enabled detached gauges in the preview through car and tune changes.
- Preserve settings, HUD profiles, tire calibration, and recorded runs.

## 2.1.2 - 2026-09-16

- Bound memory use for colored boost pressure numbers by reusing digit images as colors and pulse opacity change. Preserve their rendered appearance and existing needle behavior.

## 2.1.1 - 2026-09-15

- Align the boost, tire-temperature, power, and torque dials in Native Analogue. At 100% their dial sizes match; rows and columns remain centered when individual sizes differ.
- Give power and torque separate size sliders. Apply boost and tire-temperature sizing while attached as well as detached, and keep the Analogue preview consistent with the HUD.
- Add a uniform G-force meter size slider from 50% to 200%, including attached, detached, and Combined layouts and their previews.
- Preserve saved sizes, HUD profiles, detached positions, tire calibration, and runs. Existing shared power/torque sizing becomes the starting value for both independent controls.

## 2.1.0 - 2026-09-14

- Add independently optional power and torque gauges with native-style needles, live BHP and Nm or lb-ft, peak markers, and peak readouts. Attach each to the speedometer or detach it for separate placement.
- Add gauge size and fixed scale controls in Appearance → Gauges → More options. Remember ranges separately for each car, with an explicit Set from this run action using observed peaks plus 10%. Scales stay fixed while driving.
- Add adjustable smoothing with a 250 ms default, paced numeric updates, and optional negative output. Use the shared Gauge start, middle, and end colors, with optional matching power and torque numbers. Preserve the original recorded telemetry.
- Correct power/torque sample handling so fresh readings with the same game timestamp are retained. Advance the two needles between received samples without extrapolating beyond the latest reading.
- Start fresh installations with Native Analogue and all gauges enabled. Match the four supplementary dial sizes and tighten the power/torque spacing. Preserve existing saved choices.
- Save power and torque visibility, attachment, smoothing, size, and selected ranges in HUD profiles.
- Include the 2.0.1 interface fixes and optional quick tour.

## 2.0.1 - 2026-09-14

### Interface hotfix

- Add an optional four-step tour of the Wisp 2.0 interface, with a dismissible welcome banner and replay from Release Notes. Automatic game-triggered launches remain uninterrupted.
- Keep game-discovery scans off the interface thread and avoid repeated module queries for unrelated window owners when Forza is not detected.
- Correct particle frame pacing near refresh boundaries without removing the animation work limit.
- Keep the dashboard top-speed label inside the oval at wide window sizes, including after leaving Display mode (#71).
- Preserve HUD artwork, saved settings, profiles, tire calibration and runs. This maintenance update stays on the Wisp 2.0 release line and retains .NET 8.0.31.

## 2.0.0 - 2026-09-13

### Dashboard and appearance

- Rebuild the dashboard around a curved RPM scale, large speed and gear readings, power and torque, and grouped vehicle and connection information.
- Add borderless Display mode for a second monitor, with fill-screen and resizable options. F11 switches modes from Dashboard; Escape exits Display mode.
- Group Appearance into Layout, Gauges, Colors, and Behaviour, and enlarge the live HUD preview to use its available space.
- Add application controls for borders, glow, surface opacity, corner rounding, spacing, and text colors. Fresh installations use the wizard palette; existing colors remain unchanged on update.
- Add optional background particles with independent visibility, animation, and color controls. They follow the accent by default and preserve the chosen background color. Add accent lighting and outward-moving particles along the dashboard rim.
- Keep the original interface available through Appearance > Layout > Use legacy interface after restarting Wisp.
- Restore the three colored window controls and move the accent-colored Wisp logo and name to the right of the header. Preserve the connection status position.
- Correct assist labels to Disabled, Enabled, and Active; align RPM ticks; and fix clipped controls, card outlines, Extras spacing, and the disabled saved-run list theme.
- Keep the navigation bar themed while a profile dialog is open instead of turning white (#67).
- Add soft fades at overflowing scroll viewport edges and improve nested scrolling without fading the scrollbars.
- Allow the G-force meter to be disabled in every layout, rename Two boxes to Box, and add independent dot and trail colors that carry with HUD profiles.
- Remove the redundant Setup page. Keep connection help in Diagnostics and use Fullscreen in FH6 setup instructions.
- Add a panel to the connection status with game detection, telemetry, and HUD visibility details and help for the current connection state. Keep the status in place.
- Keep common controls visible and group detailed explanations and fine adjustments under themed More options sections.

### Drift guidance

- Add a separate, movable drift angle gauge with native-style ticks, readable angle and percentage text, and no outer frame.
- Add Drift Zone angle-bonus guidance for the verified Steam FH6 6.440.853.0 executable. The scoring-angle range begins at 10 degrees and its angle bonus saturates at 59.4 degrees; the display includes ordinary 20–40 degree drifts.
- Show the share of maximum angle bonus. Final Drift Zone scores also depend on speed, line, zone activity and scoring eligibility.
- Add Custom target guidance with adjustable angle and tolerance for other builds, including Xbox app / Microsoft Store PC. Drift Zone guidance uses its own verified scoring profile.
- Add dark shading, an optional black background with adjustable opacity, size controls, and position reset.
- Hide the angle, marker, and bonus below 5 mph ground speed (about 8 km/h) in both guidance modes, avoiding misleading angles when stationary on a slope or spinning the wheels.

### Runs

- Automatically save run names, tune labels, and notes with Saving/Saved feedback, recovery drafts, and Retry on failure. Preserve pending edits when switching runs and protect them during export and shutdown.
- Add visible search by run name or tune label and an Export menu for individual run files and CSV.
- Organize graphs into Overview, Engine, and Tires & handling. Combine the overlapping Overview, Acceleration, and Drifting workspaces while retaining saved graph choices.
- Let users show, hide, reorder, and resize graph modules. Arrange cards to use available row space and stack them in narrow windows.
- Add overlaid or side-by-side comparisons and a cards-or-table statistics view. Keep distinct run colors and line styles, the shared graph cursor, selected intervals, and speed-range matching.
- Preserve the open graph workspace when switching Run A and fix the graph customization panel's clipping and scrolling.
- Add multi-file and library ZIP import, Export all, and Delete all with confirmation and Undo. Validate an import before changing the library; skip identical runs and reject conflicting duplicates without overwriting existing data.
- Document the versioned library ZIP format while retaining the existing .wisprun format, report images, CSV, names, notes, tune labels, and markers.

The existing Native HUD artwork, Analogue renderer and optional CPU mode, gauge behavior, tire calibration, profiles, and saved runs are retained.

## 1.2.2 - 2026-09-11

- Keep the main Native HUD stationary when toggling its attached G-force meter.
- Service the bundled .NET 8 runtime to 8.0.31 and build with SDK 8.0.425.

## 1.2.1 - 2026-09-10

- Add an optional **CPU rendering** toggle in Diagnostics for Analogue tachometer lag or hitching. GPU rendering remains the default. Choose **Exit Wisp** from the tray menu and reopen Wisp to apply the change.
- CPU mode can increase CPU usage. Other gauges keep their existing renderers, and Windows still uses the GPU to compose the overlay.
- Reuse unchanged dial-background pixels in CPU mode to reduce repeated drawing work while the needle and live readings continue updating.
- Separate queued telemetry publication time from consumption time so a sample queued during rendering cannot falsely trigger the needle's clock-rewind reset.
- Draw the Analogue HUD once per pending frame, then retry only Present while the queue is busy. Continue consuming telemetry; discard pending pixels when their layout or source becomes invalid, or after occlusion.
- Add bounded, nonblocking debug capture for frame waits, scene building, drawing, buffer mapping, presentation results and retry delays. Exports identify the active rendering mode and separate the native wait from its surrounding checks, with timings for each CPU-side operation.
- Preserve the existing artwork, needle interpolation, HUD settings and Record and Compare Runs features.

## 1.2.0 - 2026-09-09

- Record drives locally from Dashboard or Runs, with optional shortcuts, a start countdown, timed stops and markers for moments to review.
- Review measured findings, readable charts and selected-interval statistics inside Wisp. Open all eight graph views from one Show graphs button.
- Compare two saved runs over time or through a shared speed range, including starting-condition differences and capture gaps. Separate run colors and line styles carry through graphs, legends, markers and exported images.
- Inspect power and torque against RPM with gear and throttle filters, a G-force plot, or front/rear tire-temperature changes.
- Export a readable report image, raw telemetry CSV, or a Wisp recording that can be imported for comparison.
- Keep raw run capture and post-run analysis separate from the live HUD renderer and preserve existing HUD profiles.

## 1.1.4 - 2026-09-08

- Move the live combustion Analogue HUD to a dedicated Direct3D11 and DirectComposition renderer to address tachometer stutter while Forza is focused.
- Keep the original gauge artwork, native needle angle and blur, and existing playback timing. Digital and electric HUDs and Appearance previews continue using WPF.
- Keep the Analogue tach rendering through HUD resizes, fixing a stalled, misplaced or clipped speedometer after toggling the attached G-force meter.
- Correct RPM fallback motion blur to use FH6's combustion needle shutter calculation when native needle data is unavailable.
- Include telemetry, native needle source, and render-submission timing in local debug exports, grouped by logging period to help investigate remaining smoothness reports.

## 1.1.3 - 2026-09-08

- Add the reviewed native HUD map for Xbox app / Microsoft Store FH6 `3.440.853.0` on Windows PC, retaining Store `3.430.771.0` and the existing Steam maps.
- Retain the signed compatibility-map update path from 1.1.2, including exact Store identity checks, atomic installation, and offline reuse for reviewed maps within the supported reader.
- Add an optional **Show vacuum pressure** toggle in Appearance > Boost, using negative pressure reported by FH6.
- Let the existing boost-gauge visibility toggle show a stationary zero gauge on naturally aspirated cars. The gauge is for combustion cars. Require positive boost before enabling pressure readings; after detection, the option follows negative telemetry at idle and cruise.
- Support vacuum in Digital and Analogue gauges, attached and detached layouts, and the Appearance preview in PSI or bar.
- Extend the enabled gauge range to -20 through 70 PSI or -1 through 5 bar, with a zero marker on the Digital rail.
- Keep the option off by default and save it with settings and HUD profiles. Existing settings and profiles leave vacuum disabled.
- Check for application updates every time Wisp opens and every 24 hours while it remains running, when automatic checks are enabled. A recent check from a previous launch no longer suppresses the startup check.
- Preserve an available-update banner if a later automatic refresh fails. Downloads and installation still require confirmation.

## 1.1.2 - 2026-09-07

- Add the native compatibility map for Steam FH6 `6.440.853.0`, retaining the previous Steam and Store maps.
- Enable signed compatibility-map updates with bounded multi-build bundles, atomic cache installation, offline reuse, and revision protection.
- Select future reviewed Store maps by their actual Windows package identity while preserving origin, path, image, and reader guards.

Future changes to the reader's supported native structures or semantics can still require an application update.

## 1.1.1 - 2026-09-06

### Added

- Native HUD support for the Xbox app and Microsoft Store Windows PC edition of FH6, build `3.430.771.0`. Steam build `6.430.771.0` retains its existing compatibility path.

### Fixed

- Validate the supported Store build using its Windows package identity and bounded loaded-image checks when the protected executable cannot be opened for a file hash.
- Recognize the supported Store executable's Windows path aliases only after confirming both paths identify the same file. No administrator access, permission changes, or game modifications are required.

HUD settings, profiles, tire calibration, and speed-smoothing behavior are unchanged from 1.1.

## 1.1.0 - 2026-09-06

Wisp 1.1 maintenance release.

### Fixed

- Remove expired local debug-log segments before export, including after logging has stopped. Existing exported ZIPs are not deleted.
- Confirm profile saves only after successful persistence, retaining retry support on failure.
- Include drivetrain and calibration revision when deciding whether calibration needs saving.
- Use monotonic elapsed time for telemetry freshness and retain release details on update retries.
- Honor speed smoothing during large wheel-speed changes, and prevent release-history version labels from clipping.

### Maintenance

- Bring update, retention, boost, and developer documentation into line with the application; clarify older screenshots and link current downloads.
- Organize detailed release notes and document shader regeneration.
- Match setup's particle background to the website and smooth out banding in faint gradients.
- Accept shortened stable release versions while preserving numeric installer identity and verification.

## 1.0.12 - 2026-09-04

### Improved

- Local debug reports correlate telemetry reception and processing, dispatcher delay, native-data freshness, composition callbacks, focus transitions, and Wisp CPU/memory usage. Background collection continues when the UI stalls.
- Diagnostic summaries include observation times, supporting measurements, the likely affected component, uncertainty, and a next step. Menus, hidden overlays, and ordinary disconnection are not treated as rendering faults. Collection remains local, opt-in, and bounded.

### Fixed

- Recover native race providers whose secondary local-provider flag is cleared, while retaining validated contracts and a unique live car/RPM match.
- Remove the outer outline from the update confirmation dialog.

## 1.0.11 - 2026-09-04

### Maintenance

- Mapped my previous build-author alias to Views2k for repository tools that support author aliases.
- Updated the application and installer version to 1.0.11. Application behavior is unchanged from 1.0.10.

## 1.0.10 - 2026-09-04

### Added

- Added smoothed live torque to the Wheel Speed Ready card, with Nm and lb-ft units.
- Added session top speed, peak power, and peak torque, with one reset action and automatic reset when the car changes.
- Added an update-available Dashboard banner and an optional startup check limited to once every 24 hours. Downloads and installation still require confirmation.
- Added a customizable global shortcut for showing or hiding the overlay.
- Added bounded local debug logging with 24-hour automatic expiry and a ZIP export intended for GitHub issue reports.
- Added one continuous color editor for the app accent, background surfaces, HUD border, three gauge-gradient colors, and traction hook cue.
- Added named HUD profiles for complete visual combinations without changing tire calibration, placement, telemetry, startup, update, or debug settings.
- Added in-app release notes and a direct GitHub star shortcut.

### Changed

- Update confirmation now shows the short summary supplied by the matching GitHub release before a download begins.
- Consolidated the previous color choices into a themed element list and large focused editor with saturation, brightness, opacity, direct wheel selection, and exact color input.

### Fixed

- Preserved detached boost and tire-temperature positions across restarts and updates, including secondary-display placements.
- Preserved the correct placement when a HUD profile changes layouts or switches between Native Digital and Native Analogue.
- Included the selected torque unit when saving and applying HUD profiles.
- Prevented expired native tachometer samples from interrupting the smooth RPM fallback during a reader stall.
- Kept color-wheel selection independent from slider adjustments and made every point in the wheel selectable.
- Kept very dark background colors visible and editable while maintaining readable surfaces.
- Restored the traction-loss hook cue across Native HUD styles and cleared stale slip evidence after stopping.
- Prevented simultaneous debug-log actions from waiting indefinitely.
- Prevented a failed telemetry-listener start from leaving UI callbacks running.
- Removed the duplicate profile-save action and simplified the profile confirmation dialog.
- Styled the local debug logging control consistently with the rest of Wisp.

## 1.0.8 - 2026-09-03

### Added

- Added a PSI or bar setting for boost pressure. The selected unit applies to Digital and Analogue gauges, attached and detached layouts, and the Appearance preview.

## 1.0.7 - 2026-09-03

### Fixed

- Decoupled live HUD telemetry delivery from WPF presentation callbacks so background compositor throttling cannot stall Wisp's HUD state.
- Smoothed and rate-limited the dashboard horsepower readout so rapidly changing power telemetry remains readable without altering raw power data.
- Fixed native tachometer source discovery across race/menu transitions so stale unrelated local-player HUD sources cannot invalidate the active car's tachometer state.
- Refreshed gallery image identities so browsers do not reuse stale 1.0.5 screenshots.

## 1.0.6 - 2026-09-02

### Fixed

- Fixed the speed-smoothing control being ignored by Native HUD layouts.

## 1.0.5 - 2026-09-02

### Added

- Added a boost gauge for confirmed turbocharged and supercharged cars. Native
  Digital uses a slim rail below the tachometer, and Native Analogue uses a
  0 to 70 PSI dial with 5 PSI ticks and a centered two-digit readout.
- Added independent PSI-number color controls, attached or detached Analogue
  placement, Analogue size control, fifteen boost palettes, and a stock
  no-color style.
- Added an independent Digital boost stock-material option that reuses the
  native tachometer's neutral fill and marker shader without changing the
  shared Analogue and tire palette.
- Added the boost gauge to the Appearance HUD preview so its layout, palette,
  readout color, and attachment state can be reviewed without running FH6.
- Added a tire-temperature gauge to both Native layouts. Digital uses one rail
  with separate front and rear markers. Analogue uses a compact dual-needle
  dial with exact front and rear readings.
- Added Fahrenheit and Celsius tire-temperature display, palette-aware solid
  distinct front/rear needle and marker colors, attachment, and size controls.
- Added a Native HUD attachment option for the G-force meter and included the
  fully attached arrangement in the HUD preview.

### Changed

- Grouped the longer Appearance page into focused sections.
- Restored forward and reverse gear state on electric Native HUD layouts.
- Extended the existing G-force motion trail by half a second.

### Fixed

- Made confirmed boost displays appear with the speedometer instead of waiting
  for sustained positive pressure.
- Kept boost gauges hidden for naturally aspirated and electric cars.
- Prevented attached Digital and Analogue boost displays from clipping their
  overlay windows or covering the stock tachometer.
- Corrected Digital rail spacing, connector alignment, native-style marker
  glow, contained color fill, label alignment, and PSI placement.
- Matched the Analogue PSI number to the needle's current color position.
- Clamped tire-temperature readouts and marker positions to the authored
  50 F to 350 F gauge range.
- Corrected the tire gauge size, label alignment, needle length, needle glow,
  and Digital one-rail composition.
- Removed the small Analogue tire-needle endpoint artifacts and held saturated
  tire markers at the 350 F endpoint without coloring or filling the rail.
- Prevented a transient Native tachometer source mismatch during a fast shift
  or rapid RPM bounce from blanking the stable tachometer texture.

## 1.0.4 - 2026-09-01

### Changed

- Reduced uploaded release files to one versioned installer and one installer
  archive. GitHub's generated source archives remain available.
- Kept application behavior unchanged from 1.0.3.

## 1.0.3 - 2026-09-01

### Added

- Added a short, connected trajectory trail to the standard and Native G-force
  meters. The trail keeps eight meaningful samples, fades and tapers older
  movement, ignores small positional jiggle, and clears when live telemetry stops.

### Changed

- Updated public issue, security-reporting, and release-validation guidance for
  public distribution.
- Aligned public version examples with the current release and used reserved
  example values for sample data.

## 1.0.2 - 2026-09-01

### Changed

- Made the setup backdrop motion visibly dynamic while preserving its grouped
  particle composition and lightweight WPF renderer.
- Kept setup animation running while the visible wizard is inactive, while
  still pausing when hidden, minimized, disabled, or reduced motion is active.
- Added a stable `Wisp-Setup.exe` release asset so the website can always link
  directly to the latest installer without a site update.

## 1.0.1 - 2026-08-31

### Added

- Added an independent HUD border palette for the Combined and Two boxes
  layouts.

### Changed

- Replaced the decorative diamond backdrop in the setup wizard and control
  center with a slower layered particle field.
- Added a CI-generated Appearance capture so public screenshots can be built
  from the reviewed application instead of a hand-edited mockup.

### Fixed

- Accepted the trailing NUL and space padding that Inno Setup 6.7 adds to
  version-resource strings while preserving exact product, description, and
  semantic-version checks.

# Wisp 2.7.8

Wisp 2.7.8 restores Tune readings on the current Xbox app build of Forza Horizon 6 and fixes HUD, Clips and update errors reported from 2.7.7.

[Download the latest Wisp release for Windows](https://github.com/Views2k/Wisp/releases/latest)

## Tune

- Reading the current car’s tune works again on Forza Horizon 6 build 3.498.592.0 (Xbox app / Microsoft Store).
- When Wisp cannot verify the Tune reader for a game build, it checks for a compatibility update without waiting for the next scheduled check.

## HUD

- The HUD recovers when Windows restarts desktop composition while a frame is being shown.

## Clips

- Recording starts on graphics cards that change the video output format before the first encoded frame.
- A recorder failure is reported with its original cause when the recorder closes during a request.

## Updates

- Starting the update helper by itself no longer replaces the result of an installation that is waiting to be reported.

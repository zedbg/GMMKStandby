# GMMKStandby
[![Download](https://img.shields.io/badge/Download-v1.1-orange?style=for-the-badge&logo=github)](https://github.com/zedbg/GMMKStandby/releases/tag/v1.1)
![Platform](https://img.shields.io/badge/Platform-Windows-blue?style=for-the-badge)
![Status](https://img.shields.io/badge/Status-Experimental-yellow?style=for-the-badge)

A Windows tray utility for the wired Glorious GMMK 3 HE 100% ANSI keyboard. It restores the legacy idle timer so the keyboard can turn off its own lighting after inactivity.

**v1.1 · Experimental · Windows x64 · USB 342D:E3DF**

> [!WARNING]
> **Use at your own risk. Review the [source](GMMKStandby.cs), [theme code](Theme.cs) and [build script](Build.cmd) before running them.** This utility communicates directly with your keyboard. Timer changes may persist in flash. Exit the app before a firmware update.

## Preview

![GMMKStandby v1.1](screenshot.png)

[Changelog](CHANGELOG.md) · [Build instructions](#installation-and-upgrade)

Unofficial community utility. No affiliation with or endorsement by Glorious.

## What changes on the keyboard?

This utility adjusts standby timers only. It sends no RGB, key binding,
actuation, profile selection or firmware commands. It does not edit CORE's
database. The keyboard may store timer changes in flash. Applying a timer
also sets both legacy deep timers to 65535 and clears the USB timer fields.
It cannot back up or restore your previous settings.

For a read-only check, keep Auto restore off and choose Read timers.
Apply can send a new timer after confirmation. Auto restore can write a timer
without a further prompt once enabled. Disable it before firmware updates.

## Compatibility and test status

Only one matching wired GMMK 3 HE 100% ANSI (342D:E3DF, MI_02, FFFF:0002,
65-byte feature reports) is supported. A user confirmed two-minute standby
with the 0.8 manual utility on one board with USB firmware 1.03. CORE 2.1.25
showed a saved delay even when all timer fields read zero. Starting CORE
is a suspected trigger. Simultaneous operation, persistence after unplugging
and other firmware versions are unverified. This v1.1 source package has
not been tested on hardware. Check actual behavior on your own keyboard.

## Installation and upgrade

Windows x64 with .NET Framework 4.8 recommended. No admin rights needed.
Exit v1.0 from its tray menu before building. Saved minutes and Auto restore
carry over. If enabled, automatic checks resume immediately on startup.
The recognized v1.0 sign-in entry is migrated to the new executable path.

Extract into a permanent local folder. Exit older utilities. Run Build.cmd
as your normal user. It compiles with .NET Framework and runs offline tests.
Use GMMKStandby.exe thereafter. A second launch points to the tray icon.

## Using the app

1. Keep CORE closed. Click Read timers. BT and Wireless are legacy field
   names even on this wired board. 120 / 120 means two minutes.
2. Select your delay and click Apply to save it. A matching pair skips
   the device write. Only 2 minutes has been tested on this keyboard.
3. Enable automatic restore and sign-in startup separately. Both default
   to off on a fresh install. X and Minimize hide the window. Double-click to open it.
   Right-click and Exit before firmware updates. Disable auto restore before
   deliberately changing standby. Never use another timer tool concurrently.
4. To test, open CORE and let it finish loading. Leave it idle for a minute.
   Look for a verified restore or an unchanged timer in the log. If needed,
   press Read timers. Test actual lighting after keyboard inactivity.

## How it works

A five-second Windows check tracks device presence and Glorious Core.exe.
No periodic HID timer polling. Checks run about 35 seconds after detection,
a CORE process change, enabling auto restore or Windows resume. A very short
reconnect or a settings change within a running process can be missed.
Use Read timers and Apply for manual changes. CORE and this utility cannot
lock each other out of HID. Avoid editing in CORE during a check.
Only the 0x92 timer query and the 0x12 legacy report are used. Automatic
writes require two stable readings of all six timer fields at zero. Zero
can also mean unsupported fields. Unexpected nonzero values are left alone.
No automatic write within three minutes of a write attempt. No timed retries.
An unverified write disables auto restore. Review the log and read again.
Timer writes may persist in flash. Both legacy deep timers become 65535
and USB fields become zero. No automatic rollback or backup. No lighting,
profile or firmware commands. CORE itself can still change device settings.

## Settings and removal

Settings are in HKCU\Software\GmmkStandby10. Sign-in startup uses the
GMMKStandby value under HKCU\Software\Microsoft\Windows\CurrentVersion\Run.
To remove, uncheck both boxes, exit from the tray and delete the folder.
This leaves the current keyboard timer intact.

## Appearance

The window, confirmation dialogs and tray menu follow Windows app mode.
A change can take up to five seconds. Native Windows elements such as
system error dialogs and title bars may vary by Windows build.

---

## Legal Disclaimer

GMMKStandby is an independent, unofficial, non-commercial
community project.

This software is not affiliated with, sponsored by,
endorsed by or supported by Glorious LLC.

All trademarks, product names and brand names belong to
their respective owners and are used solely for
identification and compatibility purposes.

This project does not distribute Glorious CORE,
proprietary firmware or original Glorious software files.

This software is provided "AS IS", without warranty
of any kind, express or implied.

It communicates directly with compatible hardware through
USB HID commands and may modify persistent device settings.

Users are strongly encouraged to review the source code
and compile the application themselves before use.

To the maximum extent permitted by applicable law,
the author assumes no liability for hardware damage,
data loss, configuration changes or other consequences
arising from the use of this software.

**USE AT YOUR OWN RISK.**

## License

This project is licensed under the MIT License.
See the [LICENSE](LICENSE) file for details.

Copyright © 2026 zedbg

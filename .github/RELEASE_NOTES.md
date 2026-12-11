OSCPoint Droid 0.2.0 (was OSCPoint Helper). A Windows tray app for the PowerPoint machine, used by the OSCPoint Rebel Companion module. Pre-release, not yet tried on a real show machine.

- **New name:** OSCPoint Droid (`OSCPointDroid.exe`). OSCPoint Helper's settings are brought over on first run. Existing Companion buttons keep working.
- **Found on the network:** the Droid announces its PowerPoint machine on the local network (Bonjour / DNS-SD, `_oscpoint-droid._udp`), so the OSCPoint Rebel module can list it under "PowerPoint machine (found on the network)". Uses Windows' own service (Windows 10 1809 or later, Windows 11): nothing to install. Turn off with `"Announce": false` in the settings file.
- Unchanged: custom slide shows, go to build, Presenter View notes scroll and text size, VT remaining-time overlay.

Download `OSCPointDroid.exe` below, put it anywhere on the PowerPoint machine and run it. No installer, no .NET needed.

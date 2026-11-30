# BrilhoTray

**A lightweight Windows tray app to select and adjust brightness on DDC/CI monitors.**

[Leia em português](README.pt-BR.md)

BrilhoTray puts a brightness slider next to the Windows notification area. Choose one display to adjust it alone, or select all displays to apply the same percentage to every compatible monitor.

## Features

- Select one display individually or set the same brightness on all compatible DDC/CI displays.
- The slider shows the selected display's current level, or the average when all displays are selected.
- Opens beside the notification area and uses each monitor's reported brightness range.
- Optional Windows startup and desktop shortcuts during installation.
- Self-contained x64 Windows installer; no separate .NET runtime installation is needed.
- Per-user installation; administrator rights are not required.

## Requirements and limits

- Windows 10 or 11, 64-bit.
- External displays need DDC/CI support enabled in their on-screen settings menu.
- Some laptop panels, docks, adapters, KVM switches, and cables do not pass DDC/CI commands. A display that does not respond will be skipped.
- The installer is currently unsigned. Windows may show its standard publisher warning until a release is signed.

## Install

Download `BrilhoTray-Setup-<version>.exe` from the [Releases](../../releases) page and run it. The setup can add an optional startup shortcut. After installation, open BrilhoTray from the Start menu; its sun icon appears in the notification area. If Windows hides the icon, open the tray's hidden-icons menu and drag it into view.

Left-click the sun icon to open the control. Use the list to choose one display or select **All displays (same level)**. Right-click the icon to refresh monitor detection or exit the app.

## Troubleshooting

### A display is missing from the list, or only one display changes brightness

BrilhoTray lists only displays that respond to DDC/CI brightness control. Windows may recognize a display even when DDC/CI is disabled in the display's own settings.

1. Open the display's on-screen menu (OSD) using its physical buttons or joystick.
2. Find **DDC/CI**, usually under **System**, and set it to **On**. Menu names vary by model. On the Acer V226HQL, the path is **Menu → System → DDC/CI → On**.
3. Right-click the BrilhoTray sun icon in the Windows notification area and choose **Refresh monitor detection**.
4. Reopen the control and check that the display appears in the list. **All displays (same level)** applies brightness to every compatible display shown there.

If the display is still missing, check that the monitor and connection (cable, adapter, dock, or KVM) support DDC/CI. Some displays or connections do not pass these commands.

## Build from source

Install the .NET 10 SDK and Inno Setup 6 or 7, then run in PowerShell:

```powershell
./scripts/build.ps1
```

The self-contained application is published to `work/publish/`; the installer is written to `dist/`.

## GitHub releases

Create and publish a GitHub Release with a version tag such as `v1.1.0`. The included GitHub Actions workflow builds the Windows installer and attaches it to that Release.

## License

MIT. See [LICENSE](LICENSE).


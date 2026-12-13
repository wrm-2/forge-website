# FORGE installer smoke test

This test installer is deliberately **not** the FORGE engine. It installs one harmless text file so the Windows install/uninstall experience can be checked before the engine build exists.

## What it does

- Installs `FORGE-Installer-Test.txt` to a user-selectable folder (default: `%LOCALAPPDATA%\Programs\FORGE-Test`).
- Creates a Start Menu shortcut and offers an optional desktop shortcut.
- Registers a normal Windows uninstall entry.
- Reuses the same Inno Setup AppId for in-place reinstall/update.
- Removes only the installer-owned test file and shortcuts during uninstall. Extra files and folders are left alone.

## Build

Install Inno Setup 6 on Windows, then compile `installer-test/FORGE-Test-Setup.iss`. The GitHub Actions workflow does this automatically on pushes to `main` that change `installer-test/**`, runs install/update/uninstall checks on a Windows runner, and publishes the generated `.exe` into `downloads/` for the website button.

## Important

The test package does not contain the FORGE engine, editor, runtime, or production assets. Keep it labeled as a test installer until a real Windows engine build is ready.

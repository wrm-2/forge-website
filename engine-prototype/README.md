# FORGE Desktop Preview

The first Windows desktop application for FORGE. This is currently a branded startup-shell preview, not a functioning game engine yet.

## Startup and sign-in demo

- The welcome screen opens when FORGE launches.
- **Get Me Started** opens the sign-in method screen.
- The sign-in screen has Google and Email options only.
- The Google option opens a sample account picker. Choosing a sample account runs an animated dot sequence and displays a success screen.
- The Email option accepts a demo email address, displays an in-app sample verification message with a generated six-digit code, and validates the entered code before showing the same animated sign-in sequence and success screen.
- No Google accounts are accessed, no real authentication is performed, and no email is sent. The sample email and code exist only inside the running preview.
- The final Continue button is intentionally visual-only.

## Windows installer

The Inno Setup package installs the complete self-contained FORGE application folder per user:

- Default location: %LOCALAPPDATA%\Programs\FORGE.
- Start Menu shortcut is created.
- Desktop shortcut is selected by default and can be unchecked in Setup.
- On the final page, **Launch FORGE** is checked by default.
- The app is listed in Windows Settings > Apps for the current user.
- Updates reuse the same AppId and previous install folder.
- The uninstaller removes FORGE and its shortcuts, not unrelated files or user-created folders.
- PrivilegesRequired=lowest avoids requiring administrator elevation for this per-user install. A standard Windows SmartScreen reputation warning may still appear because this preview is not code-signed.

## Build locally on Windows

1. Install Visual Studio with the .NET desktop development workload, .NET SDK 10.0.106, and Inno Setup 6.
2. Run build.ps1 from PowerShell. The repository global.json pins SDK 10.0.106.

The output installer is ../dist/FORGE-Setup-0.1.3-preview-Windows-x64.exe.

The GitHub Actions workflow uses the pinned SDK, builds a conventional self-contained WPF folder deployment, compiles the installer, installs it on a Windows runner, verifies all app files, shortcuts and uninstall registration, attempts a GUI launch (which may be unavailable in a hosted non-interactive session), tests an in-place update with sample project/settings files, uninstalls it, and checks that user data remains.

## Engine status

This project currently contains the desktop shell only. It has no renderer, scene system, asset importer, scripting system, or game runtime yet.

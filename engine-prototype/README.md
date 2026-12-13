# FORGE Desktop Preview

The first Windows desktop application for FORGE. This is currently a branded startup-shell preview, not a functioning game engine yet.

## Startup experience

- Natural-looking workspace photo on the left, showing a neutral 3D viewport as illustrative artwork.
- The supplied FORGE wordmark is used for the large welcome title.
- **Get Me Started** opens the sign-in choices.
- Google, Discord, and Email remain visual-only options; they do not authenticate or collect credentials.
- Back returns to the welcome screen.

## Windows installer

The Inno Setup package installs the complete self-contained FORGE application folder per user (not a WPF single-file bundle):

- Default location: %LOCALAPPDATA%\Programs\FORGE.
- Start Menu shortcut is created.
- Desktop shortcut is selected by default and can be unchecked in Setup.
- On the final page, **Launch FORGE** is checked by default.
- The app is listed in Windows Settings > Apps for the current user.
- Updates reuse the same AppId and previous install folder.
- The uninstaller removes FORGE and its shortcuts, not unrelated files or user-created folders.
- PrivilegesRequired=lowest avoids requiring administrator elevation for this per-user install. A standard Windows SmartScreen reputation warning may still appear because this preview is not code-signed.

Keep user projects/settings outside the application install folder. The future application should store settings under %LOCALAPPDATA%\FORGE and projects under the user's Documents folder.

## Build locally on Windows

1. Install Visual Studio with the .NET desktop development workload, .NET SDK 10.0.106, and Inno Setup 6.
2. Install Inno Setup 6.
3. Run build.ps1 from PowerShell. The repository global.json pins SDK 10.0.106.

The output installer is ../dist/FORGE-Setup-0.1.1-preview-Windows-x64.exe.

The GitHub Actions workflow uses the pinned SDK, builds a conventional self-contained WPF folder deployment, compiles the installer, installs it on a Windows runner, verifies all app files, shortcuts and uninstall registration, attempts a GUI launch (which may be unavailable in a hosted non-interactive session), tests an in-place update with sample project/settings files, uninstalls it, and checks that user data remains.

## Engine status

This project currently contains the desktop shell only. It has no renderer, scene system, asset importer, scripting system, or game runtime yet. Those need to be added as separate engine modules.

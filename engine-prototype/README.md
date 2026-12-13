# FORGE Desktop — first application shell

This is the first Windows desktop application for FORGE. It is a startup-shell prototype, not a functioning game engine yet.

## Current screens

- A full-height monochrome 3D architectural artwork panel on the left.
- The supplied FORGE wordmark image is used for the large welcome title.
- The welcome screen contains no extra top banner or bottom status labels.
- **Get Me Started** switches to the sign-in method screen.
- Google, Discord, and Email are visual-only options; they do not authenticate, open external pages, or collect credentials.
- A Back control returns to the welcome screen.

## Build on Windows

1. Install Visual Studio with the **.NET desktop development** workload, or install the .NET 10 SDK.
2. Open `FORGE.Desktop.csproj`.
3. Choose `Release` and build/publish for `win-x64`.

Command line:

```powershell
dotnet publish .\FORGE.Desktop.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeAllContentForSelfExtract=true -o .\publish
```

The output executable is `publish\FORGE.exe`.

A GitHub Actions workflow builds `FORGE.exe` on Windows and uploads it as a downloadable build artifact whenever this project changes.

## Next engine milestones

This project currently contains only the desktop shell and UI. It has no renderer, scene system, asset importer, scripting system, or game runtime yet. Those should be added as separate engine modules after the startup flow is established.
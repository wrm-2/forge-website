# FORGE Desktop Preview

The first Windows desktop application for FORGE. This is currently a branded startup-shell preview, not a functioning game engine yet.

## Startup experience

- The left panel displays the supplied monochrome 3D artwork from `Assets/forge-startup-artwork.jpg`. The Windows build checks that this image is embedded in the compiled WPF resources.
- The large welcome title uses the FORGE wordmark.
- **Get Me Started** opens the sign-in options.

## Account sign-in

The app is wired to Supabase Auth:
- Google sign-in opens the system browser and uses OAuth authorization-code + PKCE. Google handles the account chooser.
- Email sign-in sends a Supabase magic link. FORGE receives the browser callback and verifies the returned session with Supabase.
- Access and refresh tokens are kept in memory only for the current FORGE process. Persistent sign-in and automatic token refresh are not implemented.
- No Google client secret, SMTP password, Supabase secret key, or service-role key is included in the desktop app.

**Real sign-in needs one-time setup.** Create a Supabase project, then add its Project URL and publishable key to `%LOCALAPPDATA%\FORGE\auth-settings.json`. Configure Google only if you want Google sign-in. For email, Supabase's built-in testing mailer is limited to authorized organization addresses; custom SMTP is needed to email other users. Leave custom SMTP disabled for the first test. Supabase's default mailer only sends to authorized organization addresses and has a low rate limit. Follow the [beginner setup guide](AUTH_SETUP.md).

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

## Build on Windows

Install Visual Studio with the .NET desktop development workload, .NET SDK 10.0.106, and Inno Setup 6. Then run `build.ps1`.

The output installer is `../dist/FORGE-Setup-0.1.5-preview-Windows-x64.exe`.

The GitHub Actions workflow compiles the WPF application, verifies the artwork resource is embedded, compiles the installer, performs install/shortcut/update/uninstall checks, and publishes the installer as a GitHub prerelease. A hosted runner may not provide a reliable interactive desktop, so it cannot certify a human-visible window launch on every computer.

## Engine status

This project currently contains the desktop shell and authentication wiring only. It has no renderer, scene system, asset importer, scripting system, or game runtime yet.

# FORGE Desktop Preview

The first Windows desktop application for FORGE. This is currently a branded startup-shell preview, not a functioning game engine yet.

## Startup experience

- The left panel uses the supplied monochrome 3D artwork.
- The large welcome title uses the FORGE wordmark.
- **Get Me Started** opens the sign-in options.

## Account sign-in

The app is wired for real Supabase Auth:
- Google sign-in opens the system browser and uses OAuth authorization-code + PKCE. Google chooses the account in its own browser page.
- Email sign-in sends a real one-time code through Supabase Auth and verifies it with Supabase.
- The app never creates its own email code and never displays the real code in the application. Access and refresh tokens returned by Supabase remain in memory for the current FORGE process only; persistent sign-in and automatic token refresh are not implemented yet.
- No service-role key, Google client secret, SMTP password, or other server secret is included in the desktop app.

**External setup is required before real sign-in will work.** Configure a Supabase project, Google provider, email OTP templates, and custom SMTP. Then place the Supabase Project URL and publishable key in `%LOCALAPPDATA%\FORGE\auth-settings.json`. See [AUTH_SETUP.md](AUTH_SETUP.md).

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

The output installer is `../dist/FORGE-Setup-0.1.4-preview-Windows-x64.exe`.

The GitHub Actions workflow compiles the WPF application and installer, performs install/shortcut/update/uninstall tests, and publishes the installer as a GitHub prerelease. The hosted runner cannot provide a reliable interactive desktop, so a successful package test does not certify a human-visible WPF launch on every computer.

## Engine status

This project currently contains the desktop shell and authentication wiring only. It has no renderer, scene system, asset importer, scripting system, or game runtime yet.

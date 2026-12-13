# FORGE account sign-in setup

The desktop client is wired to Supabase Auth for real Google OAuth and real email one-time-password verification. It does not use a service-role key, Google client secret, or SMTP password.

## 1. Create a Supabase project

Create a Supabase project and copy:
- Project URL
- Publishable key (the newer `sb_publishable_...` key) or legacy `anon` key

Never use a `service_role` key in FORGE.

On the Windows computer, create this file:

`%LOCALAPPDATA%\FORGE\auth-settings.json`

Use this shape:

```json
{
  "SupabaseUrl": "https://YOUR-PROJECT-REF.supabase.co",
  "SupabasePublishableKey": "sb_publishable_YOUR_KEY"
}
```

FORGE creates a blank template at that path the first time a user presses a sign-in option. Restart FORGE after adding the values. The same values may alternatively be supplied through the environment variables `FORGE_SUPABASE_URL` and `FORGE_SUPABASE_PUBLISHABLE_KEY`.

## 2. Enable Google sign-in

1. In Google Cloud Console, create an OAuth client for a **Web application**.
2. In the Google OAuth client, add the Supabase callback URL shown on the Supabase Google provider page. It normally looks like `https://YOUR-PROJECT-REF.supabase.co/auth/v1/callback`.
3. In Supabase Dashboard → Authentication → Providers → Google, enable Google and enter the Google client ID and client secret.
4. In Supabase Dashboard → Authentication → URL Configuration → Additional Redirect URLs, add:

   `http://127.0.0.1:*/auth/callback/`

The desktop app launches the system browser, uses an authorization-code + PKCE flow, listens only on a temporary loopback port, and exchanges the returned code with Supabase. Google account selection and consent are handled by Google's own page. The Google client secret stays in Supabase; it must never be placed in the EXE or the local FORGE settings file.

## 3. Enable real email codes

1. In Supabase Dashboard → Authentication → Providers → Email, enable email sign-in and keep email confirmation enabled.
2. In the **Confirm sign up** template and the **Magic Link** template, use the HTML from `auth/email-otp-template.html`. The `{{ .Token }}` placeholder makes Supabase send a one-time code rather than a magic link.
3. Configure a custom SMTP provider and verified sender domain in Supabase Dashboard → Project Settings / Authentication SMTP settings. The default Supabase mail service is intended for testing and only sends to authorized team addresses; it is not a public production mail service.
4. Set the OTP expiry and rate limits in Supabase Auth settings to values appropriate for the project.

The app calls Supabase's `/auth/v1/otp` endpoint to send the code and `/auth/v1/verify` to verify it. The code itself is never generated or shown by the desktop app.

## 4. Current limitations

- Account authentication is real once the Supabase project, Google provider, SMTP sender, and local public settings are configured.
- Access and refresh tokens returned by Supabase are kept in memory for the current FORGE process only. Persistent sign-in and automatic token refresh are not implemented yet.
- The final green Continue button is still visual-only, as previously requested.
- This desktop project is still a startup shell; it is not yet the 3D game engine/editor.

Do not put Google client secrets, SMTP credentials, Supabase service-role keys, or other server secrets in the desktop app, its installer, or the public GitHub repository.

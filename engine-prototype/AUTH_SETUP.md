# FORGE sign-in setup — beginner instructions

## Do I have to do this?

**Only if you want real account sign-in.** The welcome screen and the rest of the desktop preview can be opened without configuring sign-in. But the Google and Email buttons cannot authenticate anyone until FORGE is connected to an account service.

FORGE currently uses **Supabase Auth** for that connection. You set up one Supabase project for FORGE, then add its public Project URL and publishable key to each Windows computer that runs FORGE.

You do not need to do every part below at once:
- To test **Email sign-in**, complete Parts 1–3.
- To test **Google sign-in**, complete Parts 1, 2 and 4.
- To test both, complete all four parts.

For your first test, leave Supabase's custom SMTP switch turned off. Its built-in testing mailer can send only to authorized email addresses belonging to your Supabase organization, and it has a low sending limit. To let normal users receive sign-in emails later, you will need a custom email sender (Part 3B).

---

## Part 1 — Create the FORGE account project

1. Open the [Supabase Dashboard](https://supabase.com/dashboard).
2. Sign in and choose **New project**.
3. Choose an organization, enter a project name such as **FORGE**, choose a database password, and select a region.
4. Save the database password somewhere safe. FORGE does not use this database password.
5. Create the project and wait until Supabase finishes setting it up.
6. Open the new FORGE project.

This is the one-time project setup. You do not create a separate Supabase project for every FORGE user.

## Part 2 — Copy the two values FORGE needs

1. In the Supabase project, click **Connect** near the top of the dashboard.
2. Find the **Project URL** and copy it. It looks like `https://your-project-ref.supabase.co`.
3. Find the **Publishable key** and copy it. The newer key starts with `sb_publishable_`. You may also see the older `anon` public key; that is accepted too.
4. Do not copy a key named `secret` or `service_role`.

If you cannot find the values in the Connect window, open **Project Settings → API Keys**. Supabase lists the Project URL and keys there.

### Put those values on your Windows computer

1. Open FORGE once. It creates a settings file the first time it starts.
2. Press **Windows key + R** on your keyboard.
3. Paste this path and press Enter:

   `%LOCALAPPDATA%\FORGE`

4. Find `auth-settings.json`. Open it with Notepad.
5. Replace its contents with the example below. Put your own Project URL and publishable key between the quotation marks:

```json
{
  "SupabaseUrl": "https://YOUR-PROJECT-REF.supabase.co",
  "SupabasePublishableKey": "sb_publishable_YOUR_KEY"
}
```

6. In Notepad, choose **File → Save**.
7. Close FORGE completely and open it again.

**Important:** Keep this file on your computer. Do not add it to the public GitHub repository. The publishable key is designed for use in a client app, but never put a Supabase `sb_secret_` key or `service_role` key here.

---

## Part 3 — Turn on Email sign-in

### Part 3A — Use the default email sign-in link

1. In the Supabase dashboard, open **Authentication → Sign In / Providers** (some layouts call this **Providers**).
2. Select **Email** and make sure email sign-in is enabled.
3. Keep **Confirm email** enabled so new accounts must verify their email address.
4. Open **Authentication → URL Configuration**.
5. Under **Redirect URLs** or **Additional Redirect URLs**, add this pattern:

   `http://127.0.0.1:*/auth/callback/**`

6. Save the redirect URL.
7. Return to **Authentication → Emails → SMTP Settings** and make sure **Enable custom SMTP** is switched **off**. Save changes if needed.
8. Leave the default **Magic Link or OTP** and **Confirm signup** email templates as they are. They should use Supabase's `{{ .ConfirmationURL }}` variable to create a clickable sign-in link. Do not paste the six-digit-code HTML template into these templates.

**Important for testing:** Supabase's built-in mailer only sends to addresses authorized for your Supabase organization, and its default rate limit is currently 2 emails per hour. Use an email address that is an authorized member of the organization for this first test.

When you test in FORGE, enter that email address and choose **Send sign-in link**. Keep FORGE open while it waits. Open the email and click its sign-in link in a browser. The browser should return to FORGE automatically after verification.

### Part 3B — Choose where the email comes from

**For a first test:** Use the built-in testing email service as described in Part 3A. You do not need to configure a sender address or custom SMTP.

**For other people to sign in:** You need a custom SMTP sender. This is the service that actually delivers the email.

1. Choose an email delivery provider that supports SMTP.
2. Create an account with that provider and follow its steps to verify a sender domain or address.
3. Copy the SMTP host, port, username, password, and sender address from that provider.
4. In Supabase, open **Project Settings → Authentication → SMTP Settings** (the dashboard may show this under the Authentication settings page).
5. Enable custom SMTP and enter those values.
6. Save the settings and use the provider's test tools, if available, to check delivery.

Enter SMTP credentials **only in the Supabase dashboard**. Never put them in FORGE, the Windows installer, or GitHub.

When you later set up custom SMTP, FORGE can use the same email-link sign-in flow for regular users. Enter the sender and SMTP details supplied by that provider only in the Supabase dashboard.

---

## Part 4 — Turn on Google sign-in

This part connects a Google OAuth client to the Supabase project. You do **not** put the Google client secret in FORGE.

### Part 4A — Create a Google OAuth client

1. Open the [Google Cloud Console](https://console.cloud.google.com/).
2. Create a Google Cloud project for FORGE, or select an existing project.
3. Open **Google Auth Platform**.
4. Under **Branding**, enter the app name **FORGE** and the required contact information.
5. Under **Audience**, choose **External** unless this is only for a Google Workspace organization.
6. Leave the publishing status as **Testing** while FORGE is being developed.
7. Under **Test users**, add the Google account you want to use for your test. Save.

You do not need to submit FORGE for Google verification just to test your own sign-in. While an app is in Testing, add your account as a test user; Google may display a testing warning. See Google's [OAuth app state guide](https://developers.google.com/identity/protocols/oauth2/production-readiness/overview).

8. Open **Google Auth Platform → Clients**.
9. Choose **Create client**.
10. For Application type, choose **Web application**.
11. Give it a name such as **FORGE Supabase Login**.
12. In **Authorized redirect URIs**, add the exact callback URL shown on the Supabase Google provider page. It usually looks like:

    `https://YOUR-PROJECT-REF.supabase.co/auth/v1/callback`

    Use the callback URL shown by your own Supabase project. Do not put the FORGE computer's `127.0.0.1` address in this Google field.
13. Create the client. Copy its **Client ID** and **Client secret**.

Google requires the redirect URI in this field to match the provider callback exactly, including the protocol and path.

### Part 4B — Add the Google client to Supabase

1. Return to your Supabase project.
2. Open **Authentication → Sign In / Providers** (or **Providers**).
3. Select **Google** and switch the provider on.
4. Paste the Google **Client ID** and **Client secret** from Part 4A.
5. Save.

### Part 4C — Allow FORGE's local return address

1. In Supabase, open **Authentication → URL Configuration**.
2. Find **Redirect URLs** or **Additional Redirect URLs**.
3. Add this exact pattern:

   `http://127.0.0.1:*/auth/callback/`

4. Save.

This is different from the Google callback URL in Part 4A. Google returns to Supabase first. Supabase then sends the user back to the temporary local callback opened by FORGE.

When this part is complete, restart FORGE and choose **Continue with Google**. Your default browser should open Google's own account chooser. After you select your account and approve the sign-in, the browser should return the result to FORGE.

---

## If something does not work

- **"Sign-in has not been connected"** — check the Project URL and publishable key in `%LOCALAPPDATA%\FORGE\auth-settings.json`, then restart FORGE.
- **Email link never arrives** — make sure custom SMTP is off and that the recipient address is authorized for your Supabase organization. The built-in test mailer does not send to arbitrary addresses.
- **Google says redirect URI mismatch** — compare the Google client's Authorized redirect URI with the callback shown on the Supabase Google provider page. They must match exactly.
- **Google says access denied** — check that the Google account you selected was added under Google Auth Platform → Audience → Test users while the app is in Testing.
- **"Unsupported provider: provider is not enabled"** — Google sign-in is still off in Supabase. Complete Part 4, enable the Google provider, and save the Google OAuth Client ID and Client Secret in Supabase. Do not put the Client Secret in FORGE or GitHub.
- **Browser sign-in succeeds but FORGE shows an error** — check that `http://127.0.0.1:*/auth/callback/` is in Supabase's Redirect URLs list, including the final slash.

## What is and is not finished in this preview

- The app uses Supabase for real Google OAuth and email magic-link verification once the settings above are complete.
- The session tokens stay in memory only while FORGE is open. Staying signed in after closing and reopening FORGE is not implemented yet.
- The green **Continue** button after login is still intentionally visual-only.
- FORGE is still a startup shell. The 3D renderer, editor, asset system, and game runtime are not implemented yet.

Never send your Google client secret, SMTP password, Supabase secret key, or service-role key to anyone or place them in the public repository.

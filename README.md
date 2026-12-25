# OAuth and Identity

Learning project for ASP.NET Core Identity, cookie authentication, CSRF protection, Google/Microsoft OpenID Connect, and a React SPA that talks to the API as a same-site backend-for-frontend (BFF).

The API owns users, passwords, roles, cookies, and OAuth callbacks. The SPA never stores access tokens. After login, the browser holds an HttpOnly session cookie and sends it on later API calls.

## Table of contents

- [Architecture](#architecture)
- [Repository layout](#repository-layout)
- [Prerequisites](#prerequisites)
- [Configuration](#configuration)
- [Google and Microsoft app registration](#google-and-microsoft-app-registration)
- [Database](#database)
- [Run locally](#run-locally)
- [Session cookies and CSRF](#session-cookies-and-csrf)
- [Authentication flows](#authentication-flows)
- [API reference](#api-reference)
- [Errors and rate limiting](#errors-and-rate-limiting)
- [Frontend](#frontend)
- [Roles](#roles)
- [Tests](#tests)
- [Security notes](#security-notes)
- [Troubleshooting](#troubleshooting)

## Architecture

```text
Browser
  https://localhost:5173          React SPA (Vite + basic SSL)
       |
       |  /api/*, /signin-google, /signin-microsoft
       v
  Vite dev proxy
       |
       v
  https://localhost:7233          ASP.NET Core API
       |
       +-- ASP.NET Core Identity (SQL Server)
       +-- Application cookie  __Host-Bff.Session
       +-- Antiforgery cookie  __Host-Identity.Csrf
       +-- Google / Microsoft OIDC
       +-- SMTP (MailKit)
```

The SPA calls `/api/...` on its own origin. Vite forwards those requests to the API. Because the browser sees one HTTPS origin, `SameSite` cookies and credentialed requests work without putting tokens in `localStorage`.

Local password login and OAuth login both end in the same Identity application cookie. `GET /api/auth/me` is the SPA source of truth for the current session.

## Repository layout

```text
OAuthAndIdentity.slnx
OAuthAndIdentity/                 ASP.NET Core API (.NET 10)
  Controllers/                    AuthController, UsersController
  Services/                       Auth, users, email
  Extensions/                     Identity, CORS, rate limiting, options, role seed
  Middlewares/                    Global exception handler
  Dtos/                           Request and response contracts
  Models/                         ApplicationUser
  Data/                           ApplicationDbContext
  Migrations/                     EF Core Identity schema
  Options/                        Google, Microsoft, SMTP, rate limit
OAuthIdentity.Tests/              xUnit integration tests
  Fixtures/                       WebApplicationFactory, SQL Server container, fake OAuth
  Fakes/                          In-memory email capture
oauth-identity-frontend/          React 19 + Vite SPA
  src/api/                        Axios client and auth API helpers
  src/context/                    Session restore, login, logout
  src/pages/                      Login, register, confirm, forgot, reset, dashboard
  src/components/                 Guest, protected, and home route guards
```

## Prerequisites

- .NET 10 SDK
- SQL Server (local instance or container) for development
- Node.js 20+ and npm for the SPA
- Docker Desktop if you run the integration tests (Testcontainers starts SQL Server)
- A Gmail or other SMTP account if you want real confirmation and reset emails
- Google Cloud and/or Microsoft Entra app registrations if you want OAuth login

The API uses `__Host-` cookies. Those cookies require HTTPS, `Path=/`, and no `Domain` attribute. Local development therefore uses HTTPS on both the API (`https://localhost:7233`) and the SPA (`https://localhost:5173`).

## Configuration

`appsettings.json` only contains logging, allowed hosts, and default rate-limit values. Environment-specific values live in `appsettings.Development.json` or, preferably, [.NET user secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets).

The API project already has a `UserSecretsId`. From `OAuthAndIdentity/`:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Database=OAuthAndIdentity;Trusted_Connection=True;TrustServerCertificate=True"
dotnet user-secrets set "Google:ClientId" "<google-client-id>"
dotnet user-secrets set "Google:ClientSecret" "<google-client-secret>"
dotnet user-secrets set "Microsoft:ClientId" "<microsoft-client-id>"
dotnet user-secrets set "Microsoft:ClientSecret" "<microsoft-client-secret>"
dotnet user-secrets set "Smtp:Email" "<smtp-user>"
dotnet user-secrets set "Smtp:Secrets" "<smtp-app-password>"
```

Do not commit client secrets, SMTP passwords, or connection strings.

### Settings the API expects

| Key | Purpose |
| --- | --- |
| `ConnectionStrings:DefaultConnection` | SQL Server connection for Identity |
| `Google:Authority` | `https://accounts.google.com` |
| `Google:ClientId` / `Google:ClientSecret` | Google OIDC client |
| `Microsoft:Authority` | `https://login.microsoftonline.com/consumers/v2.0` for personal Microsoft accounts |
| `Microsoft:ClientId` / `Microsoft:ClientSecret` | Microsoft OIDC client |
| `Smtp:Host` / `Smtp:Port` / `Smtp:Email` / `Smtp:Secrets` | Outbound mail. Development defaults to Gmail on port 587 |
| `EndPoints:BaseUrl` | API origin, Development: `https://localhost:7233` |
| `EndPoints:FrontEndUrl` | SPA origin used in email links, Development: `https://localhost:5173` |
| `RateLimit:PermitLimit` | Requests allowed in the window. Development: `5` |
| `RateLimit:WindowSeconds` | Fixed window length. Development: `10` |

On startup the API validates Google, Microsoft, SMTP, and rate-limit options. Empty client secrets or SMTP credentials prevent the app from starting.

`EndPoints:FrontEndUrl` is required for confirmation and reset emails. Development sets it. `appsettings.json` does not. Any non-Development environment must supply it, or email links will be built from a missing value.

CORS allows credentialed requests from `EndPoints:BaseUrl` and `EndPoints:FrontEndUrl`.

## Google and Microsoft app registration

The SPA starts OAuth at `/api/auth/login/google` or `/api/auth/login/microsoft` on `https://localhost:5173`. Vite proxies those calls to the API. The OIDC handler callback paths are:

- `/signin-google`
- `/signin-microsoft`

Because the browser origin is the SPA, register these redirect URIs on the provider apps:

```text
https://localhost:5173/signin-google
https://localhost:5173/signin-microsoft
```

If you call the API directly on port 7233, also register:

```text
https://localhost:7233/signin-google
https://localhost:7233/signin-microsoft
```

Both providers use authorization code flow with PKCE. Tokens from the external provider are not saved (`SaveTokens = false`). The API maps `sub` and `email`, requests `openid`, `profile`, and `email`, and signs the external identity into `Identity.External` until the local callback finishes.

## Database

The API uses EF Core with ASP.NET Core Identity tables plus `ApplicationUser.FirstName` and `ApplicationUser.LastName`.

Apply migrations before the first run:

```powershell
cd OAuthAndIdentity
dotnet ef database update
```

On startup the API seeds roles `Admin`, `Manager`, and `User` if they do not exist. It does not create a first Admin user. Local password registration and new OAuth accounts receive the `User` role.

The API does not run migrations automatically in Development. Tests apply migrations against a disposable SQL Server container.

## Run locally

Start the API:

```powershell
cd OAuthAndIdentity
dotnet run --launch-profile https
```

Swagger UI is available in Development at `https://localhost:7233/swagger`.

Start the SPA in a second terminal:

```powershell
cd oauth-identity-frontend
npm install
npm run dev
```

Open `https://localhost:5173`. Accept the Vite development certificate if the browser warns about it.

Useful SPA scripts:

```powershell
npm run lint
npm run build
npm run preview
```

If a rebuild fails because `OAuthAndIdentity.exe` is locked, stop the running API first. The process keeps `bin\Debug\net10.0\OAuthAndIdentity.exe` open while it is listening.

## Session cookies and CSRF

### Cookies

| Cookie | Flags | Role |
| --- | --- | --- |
| `__Host-Bff.Session` | HttpOnly, Secure, SameSite=Lax, Path=/ | Identity application session. Sliding expiration, 2 hours |
| `__Host-Identity.Csrf` | HttpOnly, Secure, SameSite=Strict, Path=/ | Antiforgery cookie |

Unauthenticated calls to protected endpoints return `401` instead of redirecting to a login page. Authenticated callers without the required role receive `403`.

The SPA Axios client uses `withCredentials: true` and `baseURL: "/api"`, so cookies travel with every API call through the Vite proxy.

### CSRF

Cookie authentication is vulnerable to cross-site POST requests. Mutating endpoints therefore require antiforgery validation.

1. The client calls `GET /api/auth/csrf-token`.
2. The API stores the antiforgery cookie and returns `{ "token": "..." }`. The response is `Cache-Control: no-store`.
3. The client sends that value in the `X-CSRF-TOKEN` header on the next protected POST.

ASP.NET Core binds the request token to the current user. After login, logout, or password reset, fetch a new token before the next protected POST. The SPA does this on every mutating auth call: it always calls `getCsrfToken()` immediately before the POST.

Protected POST endpoints:

- `POST /api/auth/register`
- `POST /api/auth/login`
- `POST /api/auth/logout`
- `POST /api/auth/forgot-password`
- `POST /api/auth/reset-password`
- `POST /api/users/{userId}/roles`

GET endpoints do not require the CSRF header.

## Authentication flows

### Local registration

1. SPA `POST /api/auth/register` with CSRF.
2. API creates the user with `EmailConfirmed = false`, assigns `User`, and sends a confirmation email.
3. The email link is `{FrontEndUrl}/confirm-email?userId=...&token=...`.
4. The SPA confirm page calls `GET /api/auth/confirm-email`.
5. Login is rejected until the email is confirmed (`RequireConfirmedEmail = true`). Failed and unconfirmed logins both return `Invalid login credentials`.

Password rules:

- Minimum length 8
- Uppercase, lowercase, digit, and non-alphanumeric character required
- Email must be unique

### Local login

1. SPA `POST /api/auth/login` with CSRF.
2. Identity verifies the password and issues `__Host-Bff.Session` (`isPersistent: true`).
3. Five failed attempts lock the account for 10 minutes.
4. SPA then calls `GET /api/auth/me` and stores the claims in React context.

### Session restore

On SPA load, `AuthProvider` calls `GET /api/auth/me`. A `401` means no session. Other failures are logged, and the user is treated as signed out.

### Logout

`POST /api/auth/logout` requires an authenticated session and a CSRF token issued after login. The API signs the user out and clears the application cookie.

### Forgot and reset password

1. `POST /api/auth/forgot-password` always returns the same success message, whether or not the email exists.
2. If the account exists, the API emails `{FrontEndUrl}/reset-password?userId=...&token=...`.
3. `POST /api/auth/reset-password` sets the new password, rotates the security stamp, and signs out the current request.
4. Security stamp validation interval is zero, so other existing sessions fail on the next request.

The reset page is public. A signed-in user can open the email link. Login, register, and forgot-password are guest-only routes.

### Google and Microsoft login

```text
SPA  GET /api/auth/login/google
  -> API Challenge Google
  -> Google redirects to /signin-google
  -> API signs Identity.External
  -> redirect /api/auth/external-callback
  -> local account lookup / create
  -> Identity application cookie
  -> redirect /dashboard
```

Callback rules:

1. If the Google or Microsoft login is already linked, sign that local user in.
2. If the provider did not return an email, reject the callback.
3. If a local account already exists with that email, return `409`. The API does not auto-link by email.
4. Otherwise create a confirmed local user, assign `User`, link the external login, and sign in.

The external cookie is cleared after the callback, including failure paths.

## API reference

Base URL in Development: `https://localhost:7233`. Through the SPA proxy, use `https://localhost:5173/api`.

Successful message endpoints return:

```json
{ "message": "..." }
```

### Auth

| Method | Path | Auth | CSRF | Notes |
| --- | --- | --- | --- | --- |
| `GET` | `/api/auth/csrf-token` | Anonymous | No | Returns the request token and sets the antiforgery cookie |
| `POST` | `/api/auth/register` | Anonymous | Yes | Rate limited. Sends confirmation email |
| `GET` | `/api/auth/confirm-email?userId=&token=` | Anonymous | No | Rate limited |
| `POST` | `/api/auth/login` | Anonymous | Yes | Rate limited. Sets the session cookie |
| `GET` | `/api/auth/me` | Required | No | Returns authentication flag, name, and claims |
| `POST` | `/api/auth/logout` | Required | Yes | Clears the session cookie |
| `POST` | `/api/auth/forgot-password` | Anonymous | Yes | Rate limited. Same response for unknown emails |
| `POST` | `/api/auth/reset-password` | Anonymous | Yes | Rate limited. Invalidates existing sessions |
| `GET` | `/api/auth/login/google` | Anonymous | No | Starts Google OIDC |
| `GET` | `/api/auth/login/microsoft` | Anonymous | No | Starts Microsoft OIDC |
| `GET` | `/api/auth/external-callback` | Anonymous | No | Completes OAuth and redirects to `/dashboard` |

Register body:

```json
{
  "firstName": "Ada",
  "lastName": "Lovelace",
  "email": "ada@example.com",
  "password": "Test@12345;"
}
```

Login body:

```json
{
  "email": "ada@example.com",
  "password": "Test@12345;"
}
```

Forgot-password body:

```json
{ "email": "ada@example.com" }
```

Reset-password body:

```json
{
  "userId": "<id-from-email-link>",
  "token": "<token-from-email-link>",
  "password": "NewPassword@12345"
}
```

`GET /api/auth/me` example:

```json
{
  "isAuthenticated": true,
  "name": "ada@example.com",
  "claims": [
    { "type": "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name", "value": "ada@example.com" }
  ]
}
```

### Users

Both endpoints require the `Admin` role (`ModifyRolePolicy`).

| Method | Path | CSRF | Notes |
| --- | --- | --- | --- |
| `GET` | `/api/users/roles/{role}` | No | Returns users in that role |
| `POST` | `/api/users/{userId}/roles` | Yes | Adds one or more existing roles |

Add-role body:

```json
{ "roles": ["Manager"] }
```

User list item:

```json
{
  "userId": "...",
  "email": "ada@example.com",
  "firstName": "Ada",
  "lastName": "Lovelace"
}
```

Adding a role updates the target user's security stamp, so that user's current sessions stop working. Roles that the user already has are skipped. There is no remove-role endpoint yet, and the SPA has no Admin screens yet.

## Errors and rate limiting

Unhandled failures go through `GlobalExceptionHandler` and return `application/problem+json`:

```json
{
  "title": "Unauthorized",
  "status": 401,
  "detail": "Invalid login credentials",
  "instance": "/api/auth/login",
  "traceId": "..."
}
```

| Condition | Status |
| --- | --- |
| Validation, Identity create/reset failures, CSRF failure | 400 |
| Missing or invalid login, missing session | 401 |
| Authenticated user without the required role | 403 |
| Unknown user or role on admin endpoints | 404 |
| OAuth email already registered locally | 409 |
| Rate limit exceeded | 429 |
| Unexpected exception | 500, detail hidden |

Rate limiting uses a fixed window partitioned by client IP and request path. Auth endpoints that change account state or start expensive work are limited. In Development the window is 5 requests per 10 seconds. A 429 includes `detail: "Too many requests. Please try again later."`.

## Frontend

The SPA is a small React Router app.

| Path | Access | Page |
| --- | --- | --- |
| `/` | Redirect | Dashboard if signed in, otherwise login |
| `/login` | Guest only | Local login plus Google and Microsoft buttons |
| `/register` | Guest only | Local registration |
| `/forgot-password` | Guest only | Request a reset email |
| `/confirm-email` | Public | Confirms the email from the query string |
| `/reset-password` | Public | Sets a new password from the email link |
| `/dashboard` | Signed in | Shows current claims and logout |

OAuth buttons navigate the full window to `/api/auth/login/google` or `/api/auth/login/microsoft`. They are not XHR calls, because the browser must follow the provider redirects.

Vite proxies `/api`, `/signin-google`, and `/signin-microsoft` to `https://localhost:7233` with `secure: false` so the development API certificate is accepted.

## Roles

| Role | How it is assigned | Current use |
| --- | --- | --- |
| `User` | Default on local registration and new OAuth accounts | Normal signed-in access |
| `Manager` | Admin API | Listed by the users API; no extra app policy yet |
| `Admin` | Manual or Admin API after a first Admin exists | Can list users by role and add roles |

`ModifyRolePolicy` requires an authenticated user in the `Admin` role.

## Tests

`OAuthIdentity.Tests` is an integration suite. It boots the real API with `WebApplicationFactory`, replaces SQL Server with a Testcontainers SQL Server 2022 instance, applies migrations, and captures outbound email in memory.

OAuth tests replace the Google and Microsoft handlers with a fake `/signin-google` and `/signin-microsoft` pipeline. Role tests can inject claims through `TestAuthHandler`.

Covered areas include:

- Register, confirm email, login, lockout, `/me`, logout
- CSRF required on logout and role assignment
- Forgot password, reset password, session invalidation after reset
- Google and Microsoft redirect, successful OAuth sign-in, email conflict
- Admin authorization: anonymous `401`, non-admin `403`, missing user/role `404`, missing CSRF `400`

Run tests from Visual Studio Test Explorer. The suite needs Docker. Test configuration raises the rate limit so parallel auth calls do not fail with 429.

On some .NET 10 SDK setups, `dotnet test` fails because the project uses Microsoft.Testing.Platform and the VSTest target is rejected. Prefer Test Explorer unless the new `dotnet test` experience is enabled for the repo.

## Security notes

These are current design choices in the code, not a production hardening checklist.

- The browser never receives an API access token. Session theft requires the HttpOnly cookie.
- CSRF is required on cookie-authenticated and anonymous state-changing auth posts.
- Login failures use one generic message to reduce account enumeration.
- Forgot password uses one generic success message for the same reason.
- OAuth accounts are not linked to an existing local user by matching email. That avoids a silent takeover if a provider email is unverified or reused.
- Password reset and role changes rotate the security stamp. Stamp validation runs on every request.
- Confirmation and reset tokens are Base64Url-encoded in email links and decoded on the API.
- Secrets belong in user secrets or environment configuration, not in committed JSON.

Current gaps worth knowing while learning:

- Roles are seeded, but no Admin user is created automatically.
- There is no API to remove a role.
- `GET /api/users/roles/{role}` matches `AspNetRoles.Name` exactly. Use `Admin`, `Manager`, or `User`.
- The SPA dashboard does not yet call the Admin endpoints.

## Troubleshooting

**API fails on startup with option validation errors**  
Google, Microsoft, SMTP, or rate-limit settings are empty. Fill Development config or user secrets.

**Browser login works in Swagger but not in the SPA**  
Use `https://localhost:5173`, keep the Vite proxy running, and confirm the API is on `https://localhost:7233`. Cookies are `Secure` and `__Host-` prefixed.

**OAuth redirect URI mismatch**  
Register the SPA callback URLs, because the browser origin is port 5173.

**Confirmation or reset email link points at the wrong host**  
`EndPoints:FrontEndUrl` must be `https://localhost:5173` in Development.

**POST returns 400 with no useful `detail`**  
The CSRF header is missing, stale, or was issued before login. Fetch `/api/auth/csrf-token` again after any identity change.

**Build error: cannot copy `OAuthAndIdentity.exe`**  
The API is still running and has the file locked. Stop it, then rebuild.

**Integration tests cannot start**  
Docker must be running so Testcontainers can start SQL Server.

**429 Too Many Requests while clicking around locally**  
Development allows 5 requests per IP and path every 10 seconds. Wait for the window to reset.

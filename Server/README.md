# TruOS Auth Server

ASP.NET Core 8 authentication backend with JWT tokens, SQLite persistence, and EF Core migrations.

## Running the Server

```bash
export PATH="$HOME/.dotnet:$HOME/.dotnet/tools:$PATH" DOTNET_ROOT="$HOME/.dotnet"
cd Server/TruOS.Auth.Server
dotnet run
```

The server listens on `http://localhost:5000` (dev) or the configured `ASPNETCORE_URLS`.

## Configuration

Set via `appsettings.json` or environment variables (replace `:` with `__`):

- **`Jwt:Secret`** (env: `Jwt__Secret`) — Signing key for JWT tokens. Defaults to dev-only value. **Must be set to a real, random secret in production.**
- **`Cors:AllowedOrigins`** (env: `Cors__AllowedOrigins__0`) — CORS origins. Defaults to `["http://localhost:8080"]`.
- **`ConnectionStrings:Sqlite`** — SQLite database path. Defaults to `auth.db` in the working directory.

## Endpoints

All endpoints return JSON. Authentication uses Bearer tokens in the `Authorization` header for protected routes.

- **`GET /auth/health`** — Health check. Returns `"ok"`.
- **`POST /auth/signin`** — Sign in with email and password. Returns access and refresh tokens.
- **`POST /auth/register/precheck`** — Validate email and password before registration.
- **`POST /auth/register/complete`** — Complete registration. Returns access and refresh tokens.
- **`POST /auth/refresh`** — Refresh access token using a refresh token.
- **`POST /auth/change-password`** — Change password. Requires authentication.
- **`POST /auth/signout`** — Sign out and revoke refresh token. Requires authentication.

## Security Notes

1. **Always set a real JWT secret** in production (env: `Jwt__Secret`). Use a cryptographically random string of at least 32 characters.
2. **Run behind HTTPS** in production. The dev server uses HTTP; reverse proxy or load balancer should terminate TLS.
3. **Validate origins** in `Cors:AllowedOrigins` to prevent unauthorized cross-origin requests.

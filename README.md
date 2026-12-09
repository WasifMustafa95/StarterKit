# StarterKit

An open-source starting point for building applications with **ASP.NET Core 10**, **.NET MAUI**, and **React + Vite**.

StarterKit brings a shared backend, mobile application, and web frontend into one solution, with a focus on maintainable architecture and reusable authentication.

## Technology stack

| Area | Technologies |
| --- | --- |
| Backend | ASP.NET Core 10 Web API |
| Mobile | .NET MAUI |
| Web | React, TypeScript, Vite |
| Architecture | Clean Architecture, CQRS, MediatR |
| Database | SQL Server, Entity Framework Core |
| Validation | FluentValidation |
| Authentication | Custom JWT access tokens and refresh tokens |
| Password hashing | Argon2id |

ASP.NET Core Identity is not used.

## Project structure

```text
StarterKit/
├── Domain/
│   ├── Entities/
│   └── Enums/
├── Application/
│   ├── CQRS/
│   ├── Interfaces/
│   └── Validators/
├── Infrastructure/
│   ├── Data/
│   ├── Migrations/
│   └── Services/
├── Shared/
│   └── Models/
└── Presentation/
    ├── StarterAPI/
    ├── StarterApp/
    └── starterweb/
```

### Responsibilities

- **Domain:** Core entities and domain types.
- **Application:** Use cases, commands, queries, validation, and abstractions.
- **Infrastructure:** Database access and external service implementations.
- **Shared:** Contracts shared between supported clients.
- **Presentation:** API, mobile application, and web frontend.

## Authentication design

The template uses custom authentication with:

- Argon2id password hashing.
- Short-lived JWT access tokens.
- Hashed refresh tokens stored in a `UserSession` table.
- Refresh-token rotation.
- One active mobile session and one active browser session per user.
- Current-session logout.
- Session revocation after a successful password reset.
- Dedicated authentication rate limits and a global fixed-window limiter.
- Field-level API validation errors for client-side display.

### Session behavior

Signing in on another mobile device replaces the existing mobile refresh session without affecting the browser session. A new browser login replaces the browser refresh session without affecting mobile.

Previously issued access tokens remain valid until they expire unless additional server-side token validation is configured.

### Client token handling

- **MAUI:** Tokens are stored using platform secure storage.
- **Browser target design:** The refresh token is stored in a Secure, HttpOnly cookie; the access token is held in memory.

Browser authentication integration is part of the ongoing completion checklist below.

## Getting started

### Prerequisites

- .NET 10 SDK.
- An IDE with the required .NET MAUI workloads for your target platform.
- SQL Server.
- Node.js compatible with the web project's Vite version.
- Android SDK and a device or emulator for Android development.
- A Mac with a compatible Xcode installation for iOS development.

### 1. Clone the repository

```bash
git clone https://github.com/YOUR_USERNAME/StarterKit.git
cd StarterKit
dotnet restore
```

### 2. Configure the API

Keep credentials out of source control. For local development, initialize user secrets if the API project does not already have a `UserSecretsId`:

```bash
dotnet user-secrets init --project Presentation/StarterAPI
```

Set the database connection string:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "YOUR_SQL_SERVER_CONNECTION_STRING" --project Presentation/StarterAPI
```

Set the JWT signing secret:

```bash
dotnet user-secrets set "AppSetting:Token" "YOUR_CRYPTOGRAPHICALLY_RANDOM_SIGNING_SECRET" --project Presentation/StarterAPI
```

Configure the remaining JWT, email, and password-reset settings required by the current API configuration.

Use environment variables or a secret manager in deployed environments. User Secrets are for development and are not an encrypted production secret store.

### 3. Apply database migrations

From the solution directory:

```bash
dotnet ef database update --project Infrastructure --startup-project Presentation/StarterAPI
```

Use a `dotnet-ef` version compatible with the solution's EF Core packages.

Review migrations before applying them to an existing database.

### 4. Run the API

```bash
dotnet run --project Presentation/StarterAPI --launch-profile http
```

For the current development profile, API documentation is available at:

```text
http://localhost:5272/scalar/v1
```

Check `launchSettings.json` if your configured port differs.

### 5. Run the web frontend

```bash
cd Presentation/starterweb
npm install
npm run dev
```

Configure the frontend API address to match the running backend.

### 6. Run the MAUI application

Open the solution in your IDE, select `StarterApp`, and choose a supported device or emulator.

Configure every MAUI HTTP client to use the appropriate API address.

#### Physical Android device over USB

For the current HTTP development port:

```bash
adb reverse tcp:5272 tcp:5272
```

The application can then use:

```text
http://localhost:5272
```

HTTP must be explicitly permitted in Android debug builds. Do not enable unrestricted cleartext traffic in production.

Port forwarding may need to be restored after reconnecting the device or restarting ADB.

## Validation responses

Field validation errors use the following structure:

```json
{
  "statusCode": 400,
  "message": "Validation failed.",
  "errors": {
    "Password": [
      "Password must contain at least 8 characters."
    ]
  }
}
```

Clients should display field errors next to the corresponding inputs and reserve general messages for errors that are not associated with a field.

## Production configuration

Before deploying:

- Use HTTPS.
- Configure secrets outside the repository.
- Restrict CORS to explicitly allowed frontend origins.
- Configure browser cookie and CSRF protections.
- Review authorization policies and resource ownership checks.
- Configure trusted reverse proxies before IP-based rate limiting.
- Review password-reset expiry and attempt limits.
- Configure email delivery.
- Add operational logging without recording passwords or tokens.
- Establish database backups and a migration deployment process.
- Test authentication, session replacement, and concurrent requests.

For deployment behind Nginx, configure forwarded headers for trusted proxies only. Do not trust forwarded headers from arbitrary clients.

## Completion checklist

- [ ] Verify builds across supported targets.
- [ ] Verify migrations and database constraints.
- [ ] Complete authorization and ownership review.
- [ ] Complete browser cookie-based authentication.
- [ ] Complete StarterWeb landing page and login flow.
- [ ] Verify MAUI startup, session restoration, refresh, and logout.
- [ ] Add automated authentication and concurrency tests.
- [ ] Add health checks and production logging.
- [ ] Add Docker and deployment examples.
- [ ] Add continuous integration.

## Using this starter

Fork or copy the repository, rename the projects, and configure the application identifiers, connection strings, secrets, API addresses, and branding.

Keep application-specific business rules in your own use cases and domain model.

## Contributing

Issues and pull requests are welcome.

For significant architectural changes, open an issue first to discuss the proposed approach. Never include credentials, access tokens, refresh tokens, or personal data in issues or logs.

## Security reporting

Do not disclose exploitable vulnerabilities or credentials in public issues.

Use GitHub private vulnerability reporting if it is enabled for this repository.

## License

See the repository's `LICENSE` file for usage and redistribution terms.

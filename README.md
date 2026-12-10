# ASP.NET Core WebApi - Clean Architecture
An Implementation of Clean Architecture with ASP.NET Core 10 WebApi (.NET 10, LTS).

## Technologies
- ASP.NET Core 10 WebApi (net10.0, needs the .NET 10 SDK)
- REST Standards
- MS SQL 

## Dashboard
- http://localhost:50911/swagger/index.html
- http://localhost:50911/hangfire
- http://localhost:50911/health
- http://localhost:50911/healthchecks-ui
 
## Features
- [X] Onion Architecture
- [X] CQRS with MediatR Library
- [X] Entity Framework Core 
- [X] Dapper
- [X] Repository Pattern 
- [X] MediatR Pipeline Logging 
- [X] Serilog (File, SQL)
- [X] Swagger UI
- [X] Genric Response Formate
- [X] Redis Caching
- [X]  Database Seeding
- [X] Genric Exception Handling Middlewares
- [X] Automapper
- [X] HangFire (Task, Equee)
- [X] Mail Log table Send mail through Task Hangfire
- [X] SMTP & Mailkit Send Email

## Configuration

Secrets are not stored in `appsettings.json`. Each API (Gateway, Login, Masters, Users) reads them from
environment variables (ASP.NET Core maps `__` to `:`) and refuses to start if any is missing:

| Variable | What |
|---|---|
| `AppSettings__UserDBConnection` | SQL Server connection string, user DB |
| `AppSettings__MasterDBConnection` | SQL Server connection string, masters DB |
| `AppSettings__LogDBConnection` | SQL Server connection string, log DB (Serilog sink) |
| `AppSettings__HangfireDBConnection` | SQL Server connection string, Hangfire DB |
| `AppSettings__EmailConfiguration__Password` | SMTP account password |
| `AppSettings__Jwt__Key` | JWT signing key (long random value) |

For local development you may instead put them in `appsettings.Local.json` (git-ignored); environment
variables still take precedence.

## Security configuration (environment variables, never in source)
Required at startup: `AppSettings__UserDBConnection`, `AppSettings__MasterDBConnection`, `AppSettings__LogDBConnection`, `AppSettings__HangfireDBConnection`, `AppSettings__EmailConfiguration__Password`, `AppSettings__Jwt__Key` (at least 32 bytes).

Optional / per feature:
- `AppSettings__Jwt__Audience` (default `<Issuer>-api`; must differ from the issuer).
- `AppSettings__CORSAllowOrigin` comma-separated origins. Empty = no cross-origin caller allowed (any origin only in Development).
- `AppSettings__Authorization__PlatformAdminRole` (default `PlatformAdmin`: org signup, Hangfire dashboard) and `AppSettings__Authorization__OrgAdminRole` (default `Admin`: write actions inside the caller's own org). A user gets the role claim from the role names of their rights at login.
- `AppSettings__SeedAdminPassword`: first admin password for the initial org seed in the Users API (min 12 characters). Not set = seed skipped.
- `AppSettings__Crypto__Key`, `AppSettings__Crypto__IV` (IV falls back to Key), `AppSettings__Crypto__DefaultKey`, `AppSettings__Crypto__DefaultIV`, `AppSettings__Crypto__TosUserId`, `AppSettings__Crypto__TosPassword`: used by `GenericFunction.key / IVKey / TosCrendentials`. Existing encrypted data stays readable only if the same values are supplied.

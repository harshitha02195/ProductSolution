# Products API — CRN Technical Assessment

RESTful backend API for managing **Products** and their **Items**, built with **.NET 8**, **ASP.NET Core Web API**, **Entity Framework Core**, **SQL Server**, and **JWT authentication**. Follows Clean-Architecture-style layering (API → Application → Domain, with Infrastructure providing persistence and identity).

---

## Tech Stack

| Concern             | Technology                                                                 |
|---------------------|----------------------------------------------------------------------------|
| Framework           | .NET 8 / ASP.NET Core Web API                                              |
| Persistence         | EF Core 8 + SQL Server                                                     |
| Authentication      | JWT bearer tokens with refresh-token rotation                              |
| Validation          | FluentValidation (auto-validation on request models)                       |
| Mapping             | AutoMapper                                                                 |
| Logging             | Serilog (Console + rolling file sinks) + request logging                   |
| API Versioning      | Asp.Versioning (`/api/v{version}/...`)                                     |
| Documentation       | Swagger / OpenAPI (Swashbuckle) with JWT security scheme                   |
| Testing             | xUnit, Moq, FluentAssertions, EF Core InMemory, WebApplicationFactory      |
| Containerization    | Docker + Docker Compose (API + SQL Server)                                 |

---

## Solution Layout

```
ProductSolution/
├── src/
│   ├── API/              # ASP.NET Core Web API (controllers, middleware, extensions, Program.cs)
│   ├── Application/      # DTOs, service interfaces, services, validators, mapping
│   ├── Domain/           # Entities, exceptions, common types (PagedResult)
│   └── Infrastructure/   # EF Core DbContext, repositories, UoW, JWT identity
├── tests/
│   ├── API.Tests/            # Integration tests (WebApplicationFactory)
│   ├── Application.Tests/    # Unit tests for services and validators
│   └── Infrastructure.Tests/ # Repository tests with EF Core InMemory
├── docker-compose.yml    # SQL Server + API compose file
└── ProductSolution.sln
```

---

## Endpoints (v1)

Base URL: `http://localhost:5267` (local) or `http://localhost:8080` (Docker).

| Method | Route                              | Description                    | Auth  |
|--------|------------------------------------|--------------------------------|-------|
| POST   | `/api/v1/auth/register`            | Register a new user            | No    |
| POST   | `/api/v1/auth/login`               | Login and receive tokens       | No    |
| POST   | `/api/v1/auth/refresh`             | Rotate refresh token           | No    |
| GET    | `/api/v1/products?pageNumber&pageSize` | Paged list of products     | JWT   |
| GET    | `/api/v1/products/{id}`            | Get a single product           | JWT   |
| GET    | `/api/v1/products/{id}/items`      | Items belonging to a product   | JWT   |
| POST   | `/api/v1/products`                 | Create product                 | JWT   |
| PUT    | `/api/v1/products/{id}`            | Update product                 | JWT   |
| DELETE | `/api/v1/products/{id}`            | Delete product (cascades items)| JWT   |
| GET    | `/api/v1/items`                    | Paged list of items            | JWT   |
| GET    | `/api/v1/items/{id}`               | Get a single item              | JWT   |
| POST   | `/api/v1/items`                    | Create item                    | JWT   |
| PUT    | `/api/v1/items/{id}`               | Update item quantity           | JWT   |
| DELETE | `/api/v1/items/{id}`               | Delete item                    | JWT   |
| GET    | `/health`                          | Liveness probe                 | No    |

All error responses follow a consistent JSON shape:

```json
{
  "type": "NotFoundException",
  "title": "Resource not found",
  "status": 404,
  "detail": "Product with key '5' was not found.",
  "traceId": "0HN0V…"
}
```

---

## Database Schema

`Product` and `Item` tables match the assessment spec; `AppUser` and `RefreshToken` back the JWT flow. EF Core migrations are auto-applied on API startup (except in the `Testing` environment).

```sql
Product(Id PK, ProductName NVARCHAR(255), CreatedBy NVARCHAR(100), CreatedOn DATETIME, ModifiedBy NVARCHAR(100) NULL, ModifiedOn DATETIME NULL)
Item(Id PK, ProductId FK → Product(Id) ON DELETE CASCADE, Quantity INT)
AppUser(Id PK, Username, Email, PasswordHash, Role, CreatedOn)
RefreshToken(Id PK, UserId FK → AppUser(Id), Token, ExpiresOn, CreatedOn, RevokedOn NULL)
```

---

## Running Locally

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- SQL Server (local, LocalDB, or Docker) OR use `docker-compose`
- (Optional) [Docker Desktop](https://www.docker.com/products/docker-desktop/)

### Option 1 — Run with `dotnet run`

1. Update `src/API/appsettings.json` → `ConnectionStrings:DefaultConnection` for your local SQL Server.
2. Restore + build + run:

   ```powershell
   dotnet restore
   dotnet build
   dotnet run --project src/API/API.csproj
   ```

3. Open Swagger at `https://localhost:7169/swagger` (or `http://localhost:5267/swagger`).

Migrations are applied automatically at startup. To manage them manually:

```powershell
dotnet tool install --global dotnet-ef
dotnet ef migrations add InitialCreate `
  --project src/Infrastructure `
  --startup-project src/API
dotnet ef database update `
  --project src/Infrastructure `
  --startup-project src/API
```

### Option 2 — Run with Docker Compose (SQL Server included)

```powershell
docker compose up --build
```

- API is available at `http://localhost:8080/swagger`
- SQL Server is exposed on `localhost:1433` (`sa` / `Your_password123`)

Stop with `docker compose down`. Add `-v` to also drop the DB volume.

---

## Authentication Flow

1. `POST /api/v1/auth/register` with `{ username, email, password }` → receive `{ accessToken, refreshToken, expiresAt }`.
2. Include the access token on every request: `Authorization: Bearer {accessToken}`.
3. When the access token expires, `POST /api/v1/auth/refresh` with the refresh token to get a new pair. The old refresh token is revoked (rotation).
4. Passwords are hashed with **BCrypt**; tokens are signed with **HS256**. Configure the signing key, issuer, audience, and lifetimes under the `Jwt` section of `appsettings.json`.

---

## Running Tests

```powershell
dotnet test
```

- `Application.Tests` — service + validator unit tests (Moq + AutoMapper).
- `Infrastructure.Tests` — repository tests against EF Core InMemory.
- `API.Tests` — full-pipeline integration tests via `WebApplicationFactory<Program>`.

---

## Performance & Security Notes

- Read queries use `AsNoTracking()` for lower overhead.
- All list endpoints are paginated (`pageNumber`, `pageSize`, capped at 100).
- Response compression, CORS, HTTPS redirect, and OWASP-friendly security headers (`X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy`, `X-XSS-Protection`) are enabled.
- Global exception middleware converts domain / validation / auth exceptions into RFC 7807-style problem responses.
- JWT access tokens are short-lived (15 min default) with rotating refresh tokens (7 days default).
- FluentValidation runs automatically for every request DTO.

---

## Deployment (High Level)

- Build the container image from the repo root: `docker build -f src/API/Dockerfile -t products-api .`
- Push to a container registry (ACR, ECR, GHCR, …) and deploy to any container host (Azure App Service, ACA, ECS, Kubernetes, …).
- Provide runtime environment variables for `ConnectionStrings__DefaultConnection` and every `Jwt__*` setting. **Never commit real signing keys.**
- Health probe path: `/health`.

# Product Management

A full-stack product and inventory management application built with **.NET 10 (ASP.NET Core Minimal APIs, EF Core, SQL Server)** and **Angular**.

## Prerequisites

- [.NET 10+ SDK](https://dotnet.microsoft.com/download) (solution targets `net10.0` LTS)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (Windows/macOS) or Docker Engine + Compose plugin (Linux)
- [Node.js (LTS)](https://nodejs.org/) and Angular CLI (for the frontend)

---

## Quick Start

### 1. Start SQL Server (Docker)

The SQL Server 2022 Express container runs identically on Windows (Docker Desktop / WSL2) and Linux.

> **Security Notes:**
> - No database credentials or default passwords are committed to version control.
> - `.env` is listed in `.gitignore`, and the container port is bound exclusively to `127.0.0.1` (localhost).

1. Copy `.env.example` to `.env` and set a strong `SA_PASSWORD` (SQL Server requires at least 8 characters with 3 of: uppercase, lowercase, digits, symbols):

   - **Linux / macOS / Git Bash:**
     ```bash
     cp .env.example .env
     ```
   - **Windows (PowerShell):**
     ```powershell
     Copy-Item .env.example .env
     ```

   > **Note (Apple Silicon / ARM64 Linux):** If running on an ARM64 host, add `platform: linux/amd64` under the `sqlserver` service in `docker-compose.yml` or enable Rosetta/QEMU emulation in Docker Desktop.

2. Start SQL Server and wait for the healthcheck:

   ```bash
   docker compose up -d
   docker compose ps
   ```

### 2. Configure the Connection String & Run the Backend API

`appsettings.json` intentionally leaves `ConnectionStrings:DefaultConnection` blank. Supply it locally via **`dotnet user-secrets`** (recommended) or an environment variable:

```bash
cd backend
dotnet user-secrets --project src/ProductManagement.Api set "ConnectionStrings:DefaultConnection" "Server=127.0.0.1,1433;Database=ProductManagement;User Id=sa;Password=YOUR_SA_PASSWORD;TrustServerCertificate=True;"
```

Run the API (in Development mode, EF Core migrations and idempotent database seeding run automatically on startup):

```bash
dotnet run --project src/ProductManagement.Api
```

- **API Base URL:** `http://localhost:5000` (or `https://localhost:5001`)
- **Interactive API Docs (Scalar UI):** `http://localhost:5000/scalar/v1`
- **Health Check:** `http://localhost:5000/health`

*(To manage EF Core migrations manually from `backend/`: `dotnet tool restore` then `dotnet tool run dotnet-ef migrations add <Name> --project src/ProductManagement.Infrastructure --startup-project src/ProductManagement.Infrastructure --output-dir Persistence/Migrations`.)*

---

## Backend Architecture

The backend combines **Clean Architecture** dependency rules with **Vertical Slice Architecture (VSA)** inside the API layer:

```text
backend/
├── ProductManagement.slnx
├── Directory.Build.props          # net10.0, Nullable, TreatWarningsAsErrors
├── Directory.Packages.props       # Central Package Management (CPM)
├── global.json                    # Microsoft.Testing.Platform runner for xUnit v3
├── src/
│   ├── ProductManagement.Domain/          # Pure domain entities, invariants, Result/Error primitives (0 dependencies)
│   ├── ProductManagement.Infrastructure/  # EF Core AppDbContext, configurations, interceptors, migrations, seeder
│   └── ProductManagement.Api/             # Minimal API vertical slices (2 files/slice: *Endpoint.cs + *Handler.cs)
└── tests/
    ├── ProductManagement.UnitTests/         # Domain invariants, Result, pagination, FluentValidation tests
    ├── ProductManagement.ArchitectureTests/ # NetArchTest rules enforcing layer & slice isolation
    └── ProductManagement.IntegrationTests/  # End-to-end, concurrency (Testcontainers SQL Server), & Reqnroll BDD specs
```

### Key Architectural Decisions & Trade-offs

1. **Clean Architecture + Vertical Slices in `ProductManagement.Api`**
   - Instead of maintaining a separate `Application` assembly with ceremony across layers, each use case lives as a cohesive two-file vertical slice under `Features/` (`*Endpoint.cs` for HTTP binding/validation, `*Handler.cs` for Command/Query, Validator, and Handler).
   - Strict separation of concerns is still enforced automatically by [LayerDependencyTests.cs](backend/tests/ProductManagement.ArchitectureTests/LayerDependencyTests.cs): `ICommandHandler` and `IQueryHandler` implementations are forbidden from referencing `Microsoft.AspNetCore.Http`, `Domain` has zero Infrastructure/API/EF Core dependencies, and all endpoints/entities are `sealed`.

2. **Direct `IApplicationDbContext` Instead of Custom Repository Wrappers**
   - EF Core's `DbContext` and `DbSet<T>` already implement the Repository and Unit of Work patterns. Wrapping them in generic repositories hides EF Core capabilities such as `AsNoTracking()`, scalar DTO projections, and atomic set-based `ExecuteUpdateAsync` updates.
   - Handlers depend on the narrow `IApplicationDbContext` interface rather than concrete `AppDbContext`. All query handlers use `AsNoTracking()` + SQL projections, and behavior against real SQL Server is verified via Testcontainers integration tests.

3. **Distributed-Safe 6-Digit Product ID Generation (`100000`–`999999`)**
   - Configured via a non-cyclic SQL Server `SEQUENCE` (`dbo.ProductIdSequence`, `START WITH 100000`, `MINVALUE 100000`, `MAXVALUE 999999`) bound to `Product.Id` (`NEXT VALUE FOR dbo.ProductIdSequence`) and backed by `CK_Products_Id_SixDigits`.
   - **Distributed safety**: Allocation is atomic inside SQL Server, guaranteeing zero duplicate IDs across multiple horizontally scaled API instances without application-level locks.
   - **Why start at `100000`?** Starting at `100000` ensures every generated integer ID is genuinely 6 digits in JSON payloads and URLs without string zero-padding, while still providing 900,000 unique product IDs.

4. **Concurrency & Data Consistency**
   - **General updates (`PUT /api/products/{id}`):** Optimistic concurrency via SQL Server `rowversion` (`byte[] RowVersion`). Concurrent stale writes raise `DbUpdateConcurrencyException`, mapped to `409 Conflict` (`ProblemDetails`).
   - **Stock adjustments (`add-to-stock` / `decrement-stock`):** Atomic conditional SQL updates via `ExecuteUpdateAsync` (`WHERE Id = @id AND StockQuantity >= @quantity`) plus a database `CHECK ([StockQuantity] >= 0)` constraint—preventing lost updates and negative stock under concurrent load.

5. **Result Pattern & RFC 7807 `ProblemDetails`**
   - Expected domain and application failures return `Result` / `Result<T>` rather than throwing exceptions. Endpoints unwrap successful results directly as clean JSON DTOs and map failures via `ToProblemDetails()` (`400`, `404`, `409`), while `GlobalExceptionHandler` (`IExceptionHandler`) handles unexpected faults with `500` `ProblemDetails`.

6. **Pagination (`PagedResponse<T>`)**
   - List and query endpoints (`GET /api/products`, `search`, `stock-level`) return a `PagedResponse<ProductResponse>` (`page=1`, `pageSize=10` by default, max `100`) to keep payloads bounded as the catalog grows.

7. **Audit Timestamps & Idempotent Runtime Seeding**
   - `AuditableEntityInterceptor` uses `TimeProvider` to populate `CreatedAtUtc` and `UpdatedAtUtc`.
   - `DatabaseSeeder` runs idempotently at startup rather than using `HasData(...)`, keeping EF Core migrations strictly schema-only while letting `dbo.ProductIdSequence` assign real 6-digit IDs to seeded rows.

8. **Extensibility & Relationships**
   - Added an optional `Category` (`1:N` with `Product`, `DeleteBehavior.SetNull`), `Description`, `Sku` (unique filtered index `WHERE [Sku] IS NOT NULL`), and `Price`. `CategoryId` and `Description` are nullable so minimal product payloads still succeed.

---

## API Endpoints

| Method | Route | Description | Status Codes |
| :--- | :--- | :--- | :--- |
| `GET` | `/api/products?page=1&pageSize=10` | List products (paged, includes stock) | `200`, `400` |
| `GET` | `/api/products/{id}` | Get product by 6-digit ID | `200`, `404` |
| `POST` | `/api/products` | Create product (auto-generates 6-digit ID) | `201`, `400`, `404`, `409` |
| `PUT` | `/api/products/{id}` | Update product (supports `RowVersion`) | `200`, `400`, `404`, `409` |
| `DELETE` | `/api/products/{id}` | Delete product | `204`, `404` |
| `POST` | `/api/products/{id}/add-to-stock/{quantity}` | Atomically increment stock | `200`, `400`, `404` |
| `POST` | `/api/products/{id}/decrement-stock/{quantity}` | Atomically decrement stock | `200`, `400`, `404`, `409` |
| `GET` | `/api/products/search?name={name}&page=1&pageSize=10` | Partial name search (paged) | `200`, `400` |
| `GET` | `/api/products/stock-level?min={min}&max={max}&page=1&pageSize=10` | Filter by inclusive stock range (paged) | `200`, `400` |
| `GET` | `/api/categories` | List product categories | `200` |
| `GET` | `/health` | Service & SQL Server health check | `200`, `503` |

---

## Running Tests

`backend/global.json` enables the .NET 10 **Microsoft.Testing.Platform** runner for `xunit.v3`. Integration and Reqnroll BDD tests spin up an isolated SQL Server 2022 container automatically via **Testcontainers** (requires Docker running).

```bash
cd backend

# Run all suites (Unit, Architecture, Integration, Concurrency, and Reqnroll BDD)
dotnet test

# Or run individual suites:
dotnet test --project tests/ProductManagement.UnitTests/ProductManagement.UnitTests.csproj
dotnet test --project tests/ProductManagement.ArchitectureTests/ProductManagement.ArchitectureTests.csproj
dotnet test --project tests/ProductManagement.IntegrationTests/ProductManagement.IntegrationTests.csproj
```

---

## Frontend

*(To be documented during frontend implementation.)*

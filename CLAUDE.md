# ShopPOS — Claude Code Guide

## Project overview

Full-stack Point of Sale system built with **Clean Architecture**:
- `POS.Domain` — entities, enums, repository interfaces (no dependencies)
- `POS.Application` — DTOs, service interfaces, service implementations
- `POS.Infrastructure` — EF Core, Identity, repositories, PDF, JWT
- `POS.API` — ASP.NET Core 10 Web API (port 7001)
- `POS.Web` — Blazor Server frontend (port 7002)

## Run commands

```powershell
# Build everything
dotnet build

# Start the API (runs migrations + seeds on startup)
cd src/POS.API && dotnet run

# Start the Blazor frontend (separate terminal)
cd src/POS.Web && dotnet run

# Add an EF Core migration
dotnet ef migrations add <MigrationName> --project src/POS.Infrastructure --startup-project src/POS.API --output-dir Data/Migrations

# Apply migrations manually
dotnet ef database update --project src/POS.Infrastructure --startup-project src/POS.API
```

## Default credentials (seeded automatically)

| Role | Email | Password |
|---|---|---|
| Admin | admin@shoppos.com | Admin@123! |
| Cashier | cashier@shoppos.com | Cashier@123! |

## Key architectural decisions

- **Clean Architecture**: dependencies only point inward. API/Web → Infrastructure → Application → Domain.
- **Generic + specific repositories**: `IRepository<T>` for simple CRUD; `IProductRepository` and `ISaleRepository` extend it with paginated `GetPagedAsync()` using `IQueryable` for server-side SQL.
- **UnitOfWork**: wraps all repositories in one `SaveChangesAsync()` boundary.
- **JWT**: 15-minute access tokens + 7-day rotating refresh tokens. Token family tracking detects stolen tokens and revokes all sessions.
- **FluentValidation**: validators in `POS.Application/Validators/` are auto-registered and applied at the API boundary.
- **Report caching**: `IMemoryCache` with 5-minute TTL on dashboard and reports.
- **Soft deletes**: all entities use `IsActive` flag; nothing is hard-deleted.

## Connection string

`appsettings.json` uses LocalDB by default:
```
Server=(localdb)\mssqllocaldb;Database=ShopPOS;Trusted_Connection=True
```

For production, set environment variables and use `appsettings.Production.json`.

## Adding a new feature

1. Add entity to `POS.Domain/Entities/` extending `BaseEntity`
2. Add EF configuration in `POS.Infrastructure/Data/Configurations/`
3. Register `DbSet<T>` in `AppDbContext`
4. Create DTOs in `POS.Application/DTOs/`
5. Define interface in `POS.Application/Interfaces/`
6. Implement service in `POS.Application/Services/`
7. Register in `POS.Application/Extensions/ServiceCollectionExtensions.cs`
8. Add controller in `POS.API/Controllers/`
9. Add Blazor page in `POS.Web/Components/Pages/`
10. Run `dotnet ef migrations add <Name>`

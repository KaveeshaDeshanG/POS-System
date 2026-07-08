# Tasks: ShopPOS — Point of Sale System

**Project**: `E:\POS system\ShopPOS\POS-System`  
**Stack**: ASP.NET Core 10 · Blazor Server · SQL Server · EF Core 10 · ASP.NET Identity · Clean Architecture  
**Generated**: 2026-06-22

---

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependencies)
- **[Story]**: Which user story this task belongs to (US1–US7)
- **[x]**: Already completed during initial build

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Solution scaffold, project references, NuGet packages

- [x] T001 Create `POS-System.sln` and five .NET projects (Domain, Application, Infrastructure, API, Web)
- [x] T002 Wire Clean Architecture project references (API/Web → Infrastructure → Application → Domain)
- [x] T003 [P] Add NuGet: `EF Core SQL Server`, `Identity.EntityFrameworkCore`, `JwtBearer`, `QuestPDF`, `Swashbuckle`
- [x] T004 [P] Add `Microsoft.AspNetCore.App` FrameworkReference to `POS.Infrastructure`
- [x] T005 [P] Add `Microsoft.Extensions.DependencyInjection.Abstractions` to `POS.Application`
- [x] T006 Create `appsettings.json` for both `POS.API` and `POS.Web` with connection string + JWT config
- [x] T007 Configure `app.css` global design system (variables, layout, components) in `src/POS.Web/wwwroot/app.css`
- [ ] T008 [P] Create `docker-compose.yml` for SQL Server local development container
- [x] T009 [P] Add `.gitignore` with `bin/`, `obj/`, `*.user`, `appsettings.Development.json` exclusions
- [x] T010 [P] Configure `launchSettings.json` for both API (port 7001) and Web (port 7002) projects

**Checkpoint**: Solution builds — `dotnet build` returns 0 errors ✅ (verified)

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Domain model, database, Identity, and Unit of Work — blocks all user stories

- [x] T011 Create `BaseEntity.cs` with `Id`, `CreatedAt`, `UpdatedAt`, `IsActive` in `src/POS.Domain/Entities/`
- [x] T012 [P] Define all domain enums: `PaymentMethod`, `SaleStatus`, `StockMovementType` in `src/POS.Domain/Enums/`
- [x] T013 Define `IRepository<T>` generic interface in `src/POS.Domain/Interfaces/IRepository.cs`
- [x] T014 Define `IUnitOfWork` interface in `src/POS.Domain/Interfaces/IUnitOfWork.cs`
- [x] T015 Extend `IdentityUser` → `AppUser` (`FullName`, `IsActive`, `CreatedAt`) in `src/POS.Infrastructure/Identity/AppUser.cs`
- [x] T016 Create `AppDbContext` extending `IdentityDbContext<AppUser>` in `src/POS.Infrastructure/Data/AppDbContext.cs`
- [x] T017 Implement `Repository<T>` (generic) in `src/POS.Infrastructure/Repositories/Repository.cs`
- [x] T018 Implement `UnitOfWork` with lazy-initialized repositories in `src/POS.Infrastructure/Repositories/UnitOfWork.cs`
- [x] T019 Create `IdentitySeeder` — seeds Admin/Cashier roles + `admin@shoppos.com` in `src/POS.Infrastructure/Identity/IdentitySeeder.cs`
- [x] T020 Register infrastructure DI in `src/POS.Infrastructure/Extensions/ServiceCollectionExtensions.cs`
- [x] T021 Register application DI in `src/POS.Application/Extensions/ServiceCollectionExtensions.cs`
- [x] T022 Create EF Core initial migration (`InitialCreate`) targeting `src/POS.Infrastructure`
- [x] T023 [P] Add EF Core entity configurations for `Category`, `Customer`, `StockMovement` (only Product/Sale/SaleItem configured)
- [x] T024 [P] Write `GlobalExceptionHandler` middleware for `POS.API` (catches unhandled exceptions → 500 JSON response)
- [ ] T025 [P] Add `Serilog` to both API and Web projects for structured logging to file + console

**Checkpoint**: `dotnet ef database update` runs clean; roles + admin seeded; solution builds ✅

---

## Phase 3: User Story 1 — Authentication & User Management (Priority: P1) 🎯 MVP

**Goal**: Admin can log in, receive a JWT token, register new cashiers, and change passwords. Cashiers can log in and change their own passwords.

**Independent Test**: POST `/api/auth/login` with seeded admin creds returns 200 + JWT. Use token on a protected endpoint (GET `/api/categories`) — returns 200. Unauthenticated request returns 401.

### Implementation

- [x] T026 [P] [US1] Define all Auth DTOs (`LoginDto`, `AuthResponseDto`, `RegisterDto`, `ChangePasswordDto`) in `src/POS.Application/DTOs/AuthDto.cs`
- [x] T027 [P] [US1] Define `IAuthService` interface in `src/POS.Application/Interfaces/IAuthService.cs`
- [x] T028 [US1] Implement `AuthService` (JWT signing, UserManager verify) in `src/POS.Infrastructure/Services/AuthService.cs`
- [x] T029 [US1] Configure JWT Bearer middleware in `src/POS.API/Program.cs`
- [x] T030 [US1] Implement `AuthController` (login, register, change-password) in `src/POS.API/Controllers/AuthController.cs`
- [x] T031 [US1] Implement `Login.razor` page with email/password form in `src/POS.Web/Components/Pages/Login.razor`
- [x] T032 [US1] Implement `AuthStateService` singleton for Blazor session in `src/POS.Web/Services/AuthStateService.cs`
- [x] T033 [P] [US1] Add refresh token support: `RefreshToken` table, `ITokenService`, 15min access / 7day refresh
- [x] T034 [P] [US1] Add user management page (Admin only): list users, toggle active/inactive in `src/POS.Web/Components/Pages/Admin/Users.razor`
- [x] T035 [P] [US1] Add GET `/api/auth/me` endpoint returning current user profile

**Checkpoint**: Login flow works end-to-end; JWT validated on protected routes; Cashier role blocked from Admin endpoints ✅

---

## Phase 4: User Story 2 — Category & Product Management (Priority: P1) 🎯 MVP

**Goal**: Admin can create, update, soft-delete categories and products. All authenticated users can browse and search products.

**Independent Test**: Admin creates a category, creates a product in it, updates the product's price, searches by SKU — all return correct data. Cashier attempting DELETE receives 403.

### Implementation

- [x] T036 [P] [US2] Create `Category` and `Product` entities in `src/POS.Domain/Entities/`
- [x] T037 [P] [US2] Define all Category DTOs + `ICategoryService` interface
- [x] T038 [P] [US2] Define all Product DTOs + `IProductService` interface
- [x] T039 [P] [US2] Implement `CategoryService` in `src/POS.Application/Services/CategoryService.cs`
- [x] T040 [P] [US2] Implement `ProductService` in `src/POS.Application/Services/ProductService.cs`
- [x] T041 [P] [US2] Configure `ProductConfiguration` (SKU unique index, decimal columns) in `src/POS.Infrastructure/Data/Configurations/ProductConfiguration.cs`
- [x] T042 [P] [US2] Implement `CategoriesController` in `src/POS.API/Controllers/CategoriesController.cs`
- [x] T043 [P] [US2] Implement `ProductsController` with search + low-stock endpoints in `src/POS.API/Controllers/ProductsController.cs`
- [x] T044 [P] [US2] Build `Categories/Index.razor` — table + inline create/edit modal in `src/POS.Web/Components/Pages/Categories/`
- [x] T045 [US2] Build `Products/Index.razor` — table + search + create/edit modal in `src/POS.Web/Components/Pages/Products/`
- [ ] T046 [P] [US2] Add product image upload to local `wwwroot/uploads/` or Azure Blob (configure in `appsettings.json`)
- [ ] T047 [P] [US2] Add barcode generation (SKU → barcode image) to product detail page
- [ ] T048 [P] [US2] Add bulk product import from CSV (`POST /api/products/import`)

**Checkpoint**: Full Category + Product CRUD functional; role-based access enforced; search returns results ✅

---

## Phase 5: User Story 3 — Customer Management (Priority: P2)

**Goal**: Cashiers and admins can register customers, search by name/phone/email, and view loyalty point balances.

**Independent Test**: Create customer → search by phone → update address → verify loyalty points increment after sale is processed.

### Implementation

- [x] T049 [P] [US3] Create `Customer` entity in `src/POS.Domain/Entities/Customer.cs`
- [x] T050 [P] [US3] Define Customer DTOs + `ICustomerService` interface
- [x] T051 [US3] Implement `CustomerService` in `src/POS.Application/Services/CustomerService.cs`
- [x] T052 [US3] Implement `CustomersController` in `src/POS.API/Controllers/CustomersController.cs`
- [x] T053 [US3] Build `Customers/Index.razor` — table + search + create/edit modal in `src/POS.Web/Components/Pages/Customers/`
- [ ] T054 [P] [US3] Add customer purchase history page — GET `/api/customers/{id}/sales` in `src/POS.Web/Components/Pages/Customers/History.razor`
- [ ] T055 [P] [US3] Add loyalty points redemption: deduct points as discount during sale (rule: 100pts = 1 currency unit)
- [ ] T056 [P] [US3] Export customer list to CSV (`GET /api/customers/export`)

**Checkpoint**: Customer CRUD functional; search works; loyalty points auto-awarded after sale ✅ (points awarded in SaleService)

---

## Phase 6: User Story 4 — POS Terminal / Sales Processing (Priority: P1) 🎯 MVP

**Goal**: Cashier selects products, applies discount, selects payment method, processes sale. Stock decrements automatically. Invoice number generated. Customer loyalty points awarded.

**Independent Test**: Add 3 products to cart → set 10% discount → process Cash payment → verify: Sale row created, SaleItems created, StockMovement (Sale type) per product, invoice number formatted `INV-YYYYMMDD-XXXX`, customer loyalty points incremented.

### Implementation

- [x] T057 [P] [US4] Create `Sale` and `SaleItem` entities in `src/POS.Domain/Entities/`
- [x] T058 [P] [US4] Define all Sale DTOs (`CreateSaleDto`, `SaleDto`, `SaleSummaryDto`, `SaleItemDto`, `CreateSaleItemDto`)
- [x] T059 [P] [US4] Define `ISaleService` interface in `src/POS.Application/Interfaces/ISaleService.cs`
- [x] T060 [US4] Implement `SaleService` — cart processing, stock decrement, loyalty points, invoice number generation in `src/POS.Application/Services/SaleService.cs`
- [x] T061 [P] [US4] Configure `SaleConfiguration` + `SaleItemConfiguration` (cascade delete, unique invoice) in `src/POS.Infrastructure/Data/Configurations/`
- [x] T062 [US4] Implement `SalesController` (list, get, create, cancel, PDF download) in `src/POS.API/Controllers/SalesController.cs`
- [x] T063 [US4] Build `POSTerminal.razor` — product grid + cart + customer lookup + payment in `src/POS.Web/Components/Pages/Sales/POSTerminal.razor`
- [x] T064 [US4] Build `SalesHistory.razor` — filterable table + detail modal + PDF link in `src/POS.Web/Components/Pages/Sales/SalesHistory.razor`
- [x] T065 [P] [US4] Add quantity validation: prevent adding to cart if `Quantity > StockQuantity`
- [ ] T066 [P] [US4] Add sale hold/park feature: save cart to session, restore later
- [ ] T067 [P] [US4] Add receipt printer integration (`ESC/POS` protocol, `POST /api/sales/{id}/print`)
- [ ] T068 [P] [US4] Add split payment support (e.g. part Cash + part Card)

**Checkpoint**: End-to-end sale completes; stock decrements; invoice number assigned; history searchable by date range ✅

---

## Phase 7: User Story 5 — Inventory Tracking (Priority: P2)

**Goal**: Admin can view stock movement history, manually adjust stock (purchase/adjustment/return), and be alerted to low-stock items.

**Independent Test**: Admin adjusts stock (+50 Purchase) on a product → movement record created with correct `PreviousStock`/`NewStock` → product's `StockQuantity` updated → movement appears in history list.

### Implementation

- [x] T069 [P] [US5] Create `StockMovement` entity in `src/POS.Domain/Entities/StockMovement.cs`
- [x] T070 [P] [US5] Define Stock DTOs (`StockAdjustmentDto`, `StockMovementDto`) + `IInventoryService` interface
- [x] T071 [US5] Implement `InventoryService` in `src/POS.Application/Services/InventoryService.cs`
- [x] T072 [US5] Implement `InventoryController` in `src/POS.API/Controllers/InventoryController.cs`
- [x] T073 [US5] Build `Inventory/Index.razor` — movement history table + stock adjust modal in `src/POS.Web/Components/Pages/Inventory/`
- [ ] T074 [P] [US5] Add low-stock notification banner on `Dashboard.razor` — link to product list filtered by low-stock
- [ ] T075 [P] [US5] Add stock movement export to CSV (`GET /api/inventory/movements/export`)
- [ ] T076 [P] [US5] Add purchase order workflow: `PurchaseOrder` entity, receive goods → auto-create stock movements

**Checkpoint**: Stock adjustments persist; automatic Sale movements created on each POS transaction ✅ (wired in SaleService)

---

## Phase 8: User Story 6 — Invoice Generation (Priority: P2)

**Goal**: Any authenticated user can download a PDF invoice for any completed sale. Invoice shows line items, totals, tax breakdown, payment method, and shop branding.

**Independent Test**: Process a sale → GET `/api/sales/{id}/invoice/pdf` → response is `application/pdf` with correct invoice number, all line items, and correct total.

### Implementation

- [x] T077 [P] [US6] Define `IInvoiceService` interface in `src/POS.Application/Interfaces/IInvoiceService.cs`
- [x] T078 [US6] Implement `InvoiceService` using QuestPDF with branded layout in `src/POS.Infrastructure/Services/InvoiceService.cs`
- [x] T079 [US6] Add `GET /api/sales/{id}/invoice/pdf` endpoint in `SalesController`
- [x] T080 [US6] Add PDF download link in `SalesHistory.razor` (opens in new tab)
- [x] T081 [P] [US6] Add shop logo/name/address to invoice (read from `appsettings.json` → `Shop:Name`, `Shop:Address`, `Shop:Phone`)
- [ ] T082 [P] [US6] Add thermal receipt format (58mm paper width, condensed layout) via query param `?format=thermal`
- [ ] T083 [P] [US6] Add email invoice: `POST /api/sales/{id}/invoice/email` sends PDF attachment via SMTP

**Checkpoint**: PDF downloads correctly; all line items, tax, discount, and total visible ✅

---

## Phase 9: User Story 7 — Reports & Dashboard (Priority: P2)

**Goal**: Admin and Cashier see today's KPIs on the dashboard. Admin can generate date-range sales reports (revenue, profit, top products, payment methods) and inventory reports (stock levels, valuation).

**Independent Test**: Dashboard loads with correct today's sales total (matches sum of today's completed sales). Sales report for last 30 days matches manual sum of Sales table. Inventory report shows correct stock value (StockQuantity × CostPrice per product).

### Implementation

- [x] T084 [P] [US7] Define all Report + Dashboard DTOs (`DashboardDto`, `SalesReportDto`, `InventoryReportDto`, etc.)
- [x] T085 [P] [US7] Define `IReportService` interface in `src/POS.Application/Interfaces/IReportService.cs`
- [x] T086 [US7] Implement `ReportService` (dashboard, sales report, inventory report) in `src/POS.Application/Services/ReportService.cs`
- [x] T087 [US7] Implement `ReportsController` in `src/POS.API/Controllers/ReportsController.cs`
- [x] T088 [US7] Build `Dashboard.razor` — stat cards + top products + recent sales + weekly bar chart in `src/POS.Web/Components/Pages/Dashboard.razor`
- [x] T089 [P] [US7] Build `Reports/SalesReport.razor` — date picker + KPI cards + daily table + top products in `src/POS.Web/Components/Pages/Reports/SalesReport.razor`
- [x] T090 [P] [US7] Build `Reports/InventoryReport.razor` — stock level table + valuation summary in `src/POS.Web/Components/Pages/Reports/InventoryReport.razor`
- [x] T091 [P] [US7] Refactor `ReportService` to use efficient EF Core queries (replace in-memory LINQ with SQL projections)
- [ ] T092 [P] [US7] Add sales trend chart (30-day line chart using Canvas API or Chart.js embedded)
- [ ] T093 [P] [US7] Add export to Excel for sales report (`GET /api/reports/sales/export?from=&to=` using `ClosedXML`)
- [x] T094 [P] [US7] Add report caching (`IMemoryCache`, 5min TTL) to prevent repeated heavy queries

**Checkpoint**: Dashboard KPIs match database; sales report date filter works; inventory valuation correct ✅

---

## Phase 10: Polish & Cross-Cutting Concerns

**Purpose**: Quality, performance, and production-readiness improvements across all stories

- [x] T095 [P] Add `FluentValidation` to API layer — validate all request DTOs with descriptive error messages
- [ ] T096 [P] Add `Polly` retry policy to `PosApiService` HTTP client in `POS.Web` (3 retries, exponential backoff)
- [ ] T097 [P] Add `IMemoryCache` to `CategoryService` and `ProductService` (short TTL — 30s) to reduce DB round-trips on POS Terminal
- [x] T098 [P] Add EF Core query optimization: add indexes on `Product.SKU`, `Sale.SaleDate`, `Sale.InvoiceNumber`, `StockMovement.ProductId`
- [ ] T099 Add integration tests project `POS.Tests` with `WebApplicationFactory` for API smoke tests
- [x] T100 [P] Add health check endpoints: `GET /health` (API) checking DB connectivity and app status
- [x] T101 [P] Add rate limiting (`builder.Services.AddRateLimiter`) to auth endpoints — 5 requests/min per IP
- [x] T102 Configure `appsettings.Production.json` with environment variable overrides for connection string + JWT key
- [x] T103 [P] Write `CLAUDE.md` documenting project structure, run commands, and architecture decisions
- [ ] T104 [P] Add `Dockerfile` for `POS.API` and `POS.Web` with multi-stage build

---

## Dependencies & Execution Order

### Phase Dependencies

```
Phase 1 (Setup)         → no dependencies
Phase 2 (Foundational)  → requires Phase 1
Phase 3 (Auth)          → requires Phase 2
Phase 4 (Products)      → requires Phase 2
Phase 5 (Customers)     → requires Phase 2
Phase 6 (Sales/POS)     → requires Phase 4 + Phase 5
Phase 7 (Inventory)     → requires Phase 4 + Phase 6
Phase 8 (Invoices)      → requires Phase 6
Phase 9 (Reports)       → requires Phase 6 + Phase 7
Phase 10 (Polish)       → requires all phases complete
```

### User Story Dependencies

| Story | Depends On | Can Parallel With |
|---|---|---|
| US1 Auth | Phase 2 | US2, US3 |
| US2 Products | Phase 2 | US1, US3 |
| US3 Customers | Phase 2 | US1, US2 |
| US4 Sales | US2 + US3 | US5 (partially) |
| US5 Inventory | US2 + US4 | US6, US7 |
| US6 Invoices | US4 | US5, US7 |
| US7 Reports | US4 + US5 | US6 |

### Parallel Opportunities

```
# After Phase 2 complete — run in parallel:
Developer A → US1 (Auth)
Developer B → US2 (Products + Categories)
Developer C → US3 (Customers)

# After US2 + US3 complete:
Developer A → US4 (POS Terminal) — critical path
Developer B → remaining US2/US3 polish

# After US4 complete — run in parallel:
Developer A → US5 (Inventory)
Developer B → US6 (Invoices)
Developer C → US7 (Reports)
```

---

## Progress Summary

| Phase | Total Tasks | Done | Remaining |
|---|---|---|---|
| Phase 1 — Setup | 10 | 7 | 3 |
| Phase 2 — Foundation | 15 | 12 | 3 |
| Phase 3 — Auth (US1) | 10 | 8 | 2 |
| Phase 4 — Products (US2) | 13 | 11 | 3 (T046–T048) |
| Phase 5 — Customers (US3) | 8 | 5 | 3 (T054–T056) |
| Phase 6 — Sales/POS (US4) | 12 | 10 | 4 (T065–T068) |
| Phase 7 — Inventory (US5) | 8 | 5 | 3 (T074–T076) |
| Phase 8 — Invoices (US6) | 7 | 4 | 3 (T081–T083) |
| Phase 9 — Reports (US7) | 11 | 7 | 4 (T091–T094) |
| Phase 10 — Polish | 10 | 0 | 10 |
| **TOTAL** | **104** | **69** | **38** |

---

## MVP Scope (Minimum Viable Product)

Complete these phases for a working, deployable POS:

1. ✅ Phase 1 + 2 — Infrastructure
2. ✅ Phase 3 — Login + JWT
3. ✅ Phase 4 — Product catalog
4. ✅ Phase 5 — Customers
5. ✅ Phase 6 — POS terminal + sales
6. ✅ Phase 8 — PDF invoices
7. ✅ Phase 9 — Dashboard

**MVP is already built.** Remaining tasks (38) are enhancements, optimizations, and production hardening.

---

## Implementation Strategy

### Next Priority (Recommended Order)

1. **T023** — Add missing entity configurations for Category, Customer, StockMovement
2. **T024** — Global exception handler middleware
3. **T033** — Refresh token support (security)
4. **T065** — Cart quantity validation fix
5. **T091** — Optimize ReportService queries (performance)
6. **T095** — FluentValidation (input safety)
7. **T099** — Integration test project
8. **T081** — Shop branding in PDF invoice

### Production Readiness Checklist

- [ ] Change JWT secret in `appsettings.json` (currently hardcoded)
- [ ] Set up SQL Server (not LocalDB) for production
- [ ] Configure HTTPS with real certificate
- [ ] Enable CORS to specific origins only (remove `AllowAll`)
- [ ] Set up log storage (Serilog → file/seq/App Insights)
- [ ] Run `dotnet ef database update` on production server

---

*Generated by `/speckit.tasks` · ShopPOS · 2026-06-22*

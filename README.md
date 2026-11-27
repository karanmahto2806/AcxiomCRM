# AcxiomCRM

Role-based Customer Relationship Management (CRM) web application built with **ASP.NET Core 8 MVC**, **Entity Framework Core (MySQL)**, **ASP.NET Core Identity**, **Bootstrap 5**, **Chart.js**, and **Swagger/OpenAPI**.

---

## Core Features & Security
- **CRM Modules:** Customers, Leads (with workflow status rules & transactional Lead-to-Customer/Opportunity conversion), Opportunities (weighted pipeline calculation `Amount × Probability / 100`), Follow-Ups (upcoming/overdue tracking), Activities (`Call`, `Meeting`, `Email`, `Task`), User & Role Management, Reports (8 reports + CSV export), and Append-Only Audit Log.
- **Dashboard Analytics:** 8 role-scoped KPI cards, date filters (`Today`, `This Week`, `This Month`, `Custom Range`, `All Time`), and 3 Chart.js charts (Lead Status, Opportunity Pipeline, Monthly Sales).
- **3-Level Validation:** Client-side Razor/unobtrusive validation (`Required`, `Email`, `Phone`, `Length`, `Date`, `Numeric`), mandatory server-side validation, and business rules (`Customer` Email/Phone uniqueness & duplicate prevention, `Opportunity` `Amount > 0` / `Probability 0–100` / non-past `ExpectedCloseDate`, non-past `FollowUpDate`).
- **Security Controls:** ASP.NET Core Identity password hashing, 8+ character complexity policy, 5-attempt account lockout, server-side RBAC + ownership checks, `[AutoValidateAntiforgeryToken]` on MVC POSTs, EF Core parameterized queries, rate-limited `/api/auth/login`, and no hardcoded credentials in source control.

---

## Architecture
- `AcxiomCRM/Models` — CRM entities (`Customer`, `Lead`, `Opportunity`, `FollowUp`, `ActivityRecord`, `AuditLog`, `ApplicationUser`, `CrmConstants`)
- `AcxiomCRM/Data` — `ApplicationDbContext`, `RoleNames`, `Policies`, `DbInitializer`, EF Core migrations
- `AcxiomCRM/Services` — Business logic, validation, role/ownership scope, audit logging, dashboard analytics, reporting
- `AcxiomCRM/Validation` — Custom dual client/server validation attributes (`NotInPastDateAttribute`)
- `AcxiomCRM/ViewModels` — MVC UI view models
- `AcxiomCRM/DTOs` — REST API request/response DTOs
- `AcxiomCRM/Controllers` & `Controllers/Api` — Thin MVC controllers and secured REST API controllers
- `AcxiomCRM/Views`, `wwwroot/css`, `wwwroot/js` — Razor Bootstrap views, styles, and external JS (client validation & Chart.js)

---

## Prerequisites
- **.NET 8 SDK** (`8.0.x`)
- **MySQL 8.0 Server** (running locally on port `3306`)
- **EF Core CLI tool:**
  ```powershell
  dotnet tool install --global dotnet-ef --version "8.*"
  ```

---

## Setup & Run (Local Development)

1. **Configure MySQL & Seed Admin Secrets** *(never hard-code credentials in `appsettings.json`)*:
   ```powershell
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=acxiom_crm;User=YOUR_USER;Password=YOUR_PASSWORD;" --project AcxiomCRM/AcxiomCRM.csproj
   dotnet user-secrets set "SeedAdmin:Email" "admin@acxiomcrm.local" --project AcxiomCRM/AcxiomCRM.csproj
   dotnet user-secrets set "SeedAdmin:Password" "YOUR_STRONG_PASSWORD" --project AcxiomCRM/AcxiomCRM.csproj
   ```

2. **Apply EF Core Migrations to MySQL**:
   ```powershell
   dotnet ef database update --project AcxiomCRM/AcxiomCRM.csproj
   ```

3. **Run the Application**:
   ```powershell
   dotnet run --project AcxiomCRM/AcxiomCRM.csproj
   ```
   - **Web UI:** `https://localhost:7015` (or `http://localhost:5204`)
   - **Swagger API Docs (Development):** `/swagger`

---

## Roles & Access Scope
- **Admin:** Full administration (Users, Roles, Audit Log, all CRM records & all 8 reports)
- **Manager:** Team-wide CRM records, sales pipeline, and management/team reports
- **SalesExecutive:** Assigned/own Customers, Leads, Opportunities, Follow-Ups, Activities, and scoped reports

---

## REST API Endpoints
| Method | Endpoint | Purpose | Access |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/auth/login` | Authenticate user | Public (Rate limited) |
| `POST` | `/api/auth/logout` | Terminate session | Authenticated |
| `GET` | `/api/customers` | List/search customers | Authorized (Scoped) |
| `GET` | `/api/customers/{id}` | Get customer by ID | Authorized (Scoped) |
| `POST` | `/api/customers` | Create customer | Authorized |
| `PUT` | `/api/customers/{id}` | Update customer | Authorized (Scoped) |
| `DELETE` | `/api/customers/{id}` | Delete/deactivate customer | Authorized (Scoped) |
| `GET` | `/api/leads` | List/filter leads | Authorized (Scoped) |
| `POST` | `/api/leads` | Create lead | Authorized |
| `GET` | `/api/opportunities` | List/filter opportunities | Authorized (Scoped) |
| `POST` | `/api/opportunities` | Create opportunity | Authorized |
| `GET` | `/api/followups` | List/filter follow-ups | Authorized (Scoped) |
| `POST` | `/api/followups` | Create follow-up | Authorized |
| `GET` | `/api/reports/pipeline` | Stage-wise pipeline summary | Manager / Admin |

# AcxiomCRM

Role-based Customer Relationship Management (CRM) web application built with **ASP.NET Core 8 MVC**, **Entity Framework Core (MySQL)**, **ASP.NET Core Identity**, **Bootstrap 5**, **Chart.js**, and **Swagger/OpenAPI**.

## Architecture
- `AcxiomCRM/Models` — CRM entities (`Customer`, `Lead`, `Opportunity`, `FollowUp`, `ActivityRecord`, `AuditLog`, `ApplicationUser`)
- `AcxiomCRM/Data` — `ApplicationDbContext`, `RoleNames`, `Policies`, `DbInitializer`, EF Core migrations
- `AcxiomCRM/Services` — Business logic, validation, role/ownership scope, audit logging, dashboard analytics, reporting
- `AcxiomCRM/ViewModels` — MVC UI view models
- `AcxiomCRM/DTOs` — REST API request/response DTOs
- `AcxiomCRM/Controllers` & `Controllers/Api` — Thin MVC controllers and secured REST API controllers
- `AcxiomCRM/Views` & `wwwroot/js` — Razor Bootstrap views and external JavaScript (client validation & Chart.js)

## Setup & Run (Local Development)

1. **Configure MySQL & Seed Admin Secrets** (never hard-code credentials in `appsettings.json`):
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
   - Web UI: `https://localhost:7015` (or `http://localhost:5204`)
   - Swagger API Docs (Development): `/swagger`

## Roles
- **Admin:** Full administration (Users, Roles, Audit Log, all CRM records & reports)
- **Manager:** Team-wide CRM records, sales pipeline, and management reports
- **SalesExecutive:** Assigned/own Customers, Leads, Opportunities, Follow-Ups, Activities, and scoped reports

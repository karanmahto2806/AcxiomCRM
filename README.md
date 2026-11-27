# AcxiomCRM

AcxiomCRM is a web-based **Customer Relationship Management (CRM)** application built with **ASP.NET Core 8 MVC**, **Entity Framework Core**, **MySQL**, and **Bootstrap 5**. It helps sales teams manage customers, track leads, convert prospects into deals, schedule follow-ups, monitor sales pipelines, and review activity reports with role-based access control.

## What You Can Do in AcxiomCRM

* **Manage Customers:** Add, search, filter, update, and view customer profiles along with their linked deals, follow-ups, and activities. Duplicate emails and phone numbers are automatically blocked.
* **Track & Convert Leads:** Capture leads, update their stage (`New` → `Contacted` → `Qualified`), and convert qualified leads directly into a Customer and an Opportunity in one click.
* **Monitor the Sales Pipeline:** Track opportunities across stages (`Qualification`, `Proposal`, `Negotiation`, `Won`, `Lost`) with probability percentages and weighted revenue calculations.
* **Schedule Follow-Ups & Activities:** Stay on top of upcoming or overdue follow-ups and log daily `Call`, `Meeting`, `Email`, and `Task` activities.
* **View Dashboard & Charts:** Track 8 live KPI cards, filter by date (`Today`, `This Week`, `This Month`, `Custom Range`, `All Time`), and view interactive **Chart.js** graphs.
* **Generate Reports:** View and export CSV reports for Customers, Leads, Follow-Ups, Opportunities, Pipeline, Sales Conversion, User Activity, and Audit Logs.
* **Keep Data Secure:** Built with ASP.NET Core Identity (password hashing, 8+ character complexity, account lockout after 5 failed logins), CSRF anti-forgery protection, role-based authorization, and an append-only Audit Log.

## User Roles

| Role | What They Can Access |
| :--- | :--- |
| **Admin** | Full access to all CRM records, all 8 reports, User & Role Management, and the Audit Log. |
| **Manager** | Team-wide Customers, Leads, Opportunities, Follow-Ups, Activities, Pipeline, and Management Reports. |
| **SalesExecutive** | Only their own or assigned Customers, Leads, Opportunities, Follow-Ups, Activities, and personal reports. |

## Project Folder Structure

```text
AcxiomCRM/
├── AcxiomCRM.sln                  # Visual Studio / .NET solution file
├── README.md                      # Project documentation & setup guide
└── AcxiomCRM/                     # Main ASP.NET Core 8 MVC + API project
    ├── Program.cs                 # App startup, Identity, EF Core, policies, Swagger
    ├── appsettings.json           # App settings (DB password stored via User Secrets)
    ├── Controllers/               # Thin MVC controllers
    │   └── Api/                   # Secured REST API controllers (/api/*)
    ├── Models/                    # Database entities (Customer, Lead, Opportunity, etc.)
    ├── Data/                      # ApplicationDbContext, roles, policies, DbInitializer
    ├── Migrations/                # EF Core MySQL database migrations
    ├── Services/                  # Business logic, validation, scoping, audit & reports
    ├── ViewModels/                # UI models passed to Razor views
    ├── DTOs/                      # Request/response models for REST APIs
    ├── Validation/                # Custom client/server validators (NotInPastDateAttribute)
    ├── Views/                     # Bootstrap 5 Razor UI pages
    └── wwwroot/                   # Static frontend assets
        ├── css/                   # Custom styles (site.css)
        └── js/                    # Client validation & Chart.js scripts
```

## Getting Started (Step-by-Step)

### 1. What You Need Installed
* [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
* [MySQL 8.0 Server](https://dev.mysql.com/downloads/mysql/) (running locally on port `3306`)
* EF Core CLI tool (run once if not installed):
  ```powershell
  dotnet tool install --global dotnet-ef --version "8.*"
  ```

### 2. Clone the Repository
```powershell
git clone https://github.com/karanmahto2806/AcxiomCRM.git
cd AcxiomCRM
```

### 3. Add Your MySQL & Admin Credentials Safely
Instead of saving passwords inside `appsettings.json`, store them locally using **.NET User Secrets**:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost;Port=3306;Database=acxiom_crm;User=YOUR_MYSQL_USER;Password=YOUR_MYSQL_PASSWORD;" --project AcxiomCRM/AcxiomCRM.csproj
dotnet user-secrets set "SeedAdmin:Email" "admin@acxiomcrm.local" --project AcxiomCRM/AcxiomCRM.csproj
dotnet user-secrets set "SeedAdmin:Password" "ChooseAStrongPassword@1" --project AcxiomCRM/AcxiomCRM.csproj
```

*(Make sure your Admin password has at least 8 characters with uppercase, lowercase, a number, and a symbol.)*

### 4. Create the Database
Run the EF Core migrations to create the `acxiom_crm` schema and tables in MySQL:
```powershell
dotnet ef database update --project AcxiomCRM/AcxiomCRM.csproj
```

### 5. Run the App
```powershell
dotnet run --project AcxiomCRM/AcxiomCRM.csproj
```

Once running, open your browser:
* **Web App:** `http://localhost:5204` (or `https://localhost:7015`)
* **Swagger API Explorer:** `http://localhost:5204/swagger`

Sign in using the `SeedAdmin` email and password you configured in Step 3, or click **Register** on the login page to create a new `SalesExecutive` account.

## REST API Overview

All protected API endpoints require authentication and return JSON DTOs (passwords and internal database entities are never exposed).

| Method | Endpoint | Description | Access |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/auth/login` | Sign in (rate limited) | Public |
| `POST` | `/api/auth/logout` | Sign out | Authenticated |
| `GET` | `/api/customers` | List or search customers | Authorized |
| `GET` | `/api/customers/{id}` | Get a single customer | Authorized |
| `POST` | `/api/customers` | Create a new customer | Authorized |
| `PUT` | `/api/customers/{id}` | Update a customer | Authorized |
| `DELETE` | `/api/customers/{id}` | Delete or deactivate a customer | Authorized |
| `GET` | `/api/leads` | List or filter leads | Authorized |
| `POST` | `/api/leads` | Create a new lead | Authorized |
| `GET` | `/api/opportunities` | List or filter opportunities | Authorized |
| `POST` | `/api/opportunities` | Create a new opportunity | Authorized |
| `GET` | `/api/followups` | List or filter follow-ups | Authorized |
| `POST` | `/api/followups` | Schedule a new follow-up | Authorized |
| `GET` | `/api/reports/pipeline` | Stage-wise pipeline summary | Manager / Admin |

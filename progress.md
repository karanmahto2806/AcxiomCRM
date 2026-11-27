# AcxiomCRM — Project Progress Tracker

> **Project:** AcxiomCRM (ASP.NET Core MVC + EF Core + ASP.NET Core Identity + Bootstrap + Chart.js + REST API)
> **Workspace:** `c:\Users\karan\Downloads\Acxiom Technical Project`
> **Legend:** `[ ]` Pending | `[-]` In Progress | `[x]` Completed

---

## Phase 1: Setup, Foundation & Security Core

- [x] **Step 0 — Environment & Tooling Setup**
  - [x] Install / verify .NET SDK (.NET 8 LTS or .NET 9) — `8.0.428` installed & added to User `PATH`
  - [x] Install / verify `dotnet-ef` CLI tool — `8.0.34` installed
  - [x] Choose and verify Database Provider — **MySQL 8.0** (`MySQL80` service running on port `3306`)

- [x] **Step 1 — Solution Structure & Database Setup**
  - [x] Create ASP.NET Core MVC project (`Controllers`, `Models`, `Data`, `Services`, `ViewModels`, `Views`, `DTOs`, `Controllers/Api`)
  - [x] Configure `ApplicationDbContext` (EF Core with `Pomelo.EntityFrameworkCore.MySql`)
  - [x] Configure connection string securely (`appsettings.json` placeholder + User Secrets initialized — no hardcoded credentials in source control)

- [x] **Step 2 — Identity, Users, Roles & Authentication**
  - [x] Configure ASP.NET Core Identity (`ApplicationUser : IdentityUser`, `IdentityRole`) — no custom password tables
  - [x] Configure password policy (min 8 chars + character classes) and account lockout (threshold + duration)
  - [x] Implement Login, Register, Logout, and Access Denied flows
  - [x] Seed default roles (`Admin`, `Manager`, `SalesExecutive`) and default Admin user

- [x] **Step 3 — Role-Based Authorization (RBAC) & Scope Rules**
  - [x] Implement server-side authorization policies (`Admin`, `Manager`, `SalesExecutive`)
  - [x] Implement record ownership & team/business scope enforcement
  - [x] Enforce `[ValidateAntiForgeryToken]` on all state-changing MVC POST forms

---

## Phase 2: UI Shell & Core CRM Entities

- [x] **Step 4 — Common UI Layout, Navigation & Dashboard Shell**
  - [x] Build responsive Bootstrap layout (`_Layout.cshtml`) for desktop & tablet
  - [x] Display role-based navigation links and user menu
  - [x] Add consistent alerts/notifications, confirmation dialogs for destructive actions, and pagination helpers
  - [x] Redirect authenticated users to Dashboard shell after login

- [x] **Step 5 — Database Entities & Initial Migrations**
  - [x] Create mandatory entities: `Customer`, `Lead`, `Opportunity`, `FollowUp`, `Activity`, `AuditLog`
  - [x] Configure relationships, foreign keys, indexes, string lengths, and unique constraints (`Customer` Email & Phone)
  - [x] Run initial EF Core migration and create database

- [x] **Step 6 — User & Role Management Module (Admin)**
  - [x] Create, edit, activate/deactivate, and search users
  - [x] Assign primary role (`Admin`, `Manager`, `SalesExecutive`)
  - [x] Display account status and lockout status; allow Admin unlock & secure password reset
  - [x] Ensure password hashes and security-sensitive fields are never exposed in UI/DTOs/logs

---

## Phase 3: CRM Business Modules & Workflows

- [x] **Step 7 — Customer Management**
  - [x] Full CRUD + Details + customer activity history
  - [x] Search & filter (Customer Name, Email, Phone, Company)
  - [x] Enforce unique Email & Phone and prevent duplicate customer creation

- [x] **Step 8 — Lead Management & Lead Conversion Workflow**
  - [x] Full CRUD + Details + assignment to Sales Executive
  - [x] Search & filter (Lead Name, Company, Status, Assigned User)
  - [x] Enforce valid status workflow (`New`, `Contacted`, `Qualified`, `Unqualified`, `Converted`, `Lost`)
  - [x] Implement Lead Conversion to `Customer` / `Opportunity`

- [x] **Step 9 — Follow-Up & Activity Management**
  - [x] Follow-Ups: CRUD against Customer/Lead/Opportunity, statuses (`Planned`, `Completed`, `Missed`, `Cancelled`), upcoming & overdue views
  - [x] Follow-Up search & filter (Date, Status, Assigned User, Related Customer/Lead)
  - [x] Activities: CRUD for `Call`, `Meeting`, `Email`, `Task` + search & filter (Activity Type, Date, Status, Assigned User)

- [x] **Step 10 — Opportunity Management & Sales Pipeline**
  - [x] Full CRUD + Details + stages (`Qualification`, `Proposal`, `Negotiation`, `Won`, `Lost`)
  - [x] Weighted pipeline calculation (`Amount * Probability / 100`)
  - [x] Search & filter (Opportunity Name, Customer, Stage, Status)

---

## Phase 4: Validation, Auditing, APIs & Analytics

- [x] **Step 11 — Complete 3-Level Validation (Client + Server + Business)**
  - [x] Client-side Razor/unobtrusive validation (`Required`, `Email`, `Phone`, `Length`, `Date`, `Numeric`)
  - [x] Server-side validation on all POST/PUT endpoints & MVC actions (including FK checks)
  - [x] Business rules: Opportunity `Amount > 0`, `Probability` 0–100, `ExpectedCloseDate` not in past; Follow-Up `FollowUpDate` not earlier than today; Lead status & expected value rules

- [x] **Step 12 — Audit Logging System**
  - [x] Implement append-oriented `IAuditService` (`UserId`, `Action`, `EntityName`, `RecordId`, `OldValue`, `NewValue`, `CreatedDate`, `IpAddress`)
  - [x] Hook into `Login`, `Failed Login`, `Logout`, `Lockout/Unlock`, `Create`, `Update`, `Delete`, `Lead Conversion`, `Role Change`, `Security` events
  - [x] Build Admin Audit Log viewer with filters (User, Module, Action, Date Range) and protect records from edit/delete

- [x] **Step 13 — REST API Layer (DTOs, Auth, Rate Limiting & Docs)**
  - [x] Auth API: `POST /api/auth/login` (with rate limiting), `POST /api/auth/logout`
  - [x] Customers API: `GET/POST /api/customers`, `GET/PUT/DELETE /api/customers/{id}`
  - [x] Leads API: `GET/POST /api/leads`
  - [x] Opportunities API: `GET/POST /api/opportunities`
  - [x] Follow-Ups & Pipeline APIs: `GET/POST /api/followups`, `GET /api/reports/pipeline`
  - [x] Enforce DTOs (no raw EF entities/secrets), payload validation, role/scope authorization, proper HTTP status codes (`200`, `201`, `400`, `401`, `403`, `404`, `409`), clean error responses, and API docs (Swagger)

- [x] **Step 14 — Dashboard Analytics (KPIs + Chart.js) & Reports**
  - [x] Dashboard: 8 KPI cards + Date filters (`Today`, `This Week`, `This Month`, `Custom Range`) using server-authorized data
  - [x] Dashboard Chart.js charts: Lead Status, Opportunity Pipeline, Monthly Sales
  - [x] Build 8 Reports (Customer, Lead, Follow-Up, Opportunity, Pipeline, Sales/Conversion, User Activity, Audit) with role-based scope, filtering, sorting, pagination, and export

---

## Phase 5: Verification & Production Readiness

- [x] **Step 15 — Testing, Final Acceptance Verification & Deployment Prep**
  - [x] Verify all 11 Testing Checklist items (Sec 13)
  - [x] Verify all 12 Security Checklist items (Sec 14)
  - [x] Verify all 14 Final Acceptance Scenarios (Sec 17.19), including bypassed client-side request checks
  - [x] Configure production security settings (HTTPS, secure cookies, error handling, non-hardcoded secrets)

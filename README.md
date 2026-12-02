# BeautyBook

> An ASP.NET Core MVC web application for booking and managing appointments in a beauty salon.

![.NET](https://img.shields.io/badge/.NET-8.0-512BD4)
![ASP.NET Core](https://img.shields.io/badge/ASP.NET_Core_MVC-8.0-blue)
![EF Core](https://img.shields.io/badge/EF_Core-8.0-green)
![Tests](https://img.shields.io/badge/tests-109_passing-brightgreen)
![Service coverage](https://img.shields.io/badge/services_coverage-99.4%25-brightgreen)
![License](https://img.shields.io/badge/license-MIT-lightgrey)

BeautyBook was created as the final project for the **ASP.NET Advanced** course at SoftUni. It continues the project built during the Fundamentals course and extends it with roles, an administration area, employees, search, pagination, custom error pages and a unit-tested service layer. The user interface is in Bulgarian.

---

## Table of Contents

- [Project Concept](#project-concept)
- [Features](#features)
- [Technologies](#technologies)
- [Architecture](#architecture)
- [Domain Model](#domain-model)
- [Business Rules](#business-rules)
- [Pages and Controllers](#pages-and-controllers)
- [Validation and Security](#validation-and-security)
- [Seeding](#seeding)
- [Error Handling](#error-handling)
- [Testing](#testing)
- [Getting Started](#getting-started)
- [Project Structure](#project-structure)
- [Author](#author)
- [License](#license)

---

## Project Concept

A beauty salon offers services in several categories (hairdressing, manicure and make-up). Each category has its own team of specialists. A client browses the services and the team, then books a time with a chosen specialist. The salon administrator confirms or cancels the bookings and manages the catalogue: services, categories and employees.

Two kinds of users work with the application:

| Role | What they can do |
|------|------------------|
| **Guest** | Browse the home page, services, categories and the team. Register or log in. |
| **User** (client) | Everything a guest can, plus book, view, edit and cancel **their own** appointments. |
| **Admin** | Manage all appointments (confirm, cancel, delete) and the catalogue of services, categories and employees from the administration area. |

---

## Features

**Public part**

- Home page with the salon's services, prices, working hours and address.
- Services list with **search** (by name or description), **filter by category** and **pagination**.
- Service details, categories with their services, and a team page grouped by category.

**Client part (role `User`)**

- Registration and login with ASP.NET Core Identity.
- Booking form with dependent drop-downs: choosing a service loads the specialists of its category, and choosing a specialist and a date loads only the free time slots (loaded asynchronously with AJAX).
- "My appointments" list with details, edit and delete. Editing a confirmed appointment sets it back to *Pending*.

**Administration area (role `Admin`)**

- Dashboard with links to all management pages.
- **Appointments:** list with status filter and pagination, confirm, cancel and delete.
- **Services, categories and employees:** full create, read, update and delete with validation, shared form partial views and safe deletion (see [Business Rules](#business-rules)).

---

## Technologies

| Technology | Version | Purpose |
|------------|---------|---------|
| ASP.NET Core MVC | 8.0 | Web framework, Razor views, areas |
| Entity Framework Core | 8.0 | ORM, code-first migrations |
| Microsoft SQL Server | - | Database |
| ASP.NET Core Identity | 8.0 | Users, roles, authentication |
| Bootstrap | 5.3 | Responsive UI |
| jQuery + jQuery Validation | - | Client-side validation |
| NUnit + Moq | - | Unit tests |

---

## Architecture

The solution is split into four layers. Dependencies point in one direction only: from the web project down to the data layer.

```
┌──────────────────────────────────────────────────────┐
│  BeautyBook.Web  (project folder: BeautyBook2)         │
│  Controllers, Areas (Admin, Identity), Views,          │
│  ViewModels, Program.cs                                │
└──────────────────────────┬───────────────────────────┘
                           │ uses interfaces
┌──────────────────────────▼───────────────────────────┐
│  BeautyBook.Services.Core                              │
│  Business logic: services, PagedResult                 │
└──────────────────────────┬───────────────────────────┘
                           │ uses interfaces
┌──────────────────────────▼───────────────────────────┐
│  BeautyBook.Data                                       │
│  DbContext, repositories, EF configurations, migrations│
└──────────────────────────┬───────────────────────────┘
                           │
┌──────────────────────────▼───────────────────────────┐
│  BeautyBook.Data.Models                                │
│  Entities, RoleNames                                   │
└──────────────────────────────────────────────────────┘
```

**Design decisions**

- **Repository and service layers.** Controllers never touch the `DbContext`. They call services (`IAppointmentService`, `ISalonServiceService`, `ICategoryService`, `IEmployeeService`), and the services call repositories. Everything is wired through the built-in dependency injection container.
- **Business logic in services only.** Booking rules, validation of related data and delete protection live in the service layer, so they are unit-tested in isolation with mocked repositories.
- **Services do not depend on the web project.** Their methods take plain values, not view models. The web project maps view models to those values.
- **Tracked and read-only repository methods.** Read operations use `AsNoTracking`; only edit and delete operations load tracked entities.
- **View models and `PagedResult<T>`.** Views get purpose-built view models. Paging is a reusable `PagedResult<T>` plus a shared `_Pagination` partial view.
- **Areas.** The administration part is a separate MVC area (`Areas/Admin`), protected by `[Authorize(Roles = "Admin")]`.
- **Delete behavior.** Relationships use `DeleteBehavior.Restrict` for employees, and the services refuse to delete entities that other data depends on, so appointments are never lost silently.

---

## Domain Model

```
Category 1 ───< Service 1 ───< Appointment >─── 1 ApplicationUser
    │                               │
    1                               │
    │                               │
    └───< Employee 1 ───────────────┘
```

| Entity | Key fields |
|--------|-----------|
| `ApplicationUser` | Identity user + `FirstName`, `LastName` |
| `Category` | `Name` (unique) |
| `Service` | `Name`, `Description`, `Price`, `DurationMinutes`, `CategoryId` |
| `Employee` | `FirstName`, `LastName`, `Position`, `Bio`, `CategoryId` |
| `Appointment` | `StartTime`, `EndTime`, `Notes`, `Status`, `UserId`, `ServiceId`, `EmployeeId` |

An appointment status is one of `Pending`, `Confirmed` or `Cancelled`.

---

## Business Rules

**Booking**

- The salon works **Monday to Saturday, 09:00-18:00**, and is closed on Sundays.
- Appointments start on a **15-minute grid** and must end by 18:00.
- Appointments cannot be booked in the past.
- The chosen employee must **work in the category of the chosen service**.
- An employee cannot have two **overlapping** appointments. Two different employees can work at the same time, and back-to-back appointments are allowed.
- A new appointment starts as `Pending`. Editing an appointment resets it to `Pending`, so the administrator confirms the new time again.

**Ownership**

- A user can see, edit and delete only **their own** appointments. Queries are filtered by the user's id.

**Safe deletion**

| Entity | Deleting is blocked when |
|--------|--------------------------|
| Category | it has services or employees |
| Service | it has appointments |
| Employee | has appointments (and the category of such an employee cannot be changed) |

Category names must be unique.

---

## Pages and Controllers

**Public area (5 controllers)**

| Controller | Pages |
|------------|-------|
| `HomeController` | Home, privacy, error pages (404, 403, 500) |
| `ServicesController` | Services list (search, filter, pagination), service details |
| `CategoriesController` | Categories list, category details |
| `EmployeesController` | Team page |
| `AppointmentsController` | My appointments, book, details, edit, delete, AJAX endpoints `AvailableSlots` and `EmployeesByService` |

**Administration area (5 controllers)**

| Controller | Pages |
|------------|-------|
| `Admin/HomeController` | Dashboard |
| `Admin/AppointmentsController` | All appointments (status filter, pagination), confirm, cancel, delete |
| `Admin/ServicesController` | List, create, edit, delete |
| `Admin/CategoriesController` | List, create, edit, delete |
| `Admin/EmployeesController` | List, create, edit, delete |

**Identity area:** custom Login and Register pages.

The application has more than 30 Razor views and partial views, including the shared `_Layout`, `_LoginPartial`, `_Pagination`, `_ServiceForm` and `_EmployeeForm`. Pages that need scripts use the `Scripts` section.

---

## Validation and Security

**Validation (three levels)**

- **Client side:** data annotations on view models, enforced with jQuery Validation.
- **Server side:** `ModelState.IsValid` in every POST action, plus checks in the services (for example, that a category exists, that an employee works in the service's category, that a time is valid and free).
- **Database level:** required fields, maximum lengths and relationships configured through attributes and `IEntityTypeConfiguration` classes; the `Price` column uses an explicit precision.

**Security**

- **Authentication and authorization:** ASP.NET Core Identity with two roles. The whole `Admin` area requires the `Admin` role; the appointment pages require a logged-in user.
- **CSRF:** every state-changing action is a POST protected by `[ValidateAntiForgeryToken]`. Forms generated with tag helpers include the token.
- **SQL injection:** all data access goes through Entity Framework Core with parameterized queries, including search.
- **XSS:** Razor HTML-encodes all output. The JavaScript builds options with `textContent`, not `innerHTML`.
- **Parameter tampering:** ids from forms are never trusted. Services re-check that related entities exist and match, and appointments are always loaded together with the current user's id.
- **Safe error pages:** users see custom error pages and never a stack trace.

---

## Seeding

Seeding is automatic:

- **Categories, services and employees** are seeded with EF Core `HasData` in the entity configurations and applied by migrations: 3 categories (hairdressing, manicure, make-up), 8 services and 6 employees (two per category).
- **Roles and the administrator account** are created on startup by `RoleSeeder` (`Admin` and `User` roles).

Default administrator (configurable in `appsettings.json`, section `AdminUser`):

| Email | Password |
|-------|----------|
| `admin@beautybook.com` | `Admin123!` |

> These credentials are for local development only. Change them before any real deployment.

Every newly registered user receives the `User` role.

---

## Error Handling

- Custom pages for **404 Not Found**, **403 Access Denied** and **500 Server Error**, served through `UseStatusCodePagesWithReExecute` and the exception handler.
- Unknown ids lead to a 404 page instead of an exception.
- Operations that cannot be completed (for example deleting a service that has appointments) show a clear message instead of failing.

---

## Testing

Unit tests are in the `BeautyBook.Tests` project and use **NUnit** and **Moq**. The repositories are mocked, so the tests verify the business logic of the service layer.

- **109 tests, all passing.**
- Services under test: `AppointmentService`, `SalonServiceService`, `CategoryService`, `EmployeeService`, and the `PagedResult<T>` helper.
- Covered scenarios include booking rules, overlapping appointments, ownership checks, safe deletion, search and pagination, and status changes.

**Code coverage of the business logic (`BeautyBook.Services.Core`): 99.4 %**

| Class | Line coverage |
|-------|---------------|
| `AppointmentService` | 98.7 % |
| `CategoryService` | 100 % |
| `EmployeeService` | 100 % |
| `SalonServiceService` | 100 % |
| `PagedResult<T>` | 100 % |

> The overall line coverage of the whole solution is lower, because generated EF Core migrations, entity configurations and the web layer are not unit tested. The tests target the service layer.

**Run the tests**

```bash
dotnet test
```

**Generate a coverage report**

```bash
dotnet test --collect:"XPlat Code Coverage"
dotnet tool install -g dotnet-reportgenerator-globaltool
reportgenerator -reports:"BeautyBook.Tests/TestResults/*/coverage.cobertura.xml" -targetdir:"coveragereport" -reporttypes:"Html;TextSummary"
```

Open `coveragereport/index.html` in a browser.

---

## Getting Started

### Prerequisites

- [.NET SDK 8.0](https://dotnet.microsoft.com/download)
- Microsoft SQL Server (or SQL Server Express / LocalDB)
- Visual Studio 2022 or JetBrains Rider
- [Git](https://git-scm.com/)

### 1. Clone the repository

```bash
git clone https://github.com/AysunIbryam/BeautyBook2.git
cd BeautyBook2
```

### 2. Configure the database

Open `BeautyBook2/appsettings.json` and adjust the connection string to your SQL Server:

```json
"ConnectionStrings": {
  "DefaultConnection": "Server=.;Database=beautyBook;Trusted_Connection=True;TrustServerCertificate=True;"
}
```

### 3. Create the database

Install the EF Core tools once, if you do not have them (`dotnet tool install --global dotnet-ef`), then run from the solution folder:

```bash
dotnet ef database update --project BeautyBook.Data --startup-project BeautyBook2
```

This applies all migrations and seeds categories, services and employees.

In Visual Studio you can use the Package Manager Console instead. Set `BeautyBook.Data` as the default project and `BeautyBook2` as the startup project, then run `Update-Database`.

### 4. Run the application

```bash
dotnet run --project BeautyBook2
```

Open `https://localhost:7174` (or `http://localhost:5004`). On the first start the application creates the roles and the administrator account.

### 5. Try it

1. Log in as `admin@beautybook.com` / `Admin123!` to use the **Admin panel**.
2. Register a new account to use the application as a client and book an appointment.

---

## Project Structure

```
BeautyBook2.sln
│
├── BeautyBook.Data.Models/
│   └── Models/                  Entities (ApplicationUser, Appointment, Category,
│                                Employee, Service) and RoleNames
│
├── BeautyBook.Data/
│   ├── ApplicationDbContext.cs
│   ├── Configurations/          Entity configurations and seed data
│   ├── Repositories/
│   │   ├── Contracts/           Repository interfaces
│   │   └── Implementations/     Repository implementations
│   └── Migrations/
│
├── BeautyBook.Services.Core/
│   ├── Contracts/               Service interfaces
│   ├── Models/                  PagedResult<T>
│   └── Services/                Business logic
│
├── BeautyBook2/                 ASP.NET Core MVC web project (BeautyBook.Web)
│   ├── Areas/
│   │   ├── Admin/               Controllers and views of the administration area
│   │   └── Identity/            Login and Register pages
│   ├── Controllers/
│   ├── Infrastructure/          RoleSeeder
│   ├── ViewModels/              View models (and ViewModels/Admin)
│   ├── Views/                   Razor views and shared partial views
│   ├── wwwroot/                 CSS, JavaScript, libraries
│   ├── appsettings.json
│   └── Program.cs
│
└── BeautyBook.Tests/            NUnit + Moq unit tests
```




## Author

**Aysun Ibryam** - [github.com/AysunIbryam](https://github.com/AysunIbryam)

## License

This project is licensed under the MIT License.
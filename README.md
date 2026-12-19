# Content Planner

**Plan, approve and track social media posts for multiple clients.** An ASP.NET Core MVC app built for small digital marketing agencies: a monthly content calendar, a Draft → Review → Approved → Published workflow, and a private link where each client approves posts or asks for changes from their phone, with no login.

![Dashboard showing posts by status, posts waiting on clients and the week ahead](docs/dashboard.png)

## Why I built it

I run social media for business clients through my agency, Husology. The real bottleneck is rarely writing the posts. It's getting a busy manager to sign them off, and keeping track of what has been approved across several clients. This app turns that loop into a workflow: every post has a status, every client has their own review link, and the dashboard shows what's stuck.

## Features

- **Monthly calendar** (Monday-first), colour-coded by client, with each post's time, platform and status. Click any day to plan a post on it.
- **Approval workflow** enforced by a small state machine, so a post can't be published before it's approved, and editing an approved post sends it back for re-approval.
- **Client review page** at `/review/{token}`: the client sees only their own posts awaiting review and can approve them or request changes with a comment. Mobile-first, `noindex`, and the link can be revoked and reissued at any time.
- **Platform-aware captions:** live character counter with each platform's limit (X 280, Instagram 2,200, LinkedIn 3,000 and so on), validated on the server too, hashtags included.
- **Dashboard:** counts by status for the month, posts waiting on clients, changes requested and the next seven days.
- **Reuse:** duplicate a post to another platform as a new draft.
- **CSV export** of a client's month, ready for Excel (UTF-8 BOM, formula-injection safe).

| Calendar | Client review (phone) |
| --- | --- |
| ![Month calendar with colour-coded posts](docs/calendar.png) | ![Client review page on a phone](docs/review.png) |

## The workflow

```mermaid
stateDiagram-v2
    [*] --> Draft
    Draft --> InReview: Send for review
    InReview --> Approved: Client approves
    InReview --> ChangesRequested: Client requests changes
    ChangesRequested --> InReview: Resubmit
    InReview --> Draft: Pull back
    Approved --> Published: Mark published
    Approved --> Draft: Reopen / content edited
    Published --> [*]
```

Every status change goes through `PostWorkflow.Apply`, which throws on an invalid move. The UI only shows valid buttons, and the server refuses anything else even if a request is crafted by hand.

## Tech

| Layer | Choice |
| --- | --- |
| Framework | **ASP.NET Core 10 MVC** (C#, Razor views, .NET 10 LTS) |
| Data | **Entity Framework Core 10** with **SQL Server** (LocalDB by default) or SQLite |
| Front end | Hand-written CSS and a little vanilla JavaScript: no framework, works without JS |
| Tests | **xUnit**: unit tests plus integration tests through `WebApplicationFactory` |
| CI | GitHub Actions builds and runs all tests on every push |

### Design decisions

- **Input models, not entities, are bound from forms** (`PostInput`), so a crafted form can't set `Status` or touch another client's data (over-posting).
- **CSRF protection on every POST** via a global `AutoValidateAntiforgeryTokenAttribute`.
- **Review links use 128-bit random tokens** with a unique index. The review controller only acts on posts that belong to the token's client *and* are still in review, so one client's link can never touch another client's posts (there's a test for this).
- **Enums are stored as text** (`'InReview'`, not `2`), so the database reads sensibly on its own.
- **Indexes match the queries**: `(ClientId, ScheduledFor)` for the calendar and `Status` for the dashboard.
- **`TimeProvider` is injected** rather than using `DateTime.Now` directly, so time-dependent code is testable.
- **[`database/schema.sql`](database/schema.sql)** is the T-SQL that EF Core generates for SQL Server. A test regenerates it and fails if the committed file drifts from the model.

## Run it locally

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). Visual Studio 2026 or VS Code with C# Dev Kit both work.

```bash
git clone https://github.com/Nyxx-cyber/social-content-planner.git
cd social-content-planner

# Option 1: SQL Server LocalDB (installed with Visual Studio's ASP.NET workload)
dotnet run --project src/ContentPlanner.Web

# Option 2: SQLite, nothing else to install
dotnet run --project src/ContentPlanner.Web --launch-profile sqlite
```

The database is created on first run and filled with three fictional clients and a month of example posts. In Visual Studio, open `ContentPlanner.slnx` and pick the **https (SQL Server LocalDB)** or **sqlite** profile next to the Run button.

To use a full SQL Server instance, change `ConnectionStrings:SqlServer` in `appsettings.json` (or set it as an environment variable), or run `database/schema.sql` yourself.

**Docker:** `docker build -t content-planner .` then `docker run -p 8080:8080 content-planner`, and open http://localhost:8080. The container uses SQLite, so it needs no database server.

**Deploy:** `render.yaml` is a [Render](https://render.com) Blueprint that builds the Dockerfile. On Render choose *New > Blueprint*, pick this repository and apply it. The free plan sleeps after 15 minutes without visitors and resets the demo data when it wakes.

## Tests

```bash
dotnet test
```

56 tests:

- **Workflow:** every allowed and forbidden status move, and the re-approval rule.
- **Calendar:** Monday-first grids, month boundaries, short months, posts sorted onto the right day.
- **Validation and CSV:** per-platform caption limits (hashtags included), CSV quoting and formula-injection guards.
- **Integration:** real HTTP requests against the app and an in-memory SQLite database. Client approval, cross-client protection, anti-forgery rejection, validation errors, re-approval after edits, CSV download.
- **Schema:** the committed SQL Server script matches the model.

## Project structure

```
├── src/ContentPlanner.Web
│   ├── Controllers/     Home (dashboard), Calendar, Posts, Clients, Review (client-facing)
│   ├── Data/            AppDbContext and demo seed data
│   ├── Models/          Client, Post, PostComment, enums and platform rules
│   ├── Services/        PostWorkflow (state machine), CalendarBuilder, CsvExporter
│   ├── ViewModels/      View models and the PostInput form model
│   ├── Views/           Razor views
│   └── wwwroot/         site.css, site.js
├── tests/ContentPlanner.Tests
├── database/schema.sql  Generated SQL Server schema
└── .github/workflows/   CI
```

## What I'd add next

- Staff accounts with ASP.NET Core Identity (right now it's a single-user tool; client links are the only sharing).
- Email notifications when a client approves or requests changes.
- Image and video uploads attached to posts.
- Publishing straight to Meta and LinkedIn through their APIs.

## Licence

[MIT](LICENSE) © 2026 Roux Duvenhage

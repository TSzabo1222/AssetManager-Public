# Asset Manager

[![CI](https://github.com/TSzabo1222/AssetManager-Public/actions/workflows/ci.yml/badge.svg)](https://github.com/TSzabo1222/AssetManager-Public/actions/workflows/ci.yml)

Full-stack IT asset management app: track company equipment, assign it to employees, keep a full assignment history and manage consumable inventory.

## 🚀 Live demo

**The complete, running project can be viewed here: [Asset Manager – Live Demo](https://assetmanager-render-1.onrender.com/login)**

| | |
|---|---|
| Email | `admin@assetmanager.local` |
| Password | `Admin123!` |

> Hosted on a free Render instance: the first request after a period of inactivity can take 30–60 seconds while it wakes up. Demo data is re-created on every restart.

## What to look at in the code

| Topic | Where |
|---|---|
| Business rules (assign / return / delete guards) | `AssetManager.Api/Controllers/AssetsController.cs` |
| JWT auth, BCrypt password hashing, role-based authorization | `Controllers/AuthController.cs`, `Program.cs` |
| AI search: builds a size-capped data snapshot and calls an external LLM API | `Services/AiAssistantService.cs` |
| EF Core model, unique indexes, migrations, idempotent demo seeding | `Data/`, `Migrations/` |
| Tests for the rules above | `AssetManager.Api.Tests/` |
| Angular standalone components, signals, auth guard and HTTP interceptor | `asset-manager-ui/src/app/` |
| Accent-insensitive global search with highlighting and keyboard navigation | `components/global-search/`, `services/search.util.ts` |
| CI pipeline (build + tests for both parts) | `.github/workflows/ci.yml` |

## Features

- Assets with serial numbers and statuses (in stock, assigned, repair, retired)
- Assign / return workflow with a full assignment history per asset
- Employees and consumable inventory (stock can never go below zero)
- Activity log of who changed what
- JWT authentication with roles (`Admin`, `Manager`, `Employee`); only `Admin` and `Manager` can delete
- Global search in the header (`/` or `Ctrl+K`): assets, employees and inventory as you type
- AI search: a chat panel for plain-language questions about your data
- Light / dark theme

## Tech stack

| Part | Technology |
|---|---|
| Backend | ASP.NET Core 8 Web API, Entity Framework Core 8, SQLite (dev) / SQL Server (prod), JWT, BCrypt, Swagger |
| Frontend | Angular 18 (standalone components), Angular Material |
| Tests | xUnit + EF Core InMemory, Jasmine / Karma |
| CI/CD | GitHub Actions, Docker, Render |

## Project structure

```
AssetManager.Api/        Web API (controllers, DTOs, models, services, EF Core migrations)
AssetManager.Api.Tests/  xUnit tests for the business logic
asset-manager-ui/        Angular frontend
render.yaml              Render deployment blueprint
```

## Run locally

Requirements: [.NET 8 SDK](https://dotnet.microsoft.com/download) and [Node.js 20+](https://nodejs.org/). No database setup is needed in development: it uses a local SQLite file.

```bash
# Backend  (http://localhost:65504, Swagger at /swagger)
cd AssetManager.Api
dotnet run

# Frontend (http://localhost:4200)
cd asset-manager-ui
npm install
npm start
```

In `Development` the API creates the database, the demo admin account above and demo data (employees, assets with history, inventory, activity log).

## Configuration

| Setting | Purpose |
|---|---|
| `Jwt:Key` | Signing key, at least 32 characters. Set it with `dotnet user-secrets set "Jwt:Key" "<value>"` or the `Jwt__Key` environment variable. |
| `Database:Provider` | `Sqlite` in development; leave unset for SQL Server. |
| `ConnectionStrings:DefaultConnection` | Database connection string. |
| `Cors:AllowedOrigins` | Origins allowed to call the API. |
| `Seed:AdminEmail`, `Seed:AdminPassword`, `Seed:DemoData` | Initial admin user and optional demo data. |
| `Ai:ApiKey` | API key for AI search. Empty by default (the panel then says it isn't configured). Never commit it. |
| `Ai:Model`, `Ai:BaseUrl`, `Ai:ApiVersion`, `Ai:MaxTokens` | Point AI search at a different model or compatible endpoint. Defaults use the Anthropic Messages API. |

The frontend API address is set in `asset-manager-ui/src/environments/`.

## Tests

```bash
dotnet test
cd asset-manager-ui && npm run test:ci
```

The backend tests cover the assign / return rules, duplicate serial numbers, deletion guards, inventory adjustments and demo-data seeding.

## License

Source is publicly viewable for portfolio and evaluation purposes; see [LICENSE](LICENSE).

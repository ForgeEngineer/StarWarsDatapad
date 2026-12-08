# StarWarsDatapad — project conventions

Star Wars character explorer built as a technical exercise. Backend is an ASP.NET Core Web API (.NET 10, controllers, Clean Architecture); frontend is Angular 21 (standalone components, signals, hand-rolled SCSS). Data comes from https://swapi.info/api/, which has **no search and no pagination**: the backend caches SWAPI data and does its own filtering.

## Hard rules

- **Never run `git commit` or `git push`.** The maintainer handles all commits. Suggest a commit message instead.
- **TDD is mandatory.** For every behavior:
  1. Write the failing test first.
  2. Run it and confirm it fails *for the right reason* (an assertion failure or missing member, not a typo or a broken fixture).
  3. Write the minimal code to make it pass.
  4. Refactor with the tests green.
  5. In your summary, report the red run and the green run (test name and pass/fail output).
- No CQRS, no MediatR. Plain services.
- No repository pattern over SWAPI beyond `ISwapiClient`.

## Backend layout (`backend/`)

| Project | Role | May reference |
|---|---|---|
| `src/StarWarsDatapad.Domain` | Models only. | nothing |
| `src/StarWarsDatapad.Application` | Interfaces (`ISwapiClient`, `ICharacterService`), service implementations, DTOs, business logic. | Domain |
| `src/StarWarsDatapad.Infrastructure` | External I/O: the typed SWAPI `HttpClient` implementing `ISwapiClient`, caching. | Application |
| `src/StarWarsDatapad.Api` | Thin controllers: call a service, map the result to an HTTP result. No logic. | Application, Infrastructure |
| `tests/StarWarsDatapad.UnitTests` | xUnit + NSubstitute, for Application and Infrastructure. | Application, Infrastructure |
| `tests/StarWarsDatapad.IntegrationTests` | xUnit + `WebApplicationFactory<Program>`, with a fake `ISwapiClient` (never hit the real SWAPI in tests). | Api |

- Each layer exposes one `IServiceCollection` extension (`AddApplication()`, `AddInfrastructure(IConfiguration)`) called from `Program.cs`. Register new services there.
- Configuration: `Swapi:BaseUrl`, `Swapi:TimeoutSeconds` and `Swapi:CacheDurationMinutes` in `appsettings.json` (validated at startup).
- Tests use plain xUnit `Assert` — **no FluentAssertions**.

### Data handling

- Missing data from SWAPI must be handled explicitly **and tested**: `"unknown"`, `"n/a"`, empty arrays (e.g. no species), null/missing homeworld, a related resource that fails to load.
- SWAPI resources reference each other by URL; derive IDs from URLs in one place.

### Errors

- Errors surface as RFC 7807 `ProblemDetails`:
  - **502 Bad Gateway** when SWAPI fails (non-success status, timeout, network error).
  - **404 Not Found** for an unknown character.
- Infrastructure maps HTTP failures to a domain/application exception; the API maps that exception to ProblemDetails. Controllers don't catch-and-format by hand.

## Frontend layout (`frontend/`)

- Standalone components only; state in **signals** (`signal`, `computed`, `input`, `output`).
- A single `CharacterApiService` does all HTTP. Base path comes from the `API_BASE_PATH` token (`src/app/core/api.config.ts`, value `/api`); `ng serve` proxies `/api` to the backend via `proxy.conf.json`.
- UI state (query, list, selection, details) lives in `DatapadStore` (`src/app/core/datapad.store.ts`); components read its signals or take `input()`s.
- Every view handles **loading**, **empty** and **error** states, and each state has a test.
- Hand-rolled SCSS, no UI library. Theme variables live in `src/styles.scss`.
- Tests run on Vitest (Angular's default runner). Mock HTTP with `provideHttpClientTesting()`.
- Format with the project's Prettier config.

## How to run

```bash
# Backend (http://localhost:5135, OpenAPI at /openapi/v1.json in Development)
dotnet run --project backend/src/StarWarsDatapad.Api

# Frontend (http://localhost:4200, proxies /api to the backend)
cd frontend && npm start

# Tests
dotnet test backend
cd frontend && npx ng test --watch=false
```

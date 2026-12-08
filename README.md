# Star Wars Character Datapad

![Luke Skywalker selected in the datapad: attributes, species, homeworld, films, starships and vehicles](docs/screenshot.png)

## Overview

A Star Wars character explorer. An ASP.NET Core Web API (.NET 10) aggregates and caches data from [swapi.info](https://swapi.info/api/), and an Angular 21 UI displays it.

- **List** every character, sorted by name.
- **Search** by name. Search is debounced, case- and accent-insensitive (`padme` finds `Padmé Amidala`).
- **Character details:** attributes, species (Human is assumed and labeled when SWAPI leaves species empty) and homeworld.
- **Films, starships and vehicles.** All six films are shown, and the ones the character doesn't appear in are dimmed.
- **Loading, empty and error states** in every view, with Retry. If one section fails to load (for example, starships), only that section says "Couldn't load", and the rest of the page still renders.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download). `backend/global.json` pins SDK 10.0.100 with `rollForward: latestFeature`, so any 10.0.x feature band works.
- [Node.js](https://nodejs.org/) 20 or later, with npm.
- Angular CLI: optional. The npm scripts and `npx ng ...` use the project-local CLI.

## Running the application

1. Start the API (from the repo root):

   ```bash
   dotnet run --project backend/src/StarWarsDatapad.Api
   ```

   It listens on http://localhost:5135. In Development, the OpenAPI document is at http://localhost:5135/openapi/v1.json.

2. In a second terminal, start the frontend:

   ```bash
   cd frontend
   npm install
   npm start
   ```

   Open http://localhost:4200.

The Angular dev server proxies `/api` to the API (`frontend/proxy.conf.json`), so the browser only talks to its own origin and **no CORS policy is needed**. Start the API first.

Configuration lives in `backend/src/StarWarsDatapad.Api/appsettings.json` under `Swapi`: `BaseUrl`, `TimeoutSeconds` (default 10) and `CacheDurationMinutes` (default 360). Invalid values fail at startup.

## Running the tests

```bash
dotnet test backend                # from the repo root
cd frontend && npx ng test --watch=false
```

| Suite | Project | Tests |
|---|---|---|
| Backend unit (xUnit + NSubstitute) | `StarWarsDatapad.UnitTests` | 85 |
| Backend integration (xUnit + `WebApplicationFactory`) | `StarWarsDatapad.IntegrationTests` | 19 |
| Frontend (Vitest via the Angular CLI) | `frontend` (10 spec files) | 118 |

**No test calls the real SWAPI.** Unit tests stub `HttpMessageHandler` or substitute `ISwapiClient`. Integration tests replace `ISwapiClient` with an in-memory fake. Frontend tests mock HTTP with `provideHttpClientTesting()`.

## Architecture

```mermaid
flowchart LR
    UI["Angular UI<br/>(localhost:4200)"] -- "/api (dev proxy)" --> API["ASP.NET Core API<br/>(localhost:5135)"]
    API -- "6 whole collections,<br/>cached in memory" --> SWAPI["swapi.info"]
```

### Backend layers

Dependencies point inward: `Api → Infrastructure → Application → Domain`. `Api` also references `Application`.

| Project | Responsibility |
|---|---|
| `StarWarsDatapad.Domain` | The models the API returns (`CharacterSummary`, `CharacterDetails`, …). No dependencies. |
| `StarWarsDatapad.Application` | `ICharacterService` / `CharacterService` (search, details composition, normalization), `ISwapiClient`, the `Swapi*` records that mirror SWAPI's JSON, and `SwapiUnavailableException`. |
| `StarWarsDatapad.Infrastructure` | `SwapiClient` (typed `HttpClient`) and `CachedSwapiClient` (`IMemoryCache` decorator), both implementing `ISwapiClient`. |
| `StarWarsDatapad.Api` | Thin `CharactersController`, plus `SwapiUnavailableExceptionHandler` (maps that exception to 502). |

Each layer registers itself with one extension method (`AddApplication()`, `AddInfrastructure(IConfiguration)`) called from `Program.cs`.

### Frontend

```
CharacterApiService (all HTTP)  →  DatapadStore (signals)  →  components
```

- **`CharacterApiService`** makes every HTTP call. Its base path comes from the `API_BASE_PATH` token (`/api`).
- **`DatapadStore`** holds all UI state (query, list, selection and details) as signals. It debounces search (300 ms), and `switchMap` makes sure the latest request wins.
- **Components** (`search-box`, `character-list`, `character-details`, `films`, `craft-list`) are standalone. They read the store's signals or take `input()`s, and they render the loading, empty and error states.

### API

Two read-only endpoints, served by `CharactersController`. JSON is camelCase. Every error is an RFC 7807 `application/problem+json` body. In Development the OpenAPI document (`/openapi/v1.json`) lists every response below.

| Endpoint | Responses |
|---|---|
| `GET /api/characters?search={q}` | **200**: array of `{ id, name }` sorted by name. `search` is optional (omitted or blank returns everyone) and matches names case- and accent-insensitively. No match is **200** with `[]`, not 404. **400**: `search` longer than 100 characters (validation problem with `errors.search`). **502**: SWAPI unavailable. |
| `GET /api/characters/{id}` | **200**: `id`, `name`, `attributes`, `species`, `homeworld`, `films` (all films by episode, each with `appearsIn`), `starships`, `vehicles`, `unavailableSections`. **404**: no character with that id (or a non-integer id). **502**: SWAPI unavailable. |

Examples:

```http
GET /api/characters?search=luke

200 OK
Content-Type: application/json; charset=utf-8

[{"id":1,"name":"Luke Skywalker"}]
```

```http
GET /api/characters/999

404 Not Found
Content-Type: application/problem+json; charset=utf-8

{"type":"https://tools.ietf.org/html/rfc9110#section-15.5.5","title":"Character not found","status":404,"detail":"No character with id 999 exists.","traceId":"00-..."}
```

A `502` body is always generic (`"title": "Star Wars API is unavailable"`). The upstream error is logged, never returned.

## Testing strategy

### TDD workflow

Every behavior was built red → green → refactor:

1. Write the failing test.
2. Run it and confirm it fails **for the right reason**: an assertion failure or a missing member, not a typo, a broken fixture or a compile error elsewhere.
3. Write the minimal code to pass, then refactor while the tests stay green.

**Guard tests** cover behavior that already held when the test was written, such as an edge case the existing code handled. They pass on their first run. The TDD log labels them as guards instead of presenting them as red → green. They are kept because they pin that behavior against regressions.

### Test pyramid

- **Backend unit tests (85).** Cover the SWAPI client (status codes, timeouts, malformed JSON, caller cancellation), the cache decorator (hits, expiry, failures not cached), `CharacterService` (search, details composition, Human assumption, partial failure, `unknown`/`n/a` normalization, unresolvable references), `SwapiUrl` and `SwapiValue`.
- **Backend integration tests (19).** Use `WebApplicationFactory<Program>` with a fake `ISwapiClient` to check the HTTP contract: routing, validation (400), 404, 502, `problem+json` content types, camelCase, no upstream detail leaked, DI registration and the OpenAPI document.
- **Frontend tests (118, Vitest).** Cover `CharacterApiService` with `provideHttpClientTesting()`, `DatapadStore` (debounce, latest-wins, retry, error mapping), every component's loading, empty and error states, and the shared formatters.

### Intentionally not tested

- **No end-to-end browser tests.** The two halves meet at one small JSON contract, which integration tests pin on the backend side and HTTP-mocked tests pin on the frontend side. Playwright e2e tests are the first item under [What I'd do with more time](#what-id-do-with-more-time).
- **No tests against the live swapi.info.** They would be slow and flaky, and their result would depend on a third party. Tests use fakes that can also simulate failures, which the live API can't.
- **No controller unit tests.** The controllers hold no logic, and the integration tests already exercise them through the real pipeline.

## Key decisions & tradeoffs

- **Backend as proxy/aggregator.** The UI never calls swapi.info. The backend owns caching, search, joins, normalization and error mapping, and the UI gets one response per view.
- **Whole-collection fetch + in-memory cache.** swapi.info returns each collection as one full JSON array (no pagination, no search). The backend fetches six collections (`people`, `films`, `species`, `planets`, `starships`, `vehicles`) and caches each one in `IMemoryCache` for `Swapi:CacheDurationMinutes` (default 6 hours). That is about 6 upstream calls in total, against 10–15 per character if each related resource were fetched by URL. Tradeoffs: the first request is slower, and data can be stale for up to the cache duration. Both are acceptable for data that effectively never changes.
- **Caching as a decorator.** `CachedSwapiClient` wraps the typed `SwapiClient` behind the same `ISwapiClient` interface. `SwapiClient` stays focused on HTTP and JSON, and each class is unit tested on its own. Failures are never cached.
- **One `SwapiUnavailableException` → 502.** `SwapiClient` turns every upstream failure (non-success status, network error, timeout, malformed or null body) into this one Application-layer exception. A single `IExceptionHandler` maps it to a 502 ProblemDetails with a fixed title and detail. The exception's details go to the log (at Warning) and never to the response. Caller cancellation is deliberately not wrapped, and any other exception stays the default 500.
- **Partial failure via `unavailableSections`.** Each related collection is loaded in its own `try`/`catch`. If one fails, only that section is left empty (or `null`) and its name is added to `unavailableSections`, so the UI can say "couldn't load" instead of "none". Only the `people` fetch is fatal (502), because without the person there is nothing to show. A section with nothing to resolve (no homeworld, no starships) is not fetched, so it is never reported as unavailable. Species is the exception: it is always fetched, so it can be reported unavailable even when the list is empty.
- **Join by id, not by URL string.** Related resources are matched on the numeric id from `SwapiUrl.TryGetId`, so `.../species/1` and `.../species/1/` are the same resource. A reference that doesn't resolve is skipped: a missing starship is dropped from the list, and a missing species or homeworld becomes `null`.
- **`unknown` / `n/a` normalized in one place.** `SwapiValue.Normalize` turns null, blank, `"unknown"` and `"n/a"` (trimmed, case-insensitive) into `null`. `"none"` is kept because it is a real value (e.g. hair color). Units (`cm`, `kg`) are added by the frontend.
- **Human assumption.** An empty species list becomes Human with `isAssumed: true`, and the UI shows an "assumed" badge. See [Assumptions](#assumptions).
- **All films, flagged.** Details return every film sorted by episode, with `appearsIn` set on the character's films. This matches the wireframe, which dims non-appearing films, and saves the frontend a second request.
- **Domain records as the API contract.** The endpoints return `CharacterSummary` and `CharacterDetails` directly. With one consumer and a contract that changes together with the model, separate DTOs would only duplicate fields. Tradeoff: renaming a domain property changes the JSON. Meanwhile the `Swapi*` records stay separate, and `CharacterService` is the anti-corruption boundary against SWAPI's shape.
- **Thin controllers.** `CharactersController` calls `ICharacterService` and returns `Ok(...)`, or a 404 `Problem(...)` for `null`. Input limits are declarative (`[StringLength(100)]`, `{id:int}`), and `[ApiController]` turns violations into 400s. There is no `try`/`catch` in the controller.
- **Signals store.** One injectable `DatapadStore` holds all state in signals and uses RxJS only for timing (debounce, `switchMap`). That is enough for one screen without a state-management library.
- **Server-side, accent-insensitive search.** `CharacterService.SearchAsync` filters the cached `people` collection with `CompareInfo.IndexOf(..., IgnoreCase | IgnoreNonSpace)`, then sorts by name. Over about 80 records this is effectively free.

## Alternatives considered

- **Angular calls swapi.info directly.** Rejected: there would be no shared cache, search, joins or normalization in the browser, and the UI would make about 15 requests per character and depend on SWAPI's CORS policy.
- **Fetching related resources per URL.** Rejected: 10–15 calls per character against about 6 calls in total with cached collections.
- **CQRS / MediatR.** Rejected: overkill for a read-only aggregator with two queries. Plain services are easier to follow.
- **Separate API DTOs.** Deferred: with one consumer they would mirror the domain models one-to-one. Add them when the API needs to evolve independently.
- **Polly / standard resilience handler.** Deferred: worth adding (see below), but retries need care around timeouts and cold-cache latency, and they weren't needed for correctness.
- **NgRx instead of a signals store.** Rejected: a single screen with four pieces of state doesn't justify the boilerplate.
- **Client-side search.** Rejected: the backend already holds the list, so client-side search would mean shipping all characters up front and duplicating the accent-insensitive matching.

## Assumptions

- **Search matches on name only.** Other fields (species, homeworld, films) are not searched.
- **Empty species means Human, flagged as assumed.** SWAPI leaves species empty for humans. The API returns Human with `isAssumed: true`, and the UI labels it as assumed.
- **First species only.** A character with several species URLs shows only the first.
- **A character's id is the trailing numeric segment of its SWAPI URL** (`https://swapi.info/api/people/1` → `1`, trailing slash tolerated). It is derived in one place, `SwapiUrl.TryGetId`. A person whose URL has no parseable id is left out of results instead of failing the request.
- **SWAPI data is effectively static,** so a 6-hour cache is safe.

## Risks & limitations

- **Third-party availability.** The app depends on swapi.info. If SWAPI is down on a cold cache, the list returns 502. A warm cache keeps serving until it expires.
- **Per-instance in-memory cache and cold start.** `IMemoryCache` is local to the process. A restart empties it, so the first request after a restart pays for the upstream fetches, and multiple instances each warm their own cache.
- **Duplicate calls on a concurrent cold cache.** Concurrent requests on an empty cache may each fetch the same collection before the first result is cached. This is harmless for correctness and limited to about 6 small calls.
- **No retry or backoff.** One failed SWAPI call fails that request (or that section).
- **Human inference can be wrong** for a non-human whose SWAPI species list is empty. The UI's "assumed" badge makes this visible.
- **No authentication or rate limiting.** Anyone who can reach the API can call it as often as they like.
- **No end-to-end tests.** A break between the two halves (e.g. proxy configuration) is caught only by running the app.
- **English / en-US formatting only.** Numbers and labels aren't localized.
- **`InvariantGlobalization` must stay off.** Accent-insensitive search needs ICU culture data. With `InvariantGlobalization=true`, `padme` would stop matching `Padmé`.

## What I'd do with more time

In priority order:

1. **CI.** A GitHub Actions workflow running `dotnet test backend` and `npx ng test --watch=false` on every push and PR.
2. **Resilience.** `Microsoft.Extensions.Http.Resilience` (retry with jitter, circuit breaker, attempt timeout) on the SWAPI client.
3. **Playwright e2e test** for the main flow: load list → search → select → details.
4. **Parallel related fetches.** `GetDetailsAsync` loads the five related collections one after another. `Task.WhenAll` would cut cold-cache latency, and each fetch would keep its own failure handling.
5. **Distributed cache** (e.g. Redis via `HybridCache`) if the API is scaled out.
6. **Docker Compose** to run the API and the built frontend with one command.
7. **Deep-linking:** put the selected character in the URL (`/characters/1`) so it survives reloads and can be shared.
8. **Real images** for characters, films and craft instead of placeholders.

## AI-assisted development

- **Planning with Claude (chat).** I broke the exercise into GitHub issues with estimates and wrote a batch prompt per issue.
- **Implementation with Claude Code in VS Code, under strict TDD.** The rules are in `CLAUDE.md`: test first, confirm the red is for the right reason, minimal code, refactor green. Claude Code never commits; I made every commit.
- **My review.** I reviewed every batch's TDD log (red reason and green run), ran the app manually, and made the product and design calls: the Human assumption, the backend proxy, no CQRS, domain records as the contract.

Tests caught AI-generated mistakes, for example:

1. **Caller cancellation wrapped as `SwapiUnavailableException`.** The first client caught every `OperationCanceledException` without checking the caller's token, so a browser that disconnected would have shown up as a 502 "SWAPI unavailable". `GetPeopleAsync_CallerCancelled_ThrowsOperationCanceledUnwrapped` failed, and the fix tells a timeout apart from caller cancellation.
2. **`[Produces("application/json")]` broke `problem+json`.** The generated `[Produces("application/json")]` forced error responses to `application/json`. The integration tests that assert `application/problem+json` on 400/404/502 failed. The fix is per-response `[ProducesResponseType(..., "application/problem+json")]`.
3. **Hidden text inside the film title.** The screen-reader-only "(character does not appear)" span was placed inside the title element, so the title's text no longer matched the film name. The films spec, which checks the title and the visually hidden span separately, caught it.

Generated code was kept only when its tests passed and its behavior was verified in the running app.

## Guidance for maintainers

Conventions are in [`CLAUDE.md`](CLAUDE.md). In short:

- **TDD:** red for the right reason → green → refactor.
- **Controllers stay thin:** call a service, map the result. Never catch and format errors by hand.
- **Upstream failures** become `SwapiUnavailableException` (→ 502). A failing related resource becomes an `unavailableSections` entry, not a failed page.
- **Every view** handles loading, empty and error states, each with a test.

**Adding a field** (e.g. a character's `created` date):

1. Add the property to the `Swapi*` record (`backend/src/StarWarsDatapad.Application/Swapi/`).
2. Add it to the Domain model (`backend/src/StarWarsDatapad.Domain/Characters/`).
3. Map it in `CharacterService`, using `SwapiValue.Normalize` for text. Write the unit test first, including the `unknown`/missing case.
4. Extend an integration test if the JSON contract matters.
5. Add it to the TypeScript model (`frontend/src/app/core/models/`).
6. Render it in the component, with a spec for both the present and the missing value.

**Adding an endpoint:** add a method to `ICharacterService` and test it in `CharacterService` first. Then add a controller action with `[ProducesResponseType]` for each status (`application/problem+json` for errors) and integration tests in `CharactersEndpointTests` that use `FakeSwapiClient`. Register any new service in the layer's `DependencyInjection.cs`.

**Running a single test:**

```bash
dotnet test backend --filter "FullyQualifiedName~GetPeopleAsync_CallerCancelled"
cd frontend && npx ng test --watch=false --include src/app/features/films/films.spec.ts
cd frontend && npx ng test --watch=false --filter "dims films"
```

## Project tracking

The work is tracked in [GitHub issues](https://github.com/ForgeEngineer/StarWarsDatapad/issues). Each issue has an estimate, and each commit references its issue (`closes #N` / `refs #N`).

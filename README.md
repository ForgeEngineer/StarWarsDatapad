# Star Wars Character Datapad

## Overview

TODO: What the app does and the scope of the exercise.

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download) (`backend/global.json` pins SDK 10.0.100 with `rollForward: latestFeature`, so any 10.0.x feature band works).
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

   Open http://localhost:4200. The dev server proxies `/api` to the API (see `frontend/proxy.conf.json`), so start the API first.

## Running the tests

Backend (xUnit unit and integration tests):

```bash
dotnet test backend
```

Frontend (Vitest via the Angular CLI):

```bash
cd frontend
npx ng test --watch=false
```

The tests never call the real SWAPI: unit tests substitute `ISwapiClient`, and integration tests replace it with a fake inside `WebApplicationFactory`.

## Architecture

TODO: Layers, dependencies and request flow from the Angular UI to SWAPI.

## Key decisions & tradeoffs

TODO: Caching and server-side search, Clean Architecture without CQRS, signals-based UI.

- **Whole-collection fetch + in-memory cache.** swapi.info returns each collection as one full JSON array (no pagination, no search), so the backend fetches whole collections (`people`, `films`, `species`, `planets`, `starships`, `vehicles`) and caches each in `IMemoryCache` with an absolute expiration (`Swapi:CacheDurationMinutes`, default 6 hours). That is about 6 upstream calls in total, against 10–15 per character if each related resource were fetched by URL. Tradeoff: the first request is slower, and data can be stale for up to the cache duration. That is acceptable for data that effectively never changes.
- **Single `SwapiUnavailableException` boundary.** `SwapiClient` turns every upstream failure (non-success status, network error, timeout, malformed or null body) into one Application-layer exception, so the API layer can map all of them to one HTTP result (502). Caller cancellation is deliberately not wrapped.
- **Caching as a decorator.** `CachedSwapiClient` wraps the typed `SwapiClient` behind the same `ISwapiClient` interface. `SwapiClient` stays focused on HTTP and JSON, and each class is unit tested on its own. Failures are never cached.
- **Domain models separate from SWAPI records.** `CharacterSummary` (and the models that follow) live in Domain; the `Swapi*` records in Application mirror SWAPI's JSON exactly. SWAPI's shape is an external contract we don't control, so `CharacterService` acts as the anti-corruption boundary: SWAPI records go in, our models come out, and a change upstream is absorbed in one place.
- **Server-side search.** swapi.info has no search endpoint, so `CharacterService.SearchAsync` filters the cached `people` collection itself: a trimmed, case- and accent-insensitive *contains* match on the name (`CompareInfo.IndexOf` with `IgnoreCase | IgnoreNonSpace`, so `padme` finds `Padmé Amidala`), results sorted by name. Over about 80 cached records this is effectively free. This relies on ICU culture data, so the API must not run with `InvariantGlobalization=true`.
- **Partial failure on character details.** `CharacterService.GetDetailsAsync` loads each related collection (species, planets, films, starships, vehicles) in its own `try`/`catch` for `SwapiUnavailableException`. If one fails, only that section is left empty (or `null`), and its name (`species`, `homeworld`, `films`, `starships`, `vehicles`) is added to `CharacterDetails.UnavailableSections`, so the UI can say "couldn't load" instead of "none". One failing related resource doesn't blank the whole page. Only the `people` fetch is fatal (502), because without the person there is nothing to show. A section with nothing to resolve (no species, no homeworld, no starships) is not fetched at all, so it is never reported as unavailable.
- **Joins by id, not by URL string.** Related resources are matched on the numeric id from `SwapiUrl.TryGetId`, so `.../species/1` and `.../species/1/` are the same resource. A reference that doesn't resolve (unknown id or malformed URL) is skipped: a missing starship is dropped from the list, and a missing species or homeworld becomes `null`.
- **"unknown" / "n/a" normalized in one place.** `SwapiValue.Normalize` turns null, blank, `"unknown"` and `"n/a"` (trimmed, case-insensitive) into `null` and trims everything else. `"none"` is kept because it is a real value (e.g. hair color). The backend returns raw SWAPI text otherwise: units (`cm`, `kg`) are a presentation concern for the frontend.
- **All films, flagged.** Details return every film sorted by episode, with `AppearsIn` marking the character's films. That matches the wireframe, which shows non-appearing films dimmed, and saves the frontend a second request.

## Alternatives considered

TODO: Options weighed and why they were not chosen.

## Assumptions

TODO: Assumptions made about SWAPI data and the requirements.

- **Search matches on name only.** Other fields (species, homeworld, films) are not searched.
- **No species means "not specified", not "Human".** SWAPI leaves `species` empty for many humans, but we don't infer a species from missing data: `Species` is `null` and the UI shows it as not specified.
- **First species only.** A character with several species URLs shows only the first.
- **A character's id is the trailing numeric segment of its SWAPI URL** (`https://swapi.info/api/people/1` → `1`; a trailing slash is tolerated). This is derived in one place, `SwapiUrl.TryGetId`. A person whose URL has no parseable id is left out of results instead of failing the request.

## Risks & limitations

TODO: Upstream availability, cache staleness, data quality.

- **No retry or backoff.** One failed SWAPI call fails the request. With more time I would add `Microsoft.Extensions.Http.Resilience` (retry with jitter, circuit breaker).
- **Cold-cache stampede.** Concurrent requests on an empty cache may each call SWAPI for the same collection before the first result is cached. This is harmless for correctness and limited to about 6 small calls.
- **Per-instance cache.** `IMemoryCache` is local to the process, so multiple instances each warm their own cache, and a restart empties it. A distributed cache would be needed to scale out.

## What I'd do with more time

- **Fetch related collections in parallel.** `GetDetailsAsync` loads the five related collections one after another. They are cached, so this rarely matters, but on a cold cache `Task.WhenAll` would cut first-request latency (each fetch would still keep its own failure handling).

TODO: Next steps and improvements.

## AI-assisted development

TODO: How AI tools were used and how their output was verified.

## Guidance for maintainers

TODO: Conventions, how to add a feature, where things live (see also `CLAUDE.md`).

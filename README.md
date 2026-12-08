# Star Wars Character Datapad

## Overview

TODO: What the app does and the scope of the exercise.

## Running the application

Prerequisites: .NET 10 SDK, Node.js (LTS) and npm.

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

## Alternatives considered

TODO: Options weighed and why they were not chosen.

## Assumptions

TODO: Assumptions made about SWAPI data and the requirements.

## Risks & limitations

TODO: Upstream availability, cache staleness, data quality.

## What I'd do with more time

TODO: Next steps and improvements.

## AI-assisted development

TODO: How AI tools were used and how their output was verified.

## Guidance for maintainers

TODO: Conventions, how to add a feature, where things live (see also `CLAUDE.md`).

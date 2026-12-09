# Task Board

A small kanban board with three columns (To do, In progress, Done). It is a practice project: an ASP.NET Core 8 Web API with SQLite on the back end and an Angular 19 single-page app on the front end.

It is not used by any company or client. The sample cards you can switch on are made up.

## What it does

- Add cards with a title, optional details and a priority
- Drag cards between columns and reorder them inside a column (HTML5 drag and drop)
- Card order is saved on the server, so it survives a reload
- Delete cards
- Server-side validation (empty or too long titles) with error messages in the UI

Drag and drop uses the browser's built-in HTML5 events, so it works with a mouse. It does not work on touch screens yet.

## Stack

| Part | Tech |
| --- | --- |
| API | ASP.NET Core 8 minimal APIs, Entity Framework Core 8, SQLite |
| Tests | xUnit with `WebApplicationFactory` (runs the real API against a temporary SQLite file) |
| Web | Angular 19, standalone components, signals, `HttpClient` |
| CI | GitHub Actions: `dotnet test` and `ng build` |

## Run it

You need the .NET 8 SDK and Node 20 or newer.

```bash
cd web
npm install
npx ng build

cd ../api/TaskBoard.Api
SeedDemoData=true ASPNETCORE_URLS=http://localhost:5090 dotnet run
```

Open http://localhost:5090. `SeedDemoData=true` adds seven made-up cards. Leave it out to start empty.

For live reload, run the API as above and use `npx ng serve` in `web` (`/api` is proxied to port 5090).

### Tests

```bash
dotnet test api/TaskBoard.sln
```

## API

| Method | Route | Notes |
| --- | --- | --- |
| GET | `/api/tasks` | All cards, ordered by column and position |
| POST | `/api/tasks` | Body: `title`, `description`, `priority` (Low, Medium, High). New cards go to the end of To do |
| PUT | `/api/tasks/{id}` | Edit title, description and priority |
| POST | `/api/tasks/{id}/move` | Body: `status` (Todo, Doing, Done) and `index`. Both columns are renumbered |
| DELETE | `/api/tasks/{id}` | 204 on success |

## Possible next steps

- Touch support for dragging
- Edit cards in the UI (the PUT endpoint already exists)
- Multiple boards and user accounts

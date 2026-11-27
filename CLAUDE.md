# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

FinTrack: personal finance manager for tracking day-to-day money questions — subscriptions and other
recurring charges (`RecurringRule`), credit card usage (`AccountType.CreditCard` + card statement import),
transfers/one-off payments, and category-based spending such as car costs. Backend is an ASP.NET Core
(.NET 10) layered API on PostgreSQL; frontend is a Vite + React 19 + Tailwind 4 SPA.

Feature docs live in [docs/](docs/) (`architecture.md`, `database.md`, `roadmap.md`) and the endpoint
catalogue with request payload shapes is in [README.md](README.md).

## Commands

Backend (run from repo root; the solution is `FinTrack.sln`):

```powershell
dotnet build
dotnet test
dotnet test --filter "FullyQualifiedName~AccountServiceTests.CreateAsync_WhenNameIsEmpty_ReturnsFailure"
dotnet run --project backend/FinTrack.Api          # http://localhost:5244, Swagger at /swagger
```

EF Core migrations (Infrastructure holds the model, Api is the startup host):

```powershell
dotnet ef migrations add <Name> --project backend/FinTrack.Infrastructure --startup-project backend/FinTrack.Api
dotnet ef database update      --project backend/FinTrack.Infrastructure --startup-project backend/FinTrack.Api
```

Frontend (from `frontend/fintrack-web`; on this machine use `npm.cmd` when PowerShell blocks `npm`):

```powershell
npm install
npm.cmd run dev     # http://localhost:5173
npm.cmd run build   # tsc -b && vite build
npm.cmd run lint
```

Full stack:

```powershell
docker compose -f infra/docker-compose.yml up --build     # web :3000, api :5000, postgres :5432
docker compose -f infra/docker-compose.yml up -d postgres # just the DB, for local dotnet run
docker compose -f infra/docker-compose.yml down -v        # wipe DB to re-run seed migrations
```

## Architecture

Four backend projects with a strict dependency direction:

- `FinTrack.Domain` — entities and enums only, no dependencies.
- `FinTrack.Application` — DTOs, request records, services, **and the repository interfaces**.
- `FinTrack.Infrastructure` — EF Core `FinTrackDbContext`, entity configurations, migrations, and the
  repository implementations. It references Application (not the other way round).
- `FinTrack.Api` — thin controllers, Swagger, composition root.

Each feature is a same-named folder in Application and Infrastructure (`Accounts/`, `Transactions/`,
`Imports/`, `Categorization/`, `Installments/`, `Recurring/`, `Forecast/`, `Dashboard/`). Adding a
feature means: entity + enum → EF configuration + migration → `I<X>Repository` in Application +
implementation in Infrastructure → service + DTOs → controller → register both in
`Application/DependencyInjection.cs` and `Infrastructure/DependencyInjection.cs` → add the typed call to
`frontend/fintrack-web/src/api.ts`.

### Conventions that matter

- **Result pattern, not exceptions.** Services return `Result` / `Result<T>` (`Application/Common/Result.cs`)
  for validation failures. Controllers map to HTTP status by **string-matching `result.Error`** (see
  `AccountsController.Delete`, `CategoriesController`). Changing a message like
  `"Account has transactions and cannot be deleted."` silently turns a 409 into a 400 — update both sides
  and the tests that assert on the literal.
- **Unhandled exceptions never reach the client raw.** `Api/Middleware/GlobalExceptionHandler.cs` logs
  them with the trace id and writes a ProblemDetails 500 whose `detail` and `message` carry a generic
  Portuguese sentence. Keep using `Result` for anything the user can fix — the handler is the net for
  what nobody predicted, not an error channel. `GET /health` checks the DbContext connection.
- **Fixed demo user.** There is no auth yet; each controller declares its own
  `DemoUserId = 11111111-1111-1111-1111-111111111111`, matching `Infrastructure/Persistence/DemoSeedIds.cs`.
  Every repository query filters by `userId`, so keep threading it through — the model is already
  multi-user and JWT is a planned phase.
- **Enums are strings on both wires.** `JsonStringEnumConverter` in `Program.cs` for JSON, and the EF
  configurations persist enums as strings. The frontend mirrors them as string-union types at the top of
  `src/api.ts`; keep those in sync when an enum member is added.
- **Dates are `DateOnly`** on `Date`/`DueDate`/`PaymentDate`, `DateTime` only for `CreatedAt`.
- **Migrations run automatically only in Development** (`Program.cs` calls `Database.Migrate()` inside the
  `IsDevelopment()` block). Demo seed data (accounts, categories, June 2026 transactions) is inserted *by a
  migration* (`AddDemoSeedData`), so changing the seed means a new migration, and resetting it means
  `down -v`.

### Imports (`Application/Imports/ImportService.cs`)

The largest and most delicate piece. CSV, Excel and card-statement flows all normalise to
`List<List<string>>` rows, then share `ParseAndValidateAsync` → `BuildPreview` (preview) or
`CommitRowsAsync` (commit), so preview and commit always agree. All three carry an `ImportDefaults`
(account, category, amount mode) so a file missing those columns still imports. Notes:

- Header matching goes through `ColumnAliases`, which accepts Portuguese and English names
  (`valor`, `descricao`, `vencimento`, …). Add new spellings there rather than at call sites.
- **The CSV separator is detected per file** (`DetectSeparator`) — pt-BR spreadsheets export `;` because
  `,` is the decimal separator. `StripBom` also drops the UTF-8 BOM Excel writes, which would otherwise
  break the first header name.
- **`ImportAmountMode` decides the sign convention** when the file has no `type` column: `CardStatement`
  (default) reads positive as an expense, `BankStatement` reads negative as an expense, and
  `AllExpense`/`AllIncome` force one. Getting this wrong silently files every row under the wrong type,
  so it is an explicit choice in the UI rather than a guess.
- `TryParseDecimal` treats whichever of `.` / `,` comes **last** as the decimal separator, so `1.234,56`
  and `1,234.56` both work; it also handles `R$`, non-breaking spaces and `(120,50)` for negatives.
- **Excel is parsed by hand** — `ZipArchive` + `XDocument` over the `.xlsx` OOXML parts (shared strings,
  worksheet lookup, A1-reference column indexing). There is no ClosedXML/EPPlus dependency; don't assume one.
- **PDF statements** go through PdfPig text extraction (`ExtractCardStatementContent` sniffs the `%PDF`
  magic bytes on the base64 payload the frontend sends). Image-only PDFs yield nothing — that is expected.
- Card statement lines are matched by a single `CardStatementLineRegex` handling `dd/MM`, `dd/MM/yyyy`,
  `yyyy-MM-dd` and both `1.234,56` and `1234.56` amounts; missing years are inferred from `dueDate`.
- **Category resolution is a fixed ladder**, and the order is the point: file column → the user's
  `CategoryKeywordRule`s (highest `Priority` first) → `CategorySuggestions` (a built-in merchant
  dictionary, expenses only, resolved against the user's own categories *by name*) → the default
  category chosen for that import → a category named "Outros". The guess deliberately runs **before**
  the default: with the default first, one choice swallowed the whole file and every row landed in the
  same category. Each row reports which rung it used in `CategorySource`, and the preview shows it.
- Add merchants to `CategorySuggestions.Rules`, ordered most specific first ("mercadolivre" before
  "mercad"). Keywords are matched lower-cased and accent-stripped via `CategorySuggestions.Normalize`,
  so write them without accents.
- Row-level errors are user-facing Portuguese strings carried in `CsvImportRowPreviewDto.Errors`. Unlike
  service `Result` errors they are never string-matched by a controller, so they are safe to reword.

### Frontend

Thin shell plus one component per screen:

- `src/App.tsx` — header, month picker, tabs (Resumo / Lançamentos / Importar / Cadastros), the single
  `loadData` fetch and the transaction dialog. It owns shared server state; everything else is a prop.
- `src/components/ImportPanel.tsx` and `Settings.tsx` hold their own form state and call `api` directly,
  reporting back through an `onImported` / `onChanged` callback that re-runs `loadData`.
- `src/components/ui.tsx` — `Card`, `Input`, `Select`, `MoneyInput`, `Button`, `Modal`, … Use these rather
  than hand-rolling Tailwind classes per form.
- `src/lib/format.ts` and `src/lib/transactions.ts` — money/date helpers and the form-draft types. Keep
  non-component exports here: the eslint `react-refresh/only-export-components` rule fails the build
  otherwise.

Two conventions worth keeping:

- **Money fields are text in state**, parsed with `parseMoney` only on submit. Binding an amount through
  `Number()` round-trips `"10."` back to `"10"` and makes decimals impossible to type.
- **Dates use `toIsoDate` (local), never `toISOString().slice(0,10)`** — the latter converts to UTC first
  and rolls the day forward at night in Brazil.

All HTTP goes through the single `api` object in `src/api.ts` — no fetch calls elsewhere. Charts are
`React.lazy`-loaded from `src/components/Charts.tsx` to keep Recharts out of the initial chunk.

`VITE_API_BASE_URL` defaults to `http://localhost:5244` for local dev. In Docker it is built as an **empty
string** so requests stay same-origin and nginx (`nginx.conf`) proxies `/api/` to `api:8080`. CORS in
`Program.cs` only allows the `:3000` and `:5173` origins — new dev ports must be added there.

## CI

`.github/workflows/ci.yml` runs `dotnet restore/build/test`, `npm ci && npm run build`, then
`docker compose build`. Note it does **not** run `npm run lint`, so run it locally before pushing frontend
changes.

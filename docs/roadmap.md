# FinTrack Roadmap

Phases 1–3 are the history of what shipped. Phase 4 onwards is the plan, ordered so that each phase
removes an obstacle for the next one: the error contract before auth, the credit-card cycle before
budgets, the frontend data layer before new screens.

## Phase 1 — done

- ASP.NET Core Web API backend
- EF Core with PostgreSQL
- CRUD for categories
- CRUD for accounts
- CRUD for transactions
- Monthly dashboard summary endpoint
- Basic React frontend
- Docker Compose
- README with local setup
- Unit tests for application services
- Initial GitHub Actions CI

## Phase 2 — done

- Installment purchase generation
- Recurring transaction generation
- Forecast for upcoming months
- CSV import with preview and validation
- Import history

## Phase 3 — partially done

- [x] Excel import (hand-rolled `ZipArchive` + `XDocument` OOXML reader)
- [x] PDF/card statement text import (PdfPig)
- [x] Credit card statement parsing
- [x] Automatic categorization by keywords, plus the built-in `CategorySuggestions` merchant dictionary
- [ ] Monthly budget by category → Phase 7
- [ ] Report export → Phase 7
- [ ] JWT authentication → Phase 5
- [ ] Cloud deployment → Phase 9
- [ ] CI/CD pipeline — CI runs build/test/lint/compose build; no deploy stage yet → Phase 9
- [ ] Basic observability — structured logging, ProblemDetails and `/health` landed in Phase 4;
      metrics and traces are still missing → Phase 9

## Phase 4 — foundation hardening (in progress)

Cheap changes that stop known bugs and blind spots from reaching users.

- [x] Fix `RecurringDateCalculator`: a weekly rule whose `dayOfMonth` anchor fell more than 7 days
      before `startDate` emitted occurrences before the rule started, which also inflated the forecast.
- [x] Import deduplication in a single query (`GetExistingImportHashesAsync`) instead of one
      `EXISTS` per row — a 300-line statement was 300 round-trips.
- [x] Index `Transactions` on `(UserId, Date)`, `(UserId, AccountId)` and `(UserId, CategoryId)`:
      the dashboard, the listing, the forecast and the "can this account be deleted?" checks all
      filter on exactly those.
- [x] `GlobalExceptionHandler` + `AddProblemDetails`: unhandled exceptions are logged with the trace
      identifier and answered with a ProblemDetails 500 instead of a bare stack trace.
- [x] `GET /health` with a DbContext connectivity check, wired to the `api` container healthcheck so
      `web` waits for a working API.
- [x] Validate `year` on `GET /api/forecast` (it reached `new DateOnly(0, …)` and threw a 500).
- [x] Run `npm run lint` in CI.
- [ ] Review the remaining query-parameter guards for the same `DateOnly` construction hazard.
- [ ] Move the database password out of `appsettings.json` and `infra/docker-compose.yml` into
      `.env` / user-secrets, and add a `.env.example`.
- [ ] Stop running the container API with `ASPNETCORE_ENVIRONMENT=Development` (it exposes Swagger,
      detailed errors and auto-migration); add an explicit migration step instead.

## Phase 5 — error contract and identity

The two pieces of debt that make every later feature more expensive.

- [ ] Replace string-matched errors with a code: `Result` carries `(Code, Message)` and controllers
      switch on the code. Today rewording `"Account has transactions and cannot be deleted."`
      silently turns a 409 into a 400.
- [ ] Introduce `ICurrentUser` injected into controllers, still returning the demo id. This removes
      the nine copies of `DemoUserId` and makes the next item a single change.
- [ ] JWT authentication: `User` already exists and every repository query filters by `userId`, so
      this is an edge concern — registration, login, token issuing, `[Authorize]`.
- [ ] Integration tests over HTTP (`WebApplicationFactory` + Testcontainers). The status-code mapping
      has no test coverage at all right now.

## Phase 6 — credit card as a first-class domain

`AccountType.CreditCard` exists but the card itself is not modelled, which is the gap closest to the
app's stated purpose.

- [ ] Add closing day, due day and limit to `Account` (or a dedicated `CreditCard` entity).
- [ ] A statement entity grouping transactions into a billing cycle, derived from the closing day.
- [ ] Limit usage: committed vs. available, including future installments.
- [ ] "Pay the statement" flow producing the settling transaction, so the import no longer has to
      recognise and skip `Pagamento recebido` lines as a heuristic.
- [ ] Surface the current cycle on the dashboard.

## Phase 7 — money that moves, and budgets

- [ ] Transfers between accounts. `TransactionType` only has `Income`/`Expense`, so a transfer is
      currently two unrelated rows that inflate both totals for the month. Needs either a `Transfer`
      type or a `TransferId` pairing, plus handling in the dashboard, forecast and import.
- [ ] Per-account current balance (`InitialBalance` plus its transactions) as an endpoint and on the
      accounts screen. "How much is in account X" is not answerable today.
- [ ] Monthly budget per category, with the dashboard showing consumption against the ceiling.
- [ ] Report export (CSV first, PDF later).

## Phase 8 — usability of the daily loop

- [ ] Bulk recategorization and description search on the transactions list — after importing 300
      rows, fixing categories one at a time is the real bottleneck.
- [ ] Let the user override the "already imported" verdict: two genuine identical purchases on the
      same day currently get dropped as duplicates.
- [ ] Pagination on `GET /api/transactions`, and `GROUP BY` in SQL for the forecast instead of
      summing every row in memory; collapse the monthly summary's seven queries into two.
- [ ] Replace the single `loadData` with a cached data layer (React Query): it refetches all eight
      endpoints on every filter change and after every save, and has no request cancellation.
- [ ] Frontend tests (vitest + Testing Library), starting with `parseMoney` and `toIsoDate`.
- [ ] Upload files as `multipart/form-data` instead of base64 inside the JSON body.
- [ ] Split `ImportService` (1.1k lines) into readers per format, a categorization resolver and the
      commit service.

## Phase 9 — deploy and observability

- [ ] Cloud deployment and a CD stage after CI.
- [ ] Structured logging with correlation, plus metrics and traces (OpenTelemetry).
- [ ] Database backup and restore routine.

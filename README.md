# FinTrack

FinTrack is a personal finance management system for tracking income, expenses, accounts, categories, installments, recurring transactions, imports and dashboards.

## Current Scope

The project is starting with the backend MVP:

- ASP.NET Core Web API
- C#
- Entity Framework Core
- PostgreSQL
- Layered architecture
- CRUD: categories, accounts and transactions
- Monthly dashboard summary
- React frontend with Vite, TypeScript, Tailwind CSS and Recharts
- Frontend forms for accounts, categories and transactions
- CSV, Excel and credit card statement imports with preview, validation and import history
- Automatic categorization by keyword rules during imports

## Project Structure

```text
finance-manager/
├── backend/
│   ├── FinTrack.Api/
│   ├── FinTrack.Application/
│   ├── FinTrack.Domain/
│   └── FinTrack.Infrastructure/
├── docs/
├── frontend/
│   └── fintrack-web/
├── infra/
│   └── docker-compose.yml
└── README.md
```

## Running With Docker

Start the full stack:

```powershell
docker compose -f infra/docker-compose.yml up --build
```

Services:

- Frontend: `http://localhost:3000`
- API: `http://localhost:5000`
- Swagger: `http://localhost:5000/swagger`
- PostgreSQL: `localhost:5432`

In `Development`, the API applies EF Core migrations automatically on startup.

Stop the stack:

```powershell
docker compose -f infra/docker-compose.yml down
```

Reset the local Docker database when you want a clean seed:

```powershell
docker compose -f infra/docker-compose.yml down -v
docker compose -f infra/docker-compose.yml up --build
```

## Running Locally For Development

Use three terminals.

Prerequisites:

- .NET 10 SDK
- Node.js and npm
- Docker, for PostgreSQL or the full stack

Terminal 1: start PostgreSQL:

```powershell
docker compose -f infra/docker-compose.yml up -d postgres
```

Restore and build the backend:

```powershell
dotnet restore
dotnet build
```

Apply database migrations when running the API outside Docker. Install `dotnet-ef` first if needed with `dotnet tool install --global dotnet-ef`.

```powershell
dotnet ef database update --project backend/FinTrack.Infrastructure --startup-project backend/FinTrack.Api
```

Terminal 2: run the API:

```powershell
dotnet run --project backend/FinTrack.Api
```

Swagger will be available at the URL printed by the API, usually:

```text
http://localhost:5244/swagger
```

Terminal 3: run the frontend:

```powershell
cd frontend/fintrack-web
npm install
npm.cmd run dev
```

The frontend expects the API at:

```text
http://localhost:5244
```

To override it, create `frontend/fintrack-web/.env` using `.env.example`:

```text
VITE_API_BASE_URL=http://localhost:5244
```

On shells that do not block PowerShell scripts, `npm run dev` also works.

The frontend is organised in four tabs, with a month picker and a **Novo lançamento** button always
available in the header:

- **Resumo**: monthly cards, income x expense chart, expenses by category and the next-months forecast;
- **Lançamentos**: the month's transactions with filters by type, status, account and category, plus
  edit, delete and paid/pending actions;
- **Importar**: CSV, Excel and card statement, each with a file picker, the import defaults, a preview
  showing what will be created and the import history;
- **Cadastros**: accounts, categories, subscriptions and fixed bills, instalment purchases and the
  keyword rules used to categorise imports automatically.

Adding or editing a transaction happens in a dialog, so it is reachable from any tab.

The application also includes demo seed data for the development user:

- default accounts;
- default income and expense categories;
- sample June 2026 transactions.

## Tests

Run backend tests:

```powershell
dotnet test
```

Current unit coverage focuses on:

- `AccountService`
- `TransactionService`
- Excel import parsing and commit flow
- credit card statement parsing and commit flow

## CI

The repository includes a GitHub Actions workflow at `.github/workflows/ci.yml`.

It runs:

- `dotnet restore`
- `dotnet build`
- `dotnet test`
- `npm ci`
- `npm run build`
- `docker compose build`

## Category Endpoints

- `GET /api/categories`
- `GET /api/categories/{id}`
- `POST /api/categories`
- `PUT /api/categories/{id}`
- `DELETE /api/categories/{id}`

Example request:

```json
{
  "name": "Food",
  "type": "Expense",
  "parentCategoryId": null
}
```

## Account Endpoints

- `GET /api/accounts`
- `GET /api/accounts/{id}`
- `POST /api/accounts`
- `PUT /api/accounts/{id}`
- `DELETE /api/accounts/{id}`

Example request:

```json
{
  "name": "Main Bank Account",
  "type": "BankAccount",
  "initialBalance": 1000.00
}
```

## Transaction Endpoints

- `GET /api/transactions`
- `GET /api/transactions/{id}`
- `POST /api/transactions`
- `PUT /api/transactions/{id}`
- `DELETE /api/transactions/{id}`

Available filters for `GET /api/transactions`:

- `startDate`
- `endDate`
- `categoryId`
- `accountId`
- `type`
- `isPaid`

Example filtered request:

```text
GET /api/transactions?startDate=2026-06-01&endDate=2026-06-30&type=Expense&isPaid=false
```

Example create request:

```json
{
  "accountId": "00000000-0000-0000-0000-000000000000",
  "categoryId": "00000000-0000-0000-0000-000000000000",
  "description": "Groceries",
  "amount": 150.75,
  "type": "Expense",
  "date": "2026-06-01",
  "dueDate": "2026-06-05",
  "isPaid": false,
  "paymentDate": null
}
```

## Dashboard Endpoints

- `GET /api/dashboard/monthly-summary?year=2026&month=6`

The monthly summary returns:

- `totalIncome`
- `totalExpense`
- `balance`
- `expensesByCategory`
- `incomeByCategory`
- `upcomingPayments`
- `paidExpenses`
- `unpaidExpenses`

## Import Endpoints

- `POST /api/imports/csv/preview`
- `POST /api/imports/csv/commit`
- `POST /api/imports/excel/preview`
- `POST /api/imports/excel/commit`
- `POST /api/imports/card-statement/preview`
- `POST /api/imports/card-statement/commit`
- `GET /api/imports`
- `GET /api/category-keyword-rules`
- `POST /api/category-keyword-rules`
- `PUT /api/category-keyword-rules/{id}`
- `DELETE /api/category-keyword-rules/{id}`

CSV requests send `fileName` and `content`. Excel requests send `fileName` and `contentBase64`.

Both also accept the import defaults, used for any column the file does not have:

- `defaultAccountId`
- `defaultCategoryId`
- `amountMode`

`amountMode` decides how the sign of the amount is read when the file has no `type` column:

- `CardStatement` (default): positive is an expense, negative is an income;
- `BankStatement`: negative is an expense, positive is an income;
- `AllExpense` / `AllIncome`: every row gets that type.

The separator is detected per file, so `,`, `;` and tab all work, and `1.234,56`, `1,234.56`, `R$ 89,90`
and `(120,50)` are all read correctly.

Both formats use the same columns:

- `description`
- `amount`
- `type`
- `date`
- `accountId`
- `categoryId`
- `dueDate`
- `isPaid`
- `paymentDate`

Required columns are `description`, `amount` and `date`. `type`, `accountId` and `categoryId` can be provided in the file or resolved from the selected import defaults and keyword rules. Supported date formats include `yyyy-MM-dd`, `dd/MM/yyyy`, `d/M/yyyy`, `dd-MM-yyyy`, `d-M-yyyy`, `dd.MM.yyyy` and `d.M.yyyy`.

`categoryId` can be left empty. The category is then resolved in this order:

1. an active keyword rule matching the description and type, highest priority first;
2. a built-in merchant dictionary that recognises common Brazilian expenses (pharmacies, fuel stations,
   ride hailing, streaming, supermarkets, marketplaces, utilities and so on) and maps them to one of
   your own categories by name;
3. the `defaultCategoryId` sent with the import;
4. a category named `Outros`.

The guess runs before the default on purpose, so choosing a default does not put every row in the same
category. Each preview row reports which step was used in `categorySource`, and the import screen shows
it per row along with a count of what could not be identified.

Credit card statement requests send:

- `fileName`
- `content`
- `contentBase64` for PDF uploads
- `accountId`
- `dueDate`
- `isPaid`
- `paymentDate`
- `defaultCategoryId`

The current statement parser accepts pasted text, text files, or binary PDF content uploaded by the frontend. Each purchase line should follow this shape after text extraction:

```text
01/06 Mercado Central R$ 120,50
02/06 App Corrida 35.90
2026-06-03 Streaming 29.90
```

Supported purchase dates are `dd/MM`, `dd/MM/yyyy` and `yyyy-MM-dd`. When the line uses `dd/MM`, the year is inferred from `dueDate`. Imported statement rows are created as `Expense` transactions for the selected card account, using the statement due date as `dueDate`. Leave category matching to active keyword rules by registering rules in the category keyword panel before importing.

Example card statement preview request:

```json
{
  "fileName": "fatura-junho.txt",
  "content": "01/06 Mercado Central R$ 120,50\n02/06 App Corrida 35.90",
  "accountId": "00000000-0000-0000-0000-000000000000",
  "dueDate": "2026-06-10",
  "isPaid": false,
  "paymentDate": null
}
```

Binary `.pdf` extraction depends on the PDF text layer. Scanned/image-only statements may need OCR or manual text correction before import.

## Operational Endpoints

- `GET /health` — liveness plus a `FinTrackDbContext` connectivity check. Returns `Healthy` with 200,
  or `Unhealthy` with 503 when the database cannot be reached. The `api` container's Docker
  healthcheck polls it, and `web` only starts once it passes.

## Notes

The API currently uses a fixed demo user id. Authentication with JWT is planned for a future phase.

Unhandled exceptions are turned into an RFC 9457 ProblemDetails response by `GlobalExceptionHandler`
(500, Portuguese `detail`, no stack trace) and logged with the request's trace identifier. Validation
failures still come back as `{ "message": "..." }` from the controllers.

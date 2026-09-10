import { useCallback, useEffect, useMemo, useState } from 'react'
import { ChevronLeft, ChevronRight, Loader2, Plus, RefreshCcw } from 'lucide-react'
import {
  api,
  type Account,
  type Category,
  type CategoryKeywordRule,
  type CreateTransactionRequest,
  type ForecastMonth,
  type ImportBatch,
  type MonthlySummary,
  type RecurringRule,
  type Transaction,
} from './api'
import { addMonths, monthNames, monthRange } from './lib/format'
import {
  draftFromTransaction,
  emptyDraft,
  emptyFilters,
  type ListFilters,
  type TransactionDraft,
} from './lib/transactions'
import ImportPanel from './components/ImportPanel'
import Overview from './components/Overview'
import Settings from './components/Settings'
import TransactionDialog from './components/TransactionDialog'
import TransactionList from './components/TransactionList'
import { Button } from './components/ui'

const tabs = [
  { id: 'overview', label: 'Resumo' },
  { id: 'transactions', label: 'Lançamentos' },
  { id: 'import', label: 'Importar' },
  { id: 'settings', label: 'Cadastros' },
] as const

type TabId = (typeof tabs)[number]['id']

const now = new Date()

export default function App() {
  const [tab, setTab] = useState<TabId>('overview')
  const [year, setYear] = useState(now.getFullYear())
  const [month, setMonth] = useState(now.getMonth() + 1)
  const [filters, setFilters] = useState<ListFilters>(emptyFilters)

  const [summary, setSummary] = useState<MonthlySummary | null>(null)
  const [transactions, setTransactions] = useState<Transaction[]>([])
  const [accounts, setAccounts] = useState<Account[]>([])
  const [categories, setCategories] = useState<Category[]>([])
  const [recurringRules, setRecurringRules] = useState<RecurringRule[]>([])
  const [forecast, setForecast] = useState<ForecastMonth[]>([])
  const [importHistory, setImportHistory] = useState<ImportBatch[]>([])
  const [keywordRules, setKeywordRules] = useState<CategoryKeywordRule[]>([])

  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [dialogDraft, setDialogDraft] = useState<TransactionDraft | null>(null)
  const [editingId, setEditingId] = useState<string | null>(null)
  const [isSaving, setIsSaving] = useState(false)

  const period = useMemo(() => monthRange(year, month), [year, month])

  const loadData = useCallback(async () => {
    try {
      const [
        summaryData,
        transactionsData,
        accountsData,
        categoriesData,
        recurringData,
        forecastData,
        historyData,
        rulesData,
      ] = await Promise.all([
        api.getMonthlySummary(year, month),
        api.getTransactions({
          startDate: period.startDate,
          endDate: period.endDate,
          type: filters.type,
          accountId: filters.accountId,
          categoryId: filters.categoryId,
          isPaid: filters.isPaid === '' ? '' : filters.isPaid === 'true',
        }),
        api.getAccounts(),
        api.getCategories(),
        api.getRecurringRules(),
        api.getForecast(year, month, 6),
        api.getImportHistory(),
        api.getCategoryKeywordRules(),
      ])

      setSummary(summaryData)
      setTransactions(transactionsData)
      setAccounts(accountsData)
      setCategories(categoriesData)
      setRecurringRules(recurringData)
      setForecast(forecastData)
      setImportHistory(historyData)
      setKeywordRules(rulesData)
      setError(null)
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Erro ao carregar os dados.')
    } finally {
      setIsLoading(false)
    }
  }, [filters, month, period.endDate, period.startDate, year])

  useEffect(() => {
    // Fetching on mount and whenever the period or filters change is what this effect is for.
    // Every setState inside loadData happens after the network round-trip, not synchronously.
    // eslint-disable-next-line react-hooks/set-state-in-effect
    void loadData()
  }, [loadData])

  function openNew() {
    setEditingId(null)
    setDialogDraft(emptyDraft(accounts[0]?.id ?? ''))
  }

  function openEdit(transaction: Transaction) {
    setEditingId(transaction.id)
    setDialogDraft(draftFromTransaction(transaction))
  }

  async function saveTransaction(payload: CreateTransactionRequest) {
    setIsSaving(true)
    setError(null)

    try {
      if (editingId) {
        await api.updateTransaction(editingId, payload)
      } else {
        await api.createTransaction(payload)
      }

      setDialogDraft(null)
      setEditingId(null)
      await loadData()
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Erro ao salvar o lançamento.')
    } finally {
      setIsSaving(false)
    }
  }

  async function runAction(action: () => Promise<unknown>) {
    setError(null)

    try {
      await action()
      await loadData()
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Não foi possível concluir a ação.')
    }
  }

  function deleteTransaction(transaction: Transaction) {
    if (window.confirm(`Excluir "${transaction.description}"?`)) {
      void runAction(() => api.deleteTransaction(transaction.id))
    }
  }

  function togglePaid(transaction: Transaction) {
    void runAction(() =>
      api.updateTransaction(transaction.id, {
        accountId: transaction.accountId,
        categoryId: transaction.categoryId,
        description: transaction.description,
        amount: transaction.amount,
        type: transaction.type,
        date: transaction.date,
        dueDate: transaction.dueDate,
        isPaid: !transaction.isPaid,
        paymentDate: transaction.isPaid ? null : transaction.date,
      }),
    )
  }

  function shiftMonth(delta: number) {
    const next = addMonths(year, month, delta)
    setYear(next.year)
    setMonth(next.month)
  }

  return (
    <div className="min-h-screen bg-slate-50 text-slate-900">
      <header className="sticky top-0 z-40 border-b border-slate-200 bg-white">
        <div className="mx-auto flex max-w-6xl flex-wrap items-center gap-3 px-4 py-3">
          <p className="mr-auto text-lg font-semibold tracking-tight">
            Fin<span className="text-teal-700">Track</span>
          </p>

          <div className="flex items-center gap-1 rounded-lg border border-slate-200 bg-white px-1 py-1">
            <button
              className="rounded-md p-1 text-slate-500 hover:bg-slate-100"
              title="Mês anterior"
              type="button"
              onClick={() => shiftMonth(-1)}
            >
              <ChevronLeft size={18} />
            </button>
            <span className="min-w-36 text-center text-sm font-medium">
              {monthNames[month - 1]} {year}
            </span>
            <button
              className="rounded-md p-1 text-slate-500 hover:bg-slate-100"
              title="Próximo mês"
              type="button"
              onClick={() => shiftMonth(1)}
            >
              <ChevronRight size={18} />
            </button>
          </div>

          <Button variant="secondary" onClick={() => void loadData()}>
            <RefreshCcw size={16} />
            <span className="hidden sm:inline">Atualizar</span>
          </Button>
          <Button onClick={openNew}>
            <Plus size={16} />
            Novo lançamento
          </Button>
        </div>

        <nav className="mx-auto flex max-w-6xl gap-1 overflow-x-auto px-4">
          {tabs.map((item) => (
            <button
              key={item.id}
              className={`-mb-px border-b-2 px-3 py-2 text-sm font-medium transition ${
                tab === item.id
                  ? 'border-teal-700 text-teal-800'
                  : 'border-transparent text-slate-500 hover:text-slate-800'
              }`}
              type="button"
              onClick={() => setTab(item.id)}
            >
              {item.label}
            </button>
          ))}
        </nav>
      </header>

      <main className="mx-auto max-w-6xl space-y-4 px-4 py-5">
        {error && (
          <p className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">
            {error}
          </p>
        )}

        {isLoading ? (
          <div className="flex h-64 items-center justify-center">
            <Loader2 className="animate-spin text-slate-400" />
          </div>
        ) : (
          <>
            {tab === 'overview' && <Overview forecast={forecast} summary={summary} />}

            {tab === 'transactions' && (
              <TransactionList
                accounts={accounts}
                categories={categories}
                filters={filters}
                transactions={transactions}
                onDelete={deleteTransaction}
                onEdit={openEdit}
                onFiltersChange={setFilters}
                onTogglePaid={togglePaid}
              />
            )}

            {tab === 'import' && (
              <ImportPanel
                accounts={accounts}
                categories={categories}
                history={importHistory}
                onImported={loadData}
              />
            )}

            {tab === 'settings' && (
              <Settings
                accounts={accounts}
                categories={categories}
                keywordRules={keywordRules}
                recurringRules={recurringRules}
                onChanged={loadData}
              />
            )}
          </>
        )}
      </main>

      {dialogDraft && (
        <TransactionDialog
          accounts={accounts}
          categories={categories}
          initial={dialogDraft}
          isEditing={Boolean(editingId)}
          isSaving={isSaving}
          onClose={() => {
            setDialogDraft(null)
            setEditingId(null)
          }}
          onSubmit={saveTransaction}
        />
      )}
    </div>
  )
}

import { lazy, Suspense } from 'react'
import { ArrowDownCircle, ArrowUpCircle, CalendarClock, Wallet } from 'lucide-react'
import type { ForecastMonth, MonthlySummary } from '../api'
import { money, monthNames } from '../lib/format'
import { Card, Empty } from './ui'

const Charts = lazy(() => import('./Charts'))

export default function Overview({
  forecast,
  summary,
}: {
  forecast: ForecastMonth[]
  summary: MonthlySummary | null
}) {
  const cards = [
    { label: 'Receitas', value: summary?.totalIncome ?? 0, icon: ArrowUpCircle, tone: 'text-emerald-600' },
    { label: 'Gastos', value: summary?.totalExpense ?? 0, icon: ArrowDownCircle, tone: 'text-red-600' },
    { label: 'Saldo', value: summary?.balance ?? 0, icon: Wallet, tone: 'text-slate-900' },
    { label: 'A pagar', value: summary?.unpaidExpenses ?? 0, icon: CalendarClock, tone: 'text-amber-600' },
  ]

  return (
    <div className="space-y-4">
      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        {cards.map((card) => {
          const Icon = card.icon
          return (
            <div key={card.label} className="rounded-xl border border-slate-200 bg-white p-4 shadow-sm">
              <div className="flex items-center justify-between">
                <p className="text-sm font-medium text-slate-500">{card.label}</p>
                <Icon className={card.tone} size={18} />
              </div>
              <p className="mt-2 text-2xl font-semibold tabular-nums text-slate-900">
                {money(card.value)}
              </p>
            </div>
          )
        })}
      </div>

      <Suspense fallback={<div className="h-72 rounded-xl border border-slate-200 bg-white" />}>
        <Charts summary={summary} />
      </Suspense>

      <Card title="Próximos meses">
        {forecast.length === 0 ? (
          <Empty>Sem projeção disponível.</Empty>
        ) : (
          <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-3">
            {forecast.map((item) => (
              <div key={`${item.year}-${item.month}`} className="rounded-lg border border-slate-200 p-3">
                <p className="text-sm font-medium text-slate-500">
                  {monthNames[item.month - 1]} {item.year}
                </p>
                <p
                  className={`mt-1 text-xl font-semibold tabular-nums ${
                    item.balance >= 0 ? 'text-emerald-700' : 'text-red-700'
                  }`}
                >
                  {money(item.balance)}
                </p>
                <div className="mt-2 space-y-0.5 text-xs text-slate-500">
                  <p>Receitas: {money(item.income)}</p>
                  <p>Gastos: {money(item.expense)}</p>
                  <p>Recorrentes previstos: {money(item.projectedRecurringExpenses)}</p>
                </div>
              </div>
            ))}
          </div>
        )}
      </Card>
    </div>
  )
}

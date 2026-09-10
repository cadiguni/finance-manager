import {
  Bar,
  BarChart,
  CartesianGrid,
  Cell,
  Pie,
  PieChart,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from 'recharts'
import type { MonthlySummary } from '../api'
import { money } from '../lib/format'
import { Card, Empty } from './ui'

const colors = ['#0f766e', '#2563eb', '#7c3aed', '#db2777', '#ea580c', '#65a30d']

export default function Charts({ summary }: { summary: MonthlySummary | null }) {
  const cashFlow = [
    { name: 'Receitas', total: summary?.totalIncome ?? 0 },
    { name: 'Gastos', total: summary?.totalExpense ?? 0 },
  ]
  const categoryData = summary?.expensesByCategory ?? []
  const hasCashFlow = cashFlow.some((entry) => entry.total > 0)

  return (
    <div className="grid gap-4 xl:grid-cols-2">
      <Card title="Receitas x gastos">
        <div className="h-64">
          {hasCashFlow ? (
            <ResponsiveContainer width="100%" height="100%">
              <BarChart data={cashFlow}>
                <CartesianGrid stroke="#e2e8f0" strokeDasharray="3 3" vertical={false} />
                <XAxis dataKey="name" tickLine={false} />
                <YAxis tickFormatter={(value) => money(Number(value))} width={90} />
                <Tooltip formatter={(value) => money(Number(value))} />
                <Bar dataKey="total" radius={[6, 6, 0, 0]}>
                  {cashFlow.map((entry) => (
                    <Cell key={entry.name} fill={entry.name === 'Receitas' ? '#047857' : '#b91c1c'} />
                  ))}
                </Bar>
              </BarChart>
            </ResponsiveContainer>
          ) : (
            <Empty>Sem movimentação no mês.</Empty>
          )}
        </div>
      </Card>

      <Card title="Gastos por categoria">
        <div className="h-64">
          {categoryData.length === 0 ? (
            <Empty>Sem gastos no mês.</Empty>
          ) : (
            <ResponsiveContainer width="100%" height="100%">
              <PieChart>
                <Pie data={categoryData} dataKey="total" nameKey="categoryName" outerRadius={90}>
                  {categoryData.map((entry, index) => (
                    <Cell key={entry.categoryId} fill={colors[index % colors.length]} />
                  ))}
                </Pie>
                <Tooltip formatter={(value) => money(Number(value))} />
              </PieChart>
            </ResponsiveContainer>
          )}
        </div>
      </Card>
    </div>
  )
}

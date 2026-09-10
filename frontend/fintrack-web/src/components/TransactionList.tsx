import { Check, Pencil, Trash2, Undo2 } from 'lucide-react'
import type { Account, Category, Transaction } from '../api'
import { formatDate, money } from '../lib/format'
import type { ListFilters } from '../lib/transactions'
import { Card, Empty, IconButton, Select } from './ui'

export default function TransactionList({
  accounts,
  categories,
  filters,
  onDelete,
  onEdit,
  onFiltersChange,
  onTogglePaid,
  transactions,
}: {
  accounts: Account[]
  categories: Category[]
  filters: ListFilters
  onDelete: (transaction: Transaction) => void
  onEdit: (transaction: Transaction) => void
  onFiltersChange: (filters: ListFilters) => void
  onTogglePaid: (transaction: Transaction) => void
  transactions: Transaction[]
}) {
  const accountName = new Map(accounts.map((account) => [account.id, account.name]))
  const categoryName = new Map(categories.map((category) => [category.id, category.name]))
  const total = transactions.reduce(
    (sum, transaction) => sum + (transaction.type === 'Income' ? transaction.amount : -transaction.amount),
    0,
  )

  return (
    <Card>
      <div className="grid gap-3 sm:grid-cols-2 xl:grid-cols-4">
        <Select
          label="Tipo"
          value={filters.type}
          onChange={(value) => onFiltersChange({ ...filters, type: value as ListFilters['type'] })}
        >
          <option value="">Todos</option>
          <option value="Expense">Gastos</option>
          <option value="Income">Receitas</option>
        </Select>
        <Select
          label="Situação"
          value={filters.isPaid}
          onChange={(value) => onFiltersChange({ ...filters, isPaid: value as ListFilters['isPaid'] })}
        >
          <option value="">Todas</option>
          <option value="true">Pagos</option>
          <option value="false">Pendentes</option>
        </Select>
        <Select
          label="Conta"
          value={filters.accountId}
          onChange={(value) => onFiltersChange({ ...filters, accountId: value })}
        >
          <option value="">Todas</option>
          {accounts.map((account) => (
            <option key={account.id} value={account.id}>
              {account.name}
            </option>
          ))}
        </Select>
        <Select
          label="Categoria"
          value={filters.categoryId}
          onChange={(value) => onFiltersChange({ ...filters, categoryId: value })}
        >
          <option value="">Todas</option>
          {categories.map((category) => (
            <option key={category.id} value={category.id}>
              {category.name}
            </option>
          ))}
        </Select>
      </div>

      <div className="-mx-4 mt-4 overflow-x-auto">
        {transactions.length === 0 ? (
          <Empty>Nenhum lançamento no período.</Empty>
        ) : (
          <table className="min-w-full text-sm">
            <thead className="border-y border-slate-100 bg-slate-50 text-left text-xs uppercase tracking-wide text-slate-500">
              <tr>
                <th className="px-4 py-2 font-medium">Data</th>
                <th className="px-4 py-2 font-medium">Descrição</th>
                <th className="px-4 py-2 font-medium">Categoria</th>
                <th className="px-4 py-2 font-medium">Conta</th>
                <th className="px-4 py-2 text-right font-medium">Valor</th>
                <th className="px-4 py-2 text-right font-medium">Ações</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {transactions.map((transaction) => (
                <tr key={transaction.id} className="hover:bg-slate-50/60">
                  <td className="whitespace-nowrap px-4 py-2.5 text-slate-500">
                    {formatDate(transaction.date)}
                  </td>
                  <td className="px-4 py-2.5">
                    <span className="font-medium text-slate-800">{transaction.description}</span>
                    {!transaction.isPaid && (
                      <span className="ml-2 rounded-full bg-amber-50 px-2 py-0.5 text-xs font-medium text-amber-700">
                        pendente
                      </span>
                    )}
                  </td>
                  <td className="px-4 py-2.5 text-slate-600">
                    {categoryName.get(transaction.categoryId) ?? '-'}
                  </td>
                  <td className="px-4 py-2.5 text-slate-600">
                    {accountName.get(transaction.accountId) ?? '-'}
                  </td>
                  <td
                    className={`whitespace-nowrap px-4 py-2.5 text-right font-semibold tabular-nums ${
                      transaction.type === 'Income' ? 'text-emerald-700' : 'text-slate-800'
                    }`}
                  >
                    {transaction.type === 'Income' ? '+' : '-'} {money(transaction.amount)}
                  </td>
                  <td className="whitespace-nowrap px-4 py-2.5 text-right">
                    <IconButton
                      title={transaction.isPaid ? 'Marcar como pendente' : 'Marcar como pago'}
                      onClick={() => onTogglePaid(transaction)}
                    >
                      {transaction.isPaid ? <Undo2 size={16} /> : <Check size={16} />}
                    </IconButton>
                    <IconButton title="Editar" onClick={() => onEdit(transaction)}>
                      <Pencil size={16} />
                    </IconButton>
                    <IconButton danger title="Excluir" onClick={() => onDelete(transaction)}>
                      <Trash2 size={16} />
                    </IconButton>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        )}
      </div>

      {transactions.length > 0 && (
        <p className="mt-3 text-right text-sm text-slate-600">
          {transactions.length} lançamento(s) · saldo do filtro{' '}
          <span className={`font-semibold tabular-nums ${total >= 0 ? 'text-emerald-700' : 'text-red-700'}`}>
            {money(total)}
          </span>
        </p>
      )}
    </Card>
  )
}

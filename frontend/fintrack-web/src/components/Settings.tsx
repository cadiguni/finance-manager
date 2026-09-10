import { useState } from 'react'
import { Pencil, Plus, Trash2, X } from 'lucide-react'
import {
  api,
  type Account,
  type AccountType,
  type Category,
  type CategoryKeywordRule,
  type CategoryType,
  type RecurringFrequency,
  type RecurringRule,
  type TransactionType,
} from '../api'
import { money, parseMoney, today } from '../lib/format'
import { Button, Card, Checkbox, Empty, IconButton, Input, MoneyInput, Select } from './ui'

const accountTypeLabels: Record<AccountType, string> = {
  BankAccount: 'Conta bancária',
  CreditCard: 'Cartão de crédito',
  Cash: 'Dinheiro',
  Investment: 'Investimento',
}

const categoryTypeLabels: Record<CategoryType, string> = {
  Expense: 'Gasto',
  Income: 'Receita',
  Both: 'Ambos',
}

const frequencyLabels: Record<RecurringFrequency, string> = {
  Monthly: 'Mensal',
  Weekly: 'Semanal',
  Yearly: 'Anual',
}

export default function Settings({
  accounts,
  categories,
  keywordRules,
  onChanged,
  recurringRules,
}: {
  accounts: Account[]
  categories: Category[]
  keywordRules: CategoryKeywordRule[]
  onChanged: () => Promise<void>
  recurringRules: RecurringRule[]
}) {
  const [error, setError] = useState<string | null>(null)

  async function run(action: () => Promise<unknown>) {
    setError(null)

    try {
      await action()
      await onChanged()
      return true
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Não foi possível salvar.')
      return false
    }
  }

  return (
    <div className="space-y-4">
      {error && (
        <p className="rounded-lg border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-700">{error}</p>
      )}

      <div className="grid gap-4 xl:grid-cols-2">
        <AccountsSection accounts={accounts} run={run} />
        <CategoriesSection categories={categories} run={run} />
      </div>

      <RecurringSection accounts={accounts} categories={categories} rules={recurringRules} run={run} />
      <InstallmentSection accounts={accounts} categories={categories} run={run} />
      <KeywordSection categories={categories} rules={keywordRules} run={run} />
    </div>
  )
}

type Run = (action: () => Promise<unknown>) => Promise<boolean>

function AccountsSection({ accounts, run }: { accounts: Account[]; run: Run }) {
  const [editingId, setEditingId] = useState<string | null>(null)
  const [name, setName] = useState('')
  const [type, setType] = useState<AccountType>('BankAccount')
  const [balance, setBalance] = useState('')
  const [saving, setSaving] = useState(false)

  function clear() {
    setEditingId(null)
    setName('')
    setType('BankAccount')
    setBalance('')
  }

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const initialBalance = balance.trim() ? parseMoney(balance) : 0
    const payload = { name, type, initialBalance: Number.isFinite(initialBalance) ? initialBalance : 0 }

    setSaving(true)
    const ok = await run(() =>
      editingId ? api.updateAccount(editingId, payload) : api.createAccount(payload),
    )
    setSaving(false)

    if (ok) {
      clear()
    }
  }

  return (
    <Card title="Contas e cartões">
      <ul className="mb-4 divide-y divide-slate-100 text-sm">
        {accounts.length === 0 && <Empty>Nenhuma conta cadastrada.</Empty>}
        {accounts.map((account) => (
          <li key={account.id} className="flex items-center justify-between gap-2 py-2">
            <div>
              <p className="font-medium text-slate-800">{account.name}</p>
              <p className="text-xs text-slate-500">
                {accountTypeLabels[account.type]} · saldo inicial {money(account.initialBalance)}
              </p>
            </div>
            <div className="flex shrink-0">
              <IconButton
                title="Editar"
                onClick={() => {
                  setEditingId(account.id)
                  setName(account.name)
                  setType(account.type)
                  setBalance(String(account.initialBalance).replace('.', ','))
                }}
              >
                <Pencil size={16} />
              </IconButton>
              <IconButton
                danger
                title="Excluir"
                onClick={() => {
                  if (window.confirm(`Excluir a conta "${account.name}"?`)) {
                    void run(() => api.deleteAccount(account.id))
                  }
                }}
              >
                <Trash2 size={16} />
              </IconButton>
            </div>
          </li>
        ))}
      </ul>

      <form className="space-y-3 border-t border-slate-100 pt-4" onSubmit={submit}>
        <Input label="Nome" placeholder="Nubank, Carteira..." required value={name} onChange={setName} />
        <div className="grid gap-3 sm:grid-cols-2">
          <Select label="Tipo" value={type} onChange={(value) => setType(value as AccountType)}>
            {(Object.keys(accountTypeLabels) as AccountType[]).map((value) => (
              <option key={value} value={value}>
                {accountTypeLabels[value]}
              </option>
            ))}
          </Select>
          <MoneyInput label="Saldo inicial" value={balance} onChange={setBalance} />
        </div>
        <div className="flex gap-2">
          <Button loading={saving} type="submit">
            {editingId ? 'Salvar conta' : 'Adicionar conta'}
          </Button>
          {editingId && (
            <Button variant="secondary" onClick={clear}>
              <X size={16} />
              Cancelar
            </Button>
          )}
        </div>
      </form>
    </Card>
  )
}

function CategoriesSection({ categories, run }: { categories: Category[]; run: Run }) {
  const [editingId, setEditingId] = useState<string | null>(null)
  const [name, setName] = useState('')
  const [type, setType] = useState<CategoryType>('Expense')
  const [saving, setSaving] = useState(false)

  function clear() {
    setEditingId(null)
    setName('')
    setType('Expense')
  }

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const payload = { name, type, parentCategoryId: null }

    setSaving(true)
    const ok = await run(() =>
      editingId ? api.updateCategory(editingId, payload) : api.createCategory(payload),
    )
    setSaving(false)

    if (ok) {
      clear()
    }
  }

  return (
    <Card title="Categorias">
      <ul className="mb-4 divide-y divide-slate-100 text-sm">
        {categories.length === 0 && <Empty>Nenhuma categoria cadastrada.</Empty>}
        {categories.map((category) => (
          <li key={category.id} className="flex items-center justify-between gap-2 py-2">
            <div>
              <p className="font-medium text-slate-800">{category.name}</p>
              <p className="text-xs text-slate-500">{categoryTypeLabels[category.type]}</p>
            </div>
            <div className="flex shrink-0">
              <IconButton
                title="Editar"
                onClick={() => {
                  setEditingId(category.id)
                  setName(category.name)
                  setType(category.type)
                }}
              >
                <Pencil size={16} />
              </IconButton>
              <IconButton
                danger
                title="Excluir"
                onClick={() => {
                  if (window.confirm(`Excluir a categoria "${category.name}"?`)) {
                    void run(() => api.deleteCategory(category.id))
                  }
                }}
              >
                <Trash2 size={16} />
              </IconButton>
            </div>
          </li>
        ))}
      </ul>

      <form className="space-y-3 border-t border-slate-100 pt-4" onSubmit={submit}>
        <Input
          label="Nome"
          placeholder="Carro, assinaturas, mercado..."
          required
          value={name}
          onChange={setName}
        />
        <Select label="Tipo" value={type} onChange={(value) => setType(value as CategoryType)}>
          {(Object.keys(categoryTypeLabels) as CategoryType[]).map((value) => (
            <option key={value} value={value}>
              {categoryTypeLabels[value]}
            </option>
          ))}
        </Select>
        <div className="flex gap-2">
          <Button loading={saving} type="submit">
            {editingId ? 'Salvar categoria' : 'Adicionar categoria'}
          </Button>
          {editingId && (
            <Button variant="secondary" onClick={clear}>
              <X size={16} />
              Cancelar
            </Button>
          )}
        </div>
      </form>
    </Card>
  )
}

function RecurringSection({
  accounts,
  categories,
  rules,
  run,
}: {
  accounts: Account[]
  categories: Category[]
  rules: RecurringRule[]
  run: Run
}) {
  const [accountId, setAccountId] = useState('')
  const [categoryId, setCategoryId] = useState('')
  const [description, setDescription] = useState('')
  const [amount, setAmount] = useState('')
  const [frequency, setFrequency] = useState<RecurringFrequency>('Monthly')
  const [dayOfMonth, setDayOfMonth] = useState(String(new Date().getDate()))
  const [saving, setSaving] = useState(false)
  const [generating, setGenerating] = useState(false)

  const expenseCategories = categories.filter(
    (category) => category.type === 'Expense' || category.type === 'Both',
  )

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const value = parseMoney(amount)
    if (!Number.isFinite(value) || value <= 0) {
      return
    }

    setSaving(true)
    const ok = await run(() =>
      api.createRecurringRule({
        accountId,
        categoryId,
        description,
        amount: value,
        frequency,
        dayOfMonth: Number(dayOfMonth) || 1,
        startDate: today,
        endDate: null,
      }),
    )
    setSaving(false)

    if (ok) {
      setDescription('')
      setAmount('')
    }
  }

  async function generate() {
    const now = new Date()
    const through = new Date(now.getFullYear(), now.getMonth() + 3, 0)
    setGenerating(true)
    await run(async () => {
      const result = await api.generateRecurringTransactions(
        `${through.getFullYear()}-${String(through.getMonth() + 1).padStart(2, '0')}-${String(
          through.getDate(),
        ).padStart(2, '0')}`,
      )
      window.alert(`${result.createdTransactions} lançamento(s) gerado(s).`)
    })
    setGenerating(false)
  }

  return (
    <Card
      title="Assinaturas e contas fixas"
      action={
        rules.length > 0 ? (
          <Button loading={generating} variant="secondary" onClick={generate}>
            Gerar próximos 3 meses
          </Button>
        ) : undefined
      }
    >
      <ul className="mb-4 divide-y divide-slate-100 text-sm">
        {rules.length === 0 && <Empty>Nenhuma assinatura cadastrada.</Empty>}
        {rules.map((rule) => (
          <li key={rule.id} className="flex items-center justify-between gap-2 py-2">
            <div>
              <p className="font-medium text-slate-800">{rule.description}</p>
              <p className="text-xs text-slate-500">
                {frequencyLabels[rule.frequency]} · dia {rule.dayOfMonth}
              </p>
            </div>
            <span className="shrink-0 font-semibold tabular-nums text-slate-800">{money(rule.amount)}</span>
          </li>
        ))}
      </ul>

      <form className="grid gap-3 border-t border-slate-100 pt-4 sm:grid-cols-2" onSubmit={submit}>
        <Input
          label="Descrição"
          placeholder="Spotify, aluguel, seguro do carro..."
          required
          value={description}
          onChange={setDescription}
        />
        <MoneyInput label="Valor" required value={amount} onChange={setAmount} />
        <Select label="Conta" required value={accountId} onChange={setAccountId}>
          <option value="">Selecione</option>
          {accounts.map((account) => (
            <option key={account.id} value={account.id}>
              {account.name}
            </option>
          ))}
        </Select>
        <Select label="Categoria" required value={categoryId} onChange={setCategoryId}>
          <option value="">Selecione</option>
          {expenseCategories.map((category) => (
            <option key={category.id} value={category.id}>
              {category.name}
            </option>
          ))}
        </Select>
        <Select
          label="Frequência"
          value={frequency}
          onChange={(value) => setFrequency(value as RecurringFrequency)}
        >
          {(Object.keys(frequencyLabels) as RecurringFrequency[]).map((value) => (
            <option key={value} value={value}>
              {frequencyLabels[value]}
            </option>
          ))}
        </Select>
        <Input
          label="Dia do mês"
          max="31"
          min="1"
          type="number"
          value={dayOfMonth}
          onChange={setDayOfMonth}
        />
        <div className="sm:col-span-2">
          <Button loading={saving} type="submit">
            <Plus size={16} />
            Adicionar assinatura
          </Button>
        </div>
      </form>
    </Card>
  )
}

function InstallmentSection({
  accounts,
  categories,
  run,
}: {
  accounts: Account[]
  categories: Category[]
  run: Run
}) {
  const [accountId, setAccountId] = useState('')
  const [categoryId, setCategoryId] = useState('')
  const [description, setDescription] = useState('')
  const [totalAmount, setTotalAmount] = useState('')
  const [installments, setInstallments] = useState('2')
  const [saving, setSaving] = useState(false)

  const expenseCategories = categories.filter(
    (category) => category.type === 'Expense' || category.type === 'Both',
  )

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault()
    const value = parseMoney(totalAmount)
    if (!Number.isFinite(value) || value <= 0) {
      return
    }

    setSaving(true)
    const ok = await run(() =>
      api.createInstallmentPurchase({
        accountId,
        categoryId,
        description,
        totalAmount: value,
        totalInstallments: Number(installments) || 2,
        startDate: today,
        dueDay: null,
      }),
    )
    setSaving(false)

    if (ok) {
      setDescription('')
      setTotalAmount('')
    }
  }

  return (
    <Card title="Compra parcelada">
      <p className="mb-4 text-sm text-slate-500">
        Gera um lançamento por parcela, já dividido no valor total.
      </p>
      <form className="grid gap-3 sm:grid-cols-2" onSubmit={submit}>
        <Input
          label="Descrição"
          placeholder="Pneus do carro"
          required
          value={description}
          onChange={setDescription}
        />
        <MoneyInput label="Valor total" required value={totalAmount} onChange={setTotalAmount} />
        <Select label="Conta" required value={accountId} onChange={setAccountId}>
          <option value="">Selecione</option>
          {accounts.map((account) => (
            <option key={account.id} value={account.id}>
              {account.name}
            </option>
          ))}
        </Select>
        <Select label="Categoria" required value={categoryId} onChange={setCategoryId}>
          <option value="">Selecione</option>
          {expenseCategories.map((category) => (
            <option key={category.id} value={category.id}>
              {category.name}
            </option>
          ))}
        </Select>
        <Input
          label="Parcelas"
          max="60"
          min="2"
          required
          type="number"
          value={installments}
          onChange={setInstallments}
        />
        <div className="flex items-end pb-1">
          <Button loading={saving} type="submit">
            <Plus size={16} />
            Gerar parcelas
          </Button>
        </div>
      </form>
    </Card>
  )
}

function KeywordSection({
  categories,
  rules,
  run,
}: {
  categories: Category[]
  rules: CategoryKeywordRule[]
  run: Run
}) {
  const [keyword, setKeyword] = useState('')
  const [categoryId, setCategoryId] = useState('')
  const [transactionType, setTransactionType] = useState<TransactionType | ''>('Expense')
  const [isActive, setIsActive] = useState(true)
  const [saving, setSaving] = useState(false)

  async function submit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault()

    setSaving(true)
    const ok = await run(() =>
      api.createCategoryKeywordRule({
        keyword: keyword.trim(),
        categoryId,
        transactionType: transactionType || null,
        priority: 0,
        isActive,
      }),
    )
    setSaving(false)

    if (ok) {
      setKeyword('')
    }
  }

  return (
    <Card title="Categorização automática">
      <p className="mb-4 text-sm text-slate-500">
        Ao importar, uma descrição que contenha a palavra recebe a categoria automaticamente.
      </p>

      <ul className="mb-4 flex flex-wrap gap-2">
        {rules.length === 0 && <Empty>Nenhuma regra cadastrada.</Empty>}
        {rules.map((rule) => (
          <li
            key={rule.id}
            className="flex items-center gap-1.5 rounded-full border border-slate-200 bg-slate-50 py-1 pl-3 pr-1 text-sm"
          >
            <span className="font-medium text-slate-700">{rule.keyword}</span>
            <span className="text-slate-400">→</span>
            <span className="text-slate-600">{rule.categoryName || 'categoria removida'}</span>
            <IconButton
              danger
              title="Excluir regra"
              onClick={() => void run(() => api.deleteCategoryKeywordRule(rule.id))}
            >
              <Trash2 size={14} />
            </IconButton>
          </li>
        ))}
      </ul>

      <form className="grid gap-3 border-t border-slate-100 pt-4 sm:grid-cols-2" onSubmit={submit}>
        <Input
          label="Palavra-chave"
          placeholder="uber, ifood, posto..."
          required
          value={keyword}
          onChange={setKeyword}
        />
        <Select label="Categoria" required value={categoryId} onChange={setCategoryId}>
          <option value="">Selecione</option>
          {categories.map((category) => (
            <option key={category.id} value={category.id}>
              {category.name}
            </option>
          ))}
        </Select>
        <Select
          label="Aplicar em"
          value={transactionType}
          onChange={(value) => setTransactionType(value as TransactionType | '')}
        >
          <option value="Expense">Gastos</option>
          <option value="Income">Receitas</option>
          <option value="">Ambos</option>
        </Select>
        <div className="flex items-end gap-3 pb-1">
          <Checkbox checked={isActive} label="Ativa" onChange={setIsActive} />
          <Button loading={saving} type="submit">
            <Plus size={16} />
            Adicionar regra
          </Button>
        </div>
      </form>
    </Card>
  )
}

import { useMemo, useState } from 'react'
import type { Account, Category, CreateTransactionRequest } from '../api'
import { parseMoney } from '../lib/format'
import type { TransactionDraft } from '../lib/transactions'
import { Button, Checkbox, Input, Modal, MoneyInput, Select } from './ui'

export default function TransactionDialog({
  accounts,
  categories,
  initial,
  isEditing,
  isSaving,
  onClose,
  onSubmit,
}: {
  accounts: Account[]
  categories: Category[]
  initial: TransactionDraft
  isEditing: boolean
  isSaving: boolean
  onClose: () => void
  onSubmit: (payload: CreateTransactionRequest) => void
}) {
  const [draft, setDraft] = useState(initial)
  const [formError, setFormError] = useState<string | null>(null)

  const availableCategories = useMemo(
    () => categories.filter((category) => category.type === 'Both' || category.type === draft.type),
    [categories, draft.type],
  )

  function update(changes: Partial<TransactionDraft>) {
    setDraft((current) => ({ ...current, ...changes }))
  }

  function handleSubmit(event: React.FormEvent<HTMLFormElement>) {
    event.preventDefault()

    const amount = parseMoney(draft.amount)
    if (!Number.isFinite(amount) || amount <= 0) {
      setFormError('Informe um valor maior que zero. Ex.: 149,90')
      return
    }

    setFormError(null)
    onSubmit({
      accountId: draft.accountId,
      categoryId: draft.categoryId,
      description: draft.description.trim(),
      amount,
      type: draft.type,
      date: draft.date,
      dueDate: draft.dueDate || null,
      isPaid: draft.isPaid,
      paymentDate: draft.isPaid ? draft.paymentDate || draft.date : null,
    })
  }

  const missingBaseData = accounts.length === 0 || availableCategories.length === 0

  return (
    <Modal title={isEditing ? 'Editar lançamento' : 'Novo lançamento'} onClose={onClose}>
      <form className="space-y-4" onSubmit={handleSubmit}>
        <div className="grid grid-cols-2 gap-2">
          {(['Expense', 'Income'] as const).map((type) => (
            <button
              key={type}
              className={`rounded-lg border px-3 py-2 text-sm font-medium transition ${
                draft.type === type
                  ? type === 'Expense'
                    ? 'border-red-300 bg-red-50 text-red-700'
                    : 'border-emerald-300 bg-emerald-50 text-emerald-700'
                  : 'border-slate-200 bg-white text-slate-600 hover:bg-slate-50'
              }`}
              type="button"
              onClick={() => update({ type, categoryId: '' })}
            >
              {type === 'Expense' ? 'Gasto' : 'Receita'}
            </button>
          ))}
        </div>

        <Input
          label="Descrição"
          placeholder="Netflix, gasolina, mercado..."
          required
          value={draft.description}
          onChange={(value) => update({ description: value })}
        />

        <div className="grid gap-3 sm:grid-cols-2">
          <MoneyInput
            label="Valor"
            required
            value={draft.amount}
            onChange={(value) => update({ amount: value })}
          />
          <Input
            label="Data"
            required
            type="date"
            value={draft.date}
            onChange={(value) => update({ date: value })}
          />
        </div>

        <div className="grid gap-3 sm:grid-cols-2">
          <Select
            label="Conta"
            required
            value={draft.accountId}
            onChange={(value) => update({ accountId: value })}
          >
            <option value="">Selecione</option>
            {accounts.map((account) => (
              <option key={account.id} value={account.id}>
                {account.name}
              </option>
            ))}
          </Select>
          <Select
            label="Categoria"
            required
            value={draft.categoryId}
            onChange={(value) => update({ categoryId: value })}
          >
            <option value="">Selecione</option>
            {availableCategories.map((category) => (
              <option key={category.id} value={category.id}>
                {category.name}
              </option>
            ))}
          </Select>
        </div>

        <div className="grid gap-3 sm:grid-cols-2">
          <Input
            hint="Opcional"
            label="Vencimento"
            type="date"
            value={draft.dueDate}
            onChange={(value) => update({ dueDate: value })}
          />
          {draft.isPaid && (
            <Input
              label="Data de pagamento"
              type="date"
              value={draft.paymentDate || draft.date}
              onChange={(value) => update({ paymentDate: value })}
            />
          )}
        </div>

        <Checkbox
          checked={draft.isPaid}
          label="Já foi pago"
          onChange={(checked) => update({ isPaid: checked, paymentDate: checked ? draft.date : '' })}
        />

        {formError && (
          <p className="rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700">{formError}</p>
        )}

        {missingBaseData && (
          <p className="rounded-lg bg-amber-50 px-3 py-2 text-sm text-amber-800">
            Cadastre uma conta e uma categoria de {draft.type === 'Expense' ? 'despesa' : 'receita'} na
            aba Cadastros antes de lançar.
          </p>
        )}

        <div className="flex justify-end gap-2 pt-2">
          <Button variant="secondary" onClick={onClose}>
            Cancelar
          </Button>
          <Button disabled={missingBaseData} loading={isSaving} type="submit">
            {isEditing ? 'Salvar' : 'Adicionar'}
          </Button>
        </div>
      </form>
    </Modal>
  )
}

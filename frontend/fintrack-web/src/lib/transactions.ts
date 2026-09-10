import type { Transaction, TransactionType } from '../api'
import { today } from './format'

/** Form state for the transaction dialog. Amount stays as text so the user can type "12,50". */
export type TransactionDraft = {
  accountId: string
  categoryId: string
  description: string
  amount: string
  type: TransactionType
  date: string
  dueDate: string
  isPaid: boolean
  paymentDate: string
}

export function emptyDraft(accountId = ''): TransactionDraft {
  return {
    accountId,
    categoryId: '',
    description: '',
    amount: '',
    type: 'Expense',
    date: today,
    dueDate: '',
    isPaid: false,
    paymentDate: '',
  }
}

export function draftFromTransaction(transaction: Transaction): TransactionDraft {
  return {
    accountId: transaction.accountId,
    categoryId: transaction.categoryId,
    description: transaction.description,
    amount: String(transaction.amount).replace('.', ','),
    type: transaction.type,
    date: transaction.date.slice(0, 10),
    dueDate: transaction.dueDate?.slice(0, 10) ?? '',
    isPaid: transaction.isPaid,
    paymentDate: transaction.paymentDate?.slice(0, 10) ?? '',
  }
}

export type ListFilters = {
  type: TransactionType | ''
  isPaid: '' | 'true' | 'false'
  accountId: string
  categoryId: string
}

export const emptyFilters: ListFilters = {
  type: '',
  isPaid: '',
  accountId: '',
  categoryId: '',
}

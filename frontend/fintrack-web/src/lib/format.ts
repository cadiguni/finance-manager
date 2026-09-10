const currencyFormat = new Intl.NumberFormat('pt-BR', {
  style: 'currency',
  currency: 'BRL',
})

export function money(value: number | null | undefined) {
  return currencyFormat.format(value ?? 0)
}

/**
 * Local ISO date. `toISOString()` converts to UTC first, which rolls the day over
 * at night in Brazil and would default new transactions to tomorrow.
 */
export function toIsoDate(date: Date) {
  const month = String(date.getMonth() + 1).padStart(2, '0')
  const day = String(date.getDate()).padStart(2, '0')
  return `${date.getFullYear()}-${month}-${day}`
}

export const today = toIsoDate(new Date())

/** '2026-06-01' -> '01/06/2026'. Returns the input untouched when it is not a date. */
export function formatDate(value: string | null) {
  if (!value) {
    return '-'
  }

  const [year, month, day] = value.slice(0, 10).split('-')
  return day && month && year ? `${day}/${month}/${year}` : value
}

/**
 * Reads a typed amount. Accepts '1.234,56', '1234.56', 'R$ 89,90'.
 * Returns NaN when the text has no number, so callers can reject it.
 */
export function parseMoney(text: string) {
  // \s already covers the non-breaking spaces that show up in pasted values.
  const cleaned = text.replace(/[R$\s]/gi, '')
  if (!cleaned) {
    return Number.NaN
  }

  const lastComma = cleaned.lastIndexOf(',')
  const lastDot = cleaned.lastIndexOf('.')
  const normalized =
    lastComma > lastDot
      ? cleaned.replace(/\./g, '').replace(',', '.')
      : cleaned.replace(/,/g, '')

  return Number(normalized)
}

export const monthNames = [
  'Janeiro',
  'Fevereiro',
  'Março',
  'Abril',
  'Maio',
  'Junho',
  'Julho',
  'Agosto',
  'Setembro',
  'Outubro',
  'Novembro',
  'Dezembro',
]

/** First and last day of the given month, as local ISO dates. */
export function monthRange(year: number, month: number) {
  return {
    startDate: toIsoDate(new Date(year, month - 1, 1)),
    endDate: toIsoDate(new Date(year, month, 0)),
  }
}

export function addMonths(year: number, month: number, delta: number) {
  const date = new Date(year, month - 1 + delta, 1)
  return { year: date.getFullYear(), month: date.getMonth() + 1 }
}

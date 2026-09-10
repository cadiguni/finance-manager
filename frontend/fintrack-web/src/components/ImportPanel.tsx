import { useState } from 'react'
import { CheckCircle2, Upload } from 'lucide-react'
import {
  api,
  type Account,
  type Category,
  type CsvImportPreview,
  type ImportAmountMode,
  type ImportBatch,
  type ImportCategorySource,
  type ImportDefaults,
} from '../api'
import { formatDate, money, today } from '../lib/format'
import { Button, Card, Checkbox, Empty, Input, Select, TextArea } from './ui'

type Mode = 'csv' | 'excel' | 'card'

const modeLabels: Record<Mode, string> = {
  csv: 'CSV / extrato',
  excel: 'Planilha Excel',
  card: 'Fatura do cartão',
}

const dateTimeFormat = new Intl.DateTimeFormat('pt-BR', {
  dateStyle: 'short',
  timeStyle: 'short',
})

/** Shown per row so it is obvious what was recognised and what just fell into the default. */
const categorySourceLabels: Record<ImportCategorySource, { text: string; className: string } | null> = {
  None: null,
  File: { text: 'do arquivo', className: 'bg-slate-100 text-slate-600' },
  Rule: { text: 'sua regra', className: 'bg-teal-50 text-teal-700' },
  Suggestion: { text: 'identificada', className: 'bg-emerald-50 text-emerald-700' },
  Default: { text: 'categoria padrão', className: 'bg-amber-50 text-amber-700' },
  Fallback: { text: 'sem identificar', className: 'bg-amber-50 text-amber-700' },
}

const amountModeLabels: Record<ImportAmountMode, string> = {
  CardStatement: 'Fatura de cartão (valor positivo = gasto)',
  BankStatement: 'Extrato bancário (valor negativo = gasto)',
  AllExpense: 'Tratar tudo como gasto',
  AllIncome: 'Tratar tudo como receita',
}

function readAsText(file: File) {
  return new Promise<string>((resolve, reject) => {
    const reader = new FileReader()
    reader.onload = () => resolve(String(reader.result ?? ''))
    reader.onerror = () => reject(reader.error)
    reader.readAsText(file)
  })
}

function readAsBase64(file: File) {
  return new Promise<string>((resolve, reject) => {
    const reader = new FileReader()
    reader.onload = () => {
      const result = String(reader.result ?? '')
      resolve(result.includes(',') ? result.split(',')[1] : result)
    }
    reader.onerror = () => reject(reader.error)
    reader.readAsDataURL(file)
  })
}

export default function ImportPanel({
  accounts,
  categories,
  history,
  onImported,
}: {
  accounts: Account[]
  categories: Category[]
  history: ImportBatch[]
  onImported: () => Promise<void>
}) {
  const [mode, setMode] = useState<Mode>('csv')
  const [fileName, setFileName] = useState('')
  const [text, setText] = useState('')
  const [base64, setBase64] = useState<string | null>(null)
  const [accountId, setAccountId] = useState('')
  const [categoryId, setCategoryId] = useState('')
  const [amountMode, setAmountMode] = useState<ImportAmountMode>('CardStatement')
  const [dueDate, setDueDate] = useState(today)
  const [isPaid, setIsPaid] = useState(false)
  const [preview, setPreview] = useState<CsvImportPreview | null>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)
  const [done, setDone] = useState<string | null>(null)

  const categoryName = new Map(categories.map((category) => [category.id, category.name]))
  const expenseCategories = categories.filter(
    (category) => category.type === 'Expense' || category.type === 'Both',
  )
  const hasContent = mode === 'excel' ? Boolean(base64) : Boolean(text.trim() || base64)
  const canPreview = hasContent && Boolean(accountId) && (mode !== 'card' || Boolean(dueDate))
  const previewExpenseTotal = (preview?.rows ?? [])
    .filter((row) => row.errors.length === 0 && row.type === 'Expense')
    .reduce((total, row) => total + (row.amount ?? 0), 0)
  const identifiedRows = (preview?.rows ?? []).filter(
    (row) => row.categorySource === 'Rule' || row.categorySource === 'Suggestion',
  ).length
  const unidentifiedRows = (preview?.rows ?? []).filter(
    (row) => row.categorySource === 'Default' || row.categorySource === 'Fallback',
  ).length

  function reset(nextMode: Mode) {
    setMode(nextMode)
    setFileName('')
    setText('')
    setBase64(null)
    setPreview(null)
    setError(null)
    setDone(null)
  }

  async function selectFile(file: File | null) {
    setPreview(null)
    setError(null)
    setDone(null)
    setText('')
    setBase64(null)

    if (!file) {
      setFileName('')
      return
    }

    setFileName(file.name)
    const isPdf = file.type === 'application/pdf' || file.name.toLowerCase().endsWith('.pdf')

    if (mode === 'excel' || isPdf) {
      setBase64(await readAsBase64(file))
      return
    }

    setText(await readAsText(file))
  }

  function defaults(): ImportDefaults {
    return {
      defaultAccountId: accountId || null,
      defaultCategoryId: categoryId || null,
      amountMode,
    }
  }

  function cardPayload() {
    return {
      fileName: fileName || 'fatura.txt',
      content: text,
      contentBase64: base64,
      accountId,
      dueDate,
      isPaid,
      paymentDate: isPaid ? dueDate : null,
      defaultCategoryId: categoryId || null,
    }
  }

  async function run<T>(action: () => Promise<T>, onSuccess: (result: T) => void) {
    setBusy(true)
    setError(null)
    setDone(null)

    try {
      onSuccess(await action())
    } catch (err) {
      setError(err instanceof Error ? err.message : 'Falha na importação.')
    } finally {
      setBusy(false)
    }
  }

  function handlePreview() {
    void run(
      () => {
        if (mode === 'csv') {
          return api.previewCsvImport(fileName || 'import.csv', text, defaults())
        }
        if (mode === 'excel') {
          return api.previewExcelImport(fileName || 'import.xlsx', base64 ?? '', defaults())
        }
        return api.previewCardStatementImport(cardPayload())
      },
      (result) => setPreview(result),
    )
  }

  function handleCommit() {
    void run(
      () => {
        if (mode === 'csv') {
          return api.commitCsvImport(fileName || 'import.csv', text, defaults())
        }
        if (mode === 'excel') {
          return api.commitExcelImport(fileName || 'import.xlsx', base64 ?? '', defaults())
        }
        return api.commitCardStatementImport(cardPayload())
      },
      async (batch) => {
        setDone(`${batch.successRows} lançamento(s) importado(s) de ${batch.fileName}.`)
        setPreview(null)
        setText('')
        setBase64(null)
        setFileName('')
        await onImported()
      },
    )
  }

  return (
    <div className="space-y-4">
      <Card title="Importar lançamentos">
        <div className="mb-4 inline-flex flex-wrap gap-1 rounded-lg border border-slate-200 bg-slate-50 p-1">
          {(Object.keys(modeLabels) as Mode[]).map((value) => (
            <button
              key={value}
              className={`rounded-md px-3 py-1.5 text-sm font-medium transition ${
                mode === value ? 'bg-white text-slate-900 shadow-sm' : 'text-slate-600 hover:text-slate-900'
              }`}
              type="button"
              onClick={() => reset(value)}
            >
              {modeLabels[value]}
            </button>
          ))}
        </div>

        <div className="space-y-4">
          <FilePicker
            accept={
              mode === 'excel'
                ? '.xlsx,application/vnd.openxmlformats-officedocument.spreadsheetml.sheet'
                : mode === 'card'
                  ? '.pdf,.txt,.csv,application/pdf,text/plain'
                  : '.csv,.txt,text/csv'
            }
            description={
              fileName
                ? `Selecionado: ${fileName}`
                : mode === 'excel'
                  ? 'Planilha .xlsx'
                  : mode === 'card'
                    ? 'Fatura .pdf ou arquivo de texto'
                    : 'Arquivo .csv com cabeçalho'
            }
            label={`Selecionar ${modeLabels[mode]}`}
            onChange={(file) => void selectFile(file)}
          />

          {mode !== 'excel' && (
            <TextArea
              label={mode === 'card' ? 'Ou cole as compras da fatura' : 'Ou cole o conteúdo do CSV'}
              placeholder={
                mode === 'card'
                  ? '01/06 Mercado Central R$ 120,50'
                  : 'data,descricao,valor\n01/06/2026,Mercado,120,50'
              }
              value={text}
              onChange={(value) => {
                setText(value)
                setBase64(null)
                setPreview(null)
              }}
            />
          )}

          <div className="grid gap-3 sm:grid-cols-2">
            <Select
              hint={mode === 'card' ? 'Cartão usado na fatura' : 'Usada nas linhas sem conta'}
              label="Conta"
              required
              value={accountId}
              onChange={setAccountId}
            >
              <option value="">Selecione</option>
              {accounts.map((account) => (
                <option key={account.id} value={account.id}>
                  {account.name}
                </option>
              ))}
            </Select>
            <Select
              hint="Último recurso: só entra no que não for identificado pelo nome"
              label="Categoria padrão"
              value={categoryId}
              onChange={setCategoryId}
            >
              <option value="">Deixar em "Outros"</option>
              {(mode === 'card' ? expenseCategories : categories).map((category) => (
                <option key={category.id} value={category.id}>
                  {category.name}
                </option>
              ))}
            </Select>
          </div>

          {mode === 'card' ? (
            <div className="grid gap-3 sm:grid-cols-2">
              <Input label="Vencimento da fatura" required type="date" value={dueDate} onChange={setDueDate} />
              <div className="flex items-end pb-2">
                <Checkbox checked={isPaid} label="Fatura já paga" onChange={setIsPaid} />
              </div>
            </div>
          ) : (
            <Select
              hint="Só é usado quando o arquivo não tem coluna de tipo"
              label="Como ler o valor"
              value={amountMode}
              onChange={(value) => setAmountMode(value as ImportAmountMode)}
            >
              {(Object.keys(amountModeLabels) as ImportAmountMode[]).map((value) => (
                <option key={value} value={value}>
                  {amountModeLabels[value]}
                </option>
              ))}
            </Select>
          )}

          {error && <p className="rounded-lg bg-red-50 px-3 py-2 text-sm text-red-700">{error}</p>}
          {done && (
            <p className="flex items-center gap-2 rounded-lg bg-emerald-50 px-3 py-2 text-sm text-emerald-700">
              <CheckCircle2 size={16} />
              {done}
            </p>
          )}

          <div className="flex flex-col gap-2 rounded-lg border border-slate-200 bg-slate-50 p-3 sm:flex-row">
            <Button disabled={!canPreview} loading={busy} variant="secondary" onClick={handlePreview}>
              1. Conferir arquivo
            </Button>
            <Button
              disabled={!preview || preview.validRows === 0}
              loading={busy}
              onClick={handleCommit}
            >
              <Upload size={16} />
              2. Importar {preview ? `${preview.validRows} linha(s)` : ''}
            </Button>
          </div>

          {!preview && (
            <p className="text-xs text-slate-500">
              A importação é liberada depois que você conferir o arquivo.
            </p>
          )}
        </div>
      </Card>

      {preview && (
        <Card title={`Conferência · ${preview.validRows} ok · ${preview.invalidRows} com problema`}>
          <div className="mb-3 grid gap-2 rounded-lg bg-slate-50 px-3 py-2 text-sm sm:grid-cols-3">
            <span>
              <strong>{preview.validRows}</strong> de {preview.totalRows} prontas
            </span>
            {preview.invalidRows > 0 && (
              <span className="text-red-700">
                <strong>{preview.invalidRows}</strong> com problema
              </span>
            )}
            <span className="font-semibold text-slate-900 sm:text-right">
              Gastos: {money(previewExpenseTotal)}
            </span>
          </div>

          {unidentifiedRows > 0 && (
            <p className="mb-3 rounded-lg bg-amber-50 px-3 py-2 text-sm text-amber-800">
              {identifiedRows > 0 && `${identifiedRows} categorizada(s) automaticamente. `}
              {unidentifiedRows} não foi possível identificar
              {categoryId ? ' e ficou na categoria padrão' : ' e ficou em "Outros"'}. Dá para corrigir
              depois na aba Lançamentos, ou criar uma regra em Cadastros para as próximas importações.
            </p>
          )}
          {preview.rows.length === 0 ? (
            <Empty>Nenhuma linha reconhecida no arquivo.</Empty>
          ) : (
            <div className="-mx-4 overflow-x-auto">
              <table className="min-w-full text-sm">
                <thead className="border-y border-slate-100 bg-slate-50 text-left text-xs uppercase text-slate-500">
                  <tr>
                    <th className="px-4 py-2 font-medium">Linha</th>
                    <th className="px-4 py-2 font-medium">Descrição</th>
                    <th className="px-4 py-2 font-medium">Data</th>
                    <th className="px-4 py-2 text-right font-medium">Valor</th>
                    <th className="px-4 py-2 font-medium">Categoria</th>
                    <th className="px-4 py-2 font-medium">Situação</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-slate-100">
                  {preview.rows.map((row) => (
                    <tr key={row.rowNumber} className={row.errors.length > 0 ? 'bg-red-50/50' : undefined}>
                      <td className="px-4 py-2 text-slate-500">{row.rowNumber}</td>
                      <td className="px-4 py-2 font-medium text-slate-800">{row.description}</td>
                      <td className="whitespace-nowrap px-4 py-2 text-slate-600">{formatDate(row.date)}</td>
                      <td className="whitespace-nowrap px-4 py-2 text-right tabular-nums text-slate-800">
                        {row.amount === null ? '-' : money(row.amount)}
                      </td>
                      <td className="whitespace-nowrap px-4 py-2">
                        <span className="text-slate-700">
                          {(row.categoryId && categoryName.get(row.categoryId)) || '-'}
                        </span>
                        {categorySourceLabels[row.categorySource] && (
                          <span
                            className={`ml-2 rounded-full px-2 py-0.5 text-xs font-medium ${
                              categorySourceLabels[row.categorySource]!.className
                            }`}
                          >
                            {categorySourceLabels[row.categorySource]!.text}
                          </span>
                        )}
                      </td>
                      <td className="px-4 py-2">
                        {row.errors.length === 0 ? (
                          <span className="text-emerald-700">
                            {row.type === 'Income' ? 'Receita' : 'Gasto'} · ok
                          </span>
                        ) : (
                          <span className="text-red-700">{row.errors.join(' ')}</span>
                        )}
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          )}
        </Card>
      )}

      <Card title="Importações anteriores">
        {history.length === 0 ? (
          <Empty>Nenhuma importação ainda.</Empty>
        ) : (
          <ul className="divide-y divide-slate-100 text-sm">
            {history.map((batch) => (
              <li key={batch.id} className="flex flex-wrap items-center justify-between gap-x-4 gap-y-1 py-2.5">
                <div className="min-w-0">
                  <p className="truncate font-medium text-slate-800" title={batch.fileName}>
                    {batch.fileName}
                  </p>
                  <p className="text-xs text-slate-500">
                    {dateTimeFormat.format(new Date(batch.importedAt))} · {batch.successRows} importados
                    {batch.failedRows > 0 && ` · ${batch.failedRows} com falha`}
                  </p>
                </div>
                <div className="shrink-0 text-right text-xs">
                  <p className="font-semibold text-red-700">- {money(batch.expenseAmount)}</p>
                  {batch.incomeAmount > 0 && (
                    <p className="font-semibold text-emerald-700">+ {money(batch.incomeAmount)}</p>
                  )}
                </div>
              </li>
            ))}
          </ul>
        )}
      </Card>
    </div>
  )
}

function FilePicker({
  accept,
  description,
  label,
  onChange,
}: {
  accept: string
  description: string
  label: string
  onChange: (file: File | null) => void
}) {
  return (
    <label className="flex cursor-pointer items-center justify-between gap-4 rounded-lg border-2 border-dashed border-teal-200 bg-teal-50/50 px-4 py-4 transition hover:border-teal-400 hover:bg-teal-50">
      <span className="min-w-0">
        <span className="block text-sm font-semibold text-teal-900">{label}</span>
        <span className="mt-1 block truncate text-xs text-slate-500">{description}</span>
      </span>
      <span className="inline-flex shrink-0 items-center gap-2 rounded-md bg-white px-3 py-2 text-sm font-semibold text-teal-800 shadow-sm ring-1 ring-teal-200">
        <Upload size={16} />
        Procurar
      </span>
      <input
        accept={accept}
        className="sr-only"
        type="file"
        onChange={(event) => onChange(event.target.files?.[0] ?? null)}
      />
    </label>
  )
}

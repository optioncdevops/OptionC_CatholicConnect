import { useMemo, useState } from 'react'
import { Download, Eye, Pencil, Plus, Trash2 } from 'lucide-react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show } from '@app/components/layout'
import { Alert, Badge, Button, PrimaryCard, ConfirmDialog, Icon, type MenuItemDef } from '@app/components/ui'
import { downloadBlob } from '@app/utilities/downloadFile'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteExpense, useDownloadExpenseAttachment, useExpenseList } from '../../hooks/useBudgets'
import type { Expense } from '../../types/Budget.types'
import { EXPENSE_PAGE_SIZE, amountText, expenseStatusLabel, isPaid, toExpenseQuery } from '../../utils/budgetUtils'
import { BUDGET_MESSAGES, hasBalance } from '../../validators/Budget.validator'
import { ExpenseModal } from './ExpenseModal'

export interface ExpensesCardProps {
  eventId: number
  budgetId: number
  /** What is left of the fund allotted of the budget (fund allotted minus the expenses): a new expense cannot be more, and with nothing left Add Expense is off. */
  balanceAmount: number
  /** The currency of the event, shown with the amounts. */
  currencyCode: string
  /** False for a Read Only role, a Completed event or a switched-off module: no Add Expense, no Delete, the dialog is read only. */
  canChange: boolean
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
}

/** What the expense dialog shows: nothing, a new expense, or the expense of a row. */
type Editing = { kind: 'none' } | { kind: 'add' } | { kind: 'row'; expense: Expense }

/**
 * The Expenses card of the budget form: the expenses of the budget (paged, sorted by Payment For, Amount or Payment Date and searched on the server),
 * the expense dialog (add, edit or view) and the attachment of a row, downloaded with the token. Delete asks first and removes the attachment too.
 */
export function ExpensesCard({ eventId, budgetId, balanceAmount, currencyCode, canChange, pageTitle }: ExpensesCardProps) {
  //#region Hooks
  const remove = useDeleteExpense()
  const { mutate: fetchAttachment, isPending: isDownloading } = useDownloadExpenseAttachment()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>({ ...INITIAL_TABLE_STATE, pageSize: EXPENSE_PAGE_SIZE })
  const [editing, setEditing] = useState<Editing>({ kind: 'none' })
  const [toDelete, setToDelete] = useState<Expense | null>(null)
  const { data, isLoading, isFetching, error } = useExpenseList(toExpenseQuery(eventId, budgetId, state))
  //#endregion

  //#region Functions
  const noBalance = !hasBalance(balanceAmount)
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate({ eventId, id: toDelete.id }, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        setToDelete(null)
        if (lastOnPage) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<Expense>[]>(() => [
    { id: 'name', header: 'Payment For', accessorKey: 'name' },
    { id: 'amount', header: 'Amount', accessorFn: (row) => amountText(row.amount, currencyCode), meta: { align: 'right' } },
    { id: 'status', header: 'Payment Status', accessorFn: (row) => expenseStatusLabel(row), enableSorting: false, cell: ({ row }) => <Badge tone={isPaid(row.original) ? 'success' : 'warning'} dot>{expenseStatusLabel(row.original)}</Badge> },
    { id: 'date', header: 'Payment Date', accessorFn: (row) => formatDate(row.paymentDate) },
    { id: 'attachmentName', header: 'Attachment', accessorFn: (row) => row.attachmentName ?? '-', enableSorting: false },
    actionsColumn<Expense>((row) => {
      const items: MenuItemDef[] = [
        canChange
          ? { key: 'edit', id: 'menuItemEditExpense', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setEditing({ kind: 'row', expense: row }) } }
          : { key: 'view', id: 'menuItemViewExpense', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { setEditing({ kind: 'row', expense: row }) } },
      ]
      if (row.hasAttachment) {
        items.push({
          key: 'download',
          id: 'menuItemDownloadExpenseAttachment',
          label: 'Download Attachment',
          icon: <Icon as={Download} />,
          onSelect: () => {
            fetchAttachment({ eventId, id: row.id }, {
              onSuccess: (file) => { downloadBlob(file, row.attachmentName ?? 'attachment') },
              onError: (e) => { notify.failure(pageTitle, e) },
            })
          },
        })
      }
      if (canChange) items.push({ key: 'delete', id: 'menuItemDeleteExpense', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { setToDelete(row) } })
      return items
    }),
  ], [canChange, currencyCode, eventId, pageTitle, fetchAttachment])
  //#endregion

  //#region Render
  return (
    <PrimaryCard
      title="Expenses"
      description={canChange && noBalance ? BUDGET_MESSAGES.noBalance : `The payments made against this budget. Balance left: ${amountText(balanceAmount, currencyCode)}. An expense cannot take the budget above its fund allotted.`}
      actions={
        <Show when={canChange}>
          <Button id="btnAddExpense" size="sm" startIcon={<Icon as={Plus} />} disabled={noBalance} onClick={() => { setEditing({ kind: 'add' }) }}>Add Expense</Button>
        </Show>
      }
    >
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        level="secondary"
        id="tblExpenses"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching || isDownloading}
        searchPlaceholder="Search By Payment For"
        exportFileName="expenses"
        emptyTitle="No Expenses Found"
        emptyDescription={canChange ? 'Add the first expense of this budget.' : undefined}
        initialPageSize={EXPENSE_PAGE_SIZE}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <Show when={editing.kind !== 'none'}>
        <ExpenseModal
          key={editing.kind === 'row' ? editing.expense.id : 0}
          eventId={eventId}
          budgetId={budgetId}
          balanceAmount={balanceAmount}
          expense={editing.kind === 'row' ? editing.expense : null}
          currencyCode={currencyCode}
          canChange={canChange}
          pageTitle={pageTitle}
          onClose={() => { setEditing({ kind: 'none' }) }}
        />
      </Show>
      <ConfirmDialog
        id="dlgDeleteExpense"
        open={toDelete !== null}
        title="Delete Expense"
        message={toDelete ? `The Expense ${toDelete.name} Will Be Deleted With Its Attachment. This Cannot Be Undone.` : ''}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </PrimaryCard>
  )
  //#endregion
}

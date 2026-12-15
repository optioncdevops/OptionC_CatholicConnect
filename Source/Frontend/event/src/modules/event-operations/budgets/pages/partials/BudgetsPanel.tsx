import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Grid, Show, StatCard } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, SecondaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { BudgetLockNotice } from '../../components/BudgetLockNotice'
import { useBudgetList, useDeleteBudgets } from '../../hooks/useBudgets'
import type { Budget, BudgetFormState } from '../../types/Budget.types'
import { amountText, budgetStatusLabel, toBudgetIds, toBudgetQuery } from '../../utils/budgetUtils'
import { BUDGET_CODES } from '../../validators/Budget.validator'
import { useEventCurrency } from '@modules/event-context'
import { FormPanelSection } from '@app/components/form'

export interface BudgetsPanelProps {
  /** The event whose budgets are shown. */
  eventId: number
  /** The title of the page the panel sits on: the title of every toast and alert (rule F-11). */
  pageTitle: string
}

/**
 * The Budgets section of the Money page: the budgets of one event with the summary cards (Total Estimated, Total Allotted, Total Expenses, Total Paid), paged, searched (start of the
 * name) and sorted on the server. Add, Edit and Delete (one row or the selected rows) show only with Write, for an event that is not Completed and whose Budget module is on; otherwise
 * the row opens the read-only form (View).
 */
export function BudgetsPanel({ eventId, pageTitle }: BudgetsPanelProps) {
  //#region Hooks
  const currency = useEventCurrency(eventId)
  const navigate = useNavigate()
  const access = useFeatureAccess('/budgets')
  const remove = useDeleteBudgets()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<Budget[]>([])
  const { data, isLoading, isFetching, error } = useBudgetList(toBudgetQuery(eventId, state))
  //#endregion

  //#region Functions
  const canChange = access.canWrite && data !== undefined && !data.isCompleted && data.isModuleEnabled
  //#endregion

  //#region Handlers
  const addBudget = () => {
    const formState: BudgetFormState = { eventId }
    void navigate('/add-budget', { state: formState })
  }

  const confirmDelete = () => {
    if (toDelete.length === 0) return
    const allOnPage = data?.items.length === toDelete.length && state.pageIndex > 0
    remove.mutate({ eventId, input: { ids: toBudgetIds(toDelete) } }, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        setToDelete([])
        if (allOnPage) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete([]) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<Budget>[]>(() => [
    { id: 'name', header: 'Budget Name', accessorKey: 'name' },
    { id: 'categoryName', header: 'Category', accessorKey: 'categoryName', enableSorting: false },
    { id: 'estimated', header: 'Estimated Cost', accessorFn: (row) => amountText(row.estimatedAmount, currency), meta: { align: 'right' } },
    { id: 'allotted', header: 'Fund Allotted', accessorFn: (row) => amountText(row.fundAllotted, currency), meta: { align: 'right' } },
    { id: 'expenseTotal', header: 'Expenses', accessorFn: (row) => amountText(row.expenseTotal, currency), enableSorting: false, meta: { align: 'right' } },
    { id: 'paidTotal', header: 'Paid', accessorFn: (row) => amountText(row.paidTotal, currency), enableSorting: false, meta: { align: 'right' } },
    { id: 'expenseCount', header: 'No Of Payments', accessorFn: (row) => row.expenseCount, enableSorting: false, meta: { align: 'right' } },
    { id: 'balance', header: 'Balance', accessorFn: (row) => amountText(row.balanceAmount, currency), meta: { align: 'right' } },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (row) => budgetStatusLabel(row),
      enableSorting: false,
      cell: ({ row }) => <Badge tone={row.original.status === BUDGET_CODES.budgetCompleted ? 'success' : 'info'} dot>{budgetStatusLabel(row.original)}</Badge>,
    },
    actionsColumn<Budget>((row) => {
      const formState: BudgetFormState = { eventId, id: row.id }
      return canChange
        ? [
            { key: 'edit', id: 'menuItemEditBudget', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-budget', { state: formState }) } },
            { key: 'delete', id: 'menuItemDeleteBudget', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete([row]) } },
          ]
        : [{ key: 'view', id: 'menuItemViewBudget', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate('/edit-budget', { state: formState }) } }]
    }),
  ], [eventId, canChange, navigate, currency])
  //#endregion

  //#region Render
  return (
    <FormPanelSection id="sectionBudgets" title="Budgets">
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={data}>
        <BudgetLockNotice pageTitle={pageTitle} isCompleted={data?.isCompleted ?? false} isModuleEnabled={data?.isModuleEnabled ?? true} />
        <Grid cols={data?.targetAmount === null || data?.targetAmount === undefined ? 4 : 3} gap={3}>
          <StatCard label="Total Estimated" value={amountText(data?.totalEstimated ?? 0, currency)} />
          <Show when={data?.targetAmount !== null && data?.targetAmount !== undefined}>
            <StatCard label="Fund Raised" value={amountText(data?.fundRaised ?? 0, currency)} />
            <StatCard label="Fundraising Target" value={amountText(data?.targetAmount ?? 0, currency)} />
          </Show>
          <StatCard label="Total Allotted" value={amountText(data?.totalAllotted ?? 0, currency)} />
          <StatCard label="Total Expenses" value={amountText(data?.totalExpenses ?? 0, currency)} />
          <StatCard label="Total Paid" value={amountText(data?.totalPaid ?? 0, currency)} />
        </Grid>
      </Show>
      <SecondaryCard
        actions={
          <Show when={canChange}>
            <Button id="btnAddBudget" startIcon={<Icon as={Plus} />} onClick={addBudget}>Add Budget</Button>
          </Show>
        }
        flush
      >
        <DataTable
          id="tblBudgets"
          embedded
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          exportFileName="budgets"
          emptyTitle="No Budgets Found"
          emptyDescription={canChange ? 'Try a different search, or add the first budget.' : 'Try a different search.'}
          selectable={canChange}
          bulkActions={(rows) => (
            <Button id="btnDeleteSelectedBudgets" size="sm" variant="danger" startIcon={<Icon as={Trash2} />} onClick={() => { setToDelete(rows) }}>Delete Selected</Button>
          )}
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
        <ConfirmDialog
          id="dlgDeleteBudget"
          open={toDelete.length > 0}
          title={toDelete.length > 1 ? 'Delete Budgets' : 'Delete Budget'}
          message={toDelete.length === 1 ? 'Are you sure to delete this Budget? Its expenses and attachments are deleted too. This cannot be undone.' : `Are you sure to delete these ${String(toDelete.length)} budgets? Their expenses and attachments are deleted too. This cannot be undone.`}
          recordName={toDelete.length === 1 ? toDelete[0]?.name : undefined}
          confirmLabel="Delete"
          tone="danger"
          loading={remove.isPending}
          onConfirm={confirmDelete}
          onCancel={() => { setToDelete([]) }}
        />
      </SecondaryCard>
    </FormPanelSection>
  )
  //#endregion
}

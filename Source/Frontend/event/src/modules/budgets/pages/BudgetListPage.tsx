import { useMemo, useState } from 'react'
import { ArrowLeftRight, Eye, Pencil, Plus, Trash2 } from 'lucide-react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Grid, PageHeader, Show, Stack, StatCard } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { EventBand, EventMoreMenu } from '@modules/event-context'
import { BudgetLockNotice } from '../components/BudgetLockNotice'
import { useBudgetList, useDeleteBudgets } from '../hooks/useBudgets'
import type { Budget, BudgetFormState } from '../types/Budget.types'
import { amountText, budgetStatusLabel, eventIdFromQuery, toBudgetIds, toBudgetQuery } from '../utils/budgetUtils'
import { BUDGET_CODES } from '../validators/Budget.validator'
import { BudgetEventPicker } from './partials/BudgetEventPicker'

const PAGE_TITLE = 'Budgets'

/**
 * Budgets: the budgets of one event of the signed-in user's parish with the four summary cards (Total Estimated, Total Allotted, Total Expenses,
 * Total Paid). The event comes from the address (`/budgets?eventId=12`); without it the page shows the event picker (searched on the server). The
 * list is paged, searched (start of the name) and sorted on the server. Add, Edit and Delete (one row or the selected rows) show only with Write,
 * for an event that is not Completed and whose Budget module is on; otherwise the row opens the read-only form (View).
 */
export default function BudgetListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()
  const access = useFeatureAccess('/budgets')
  const remove = useDeleteBudgets()
  //#endregion

  //#region States
  const eventId = eventIdFromQuery(params.get('eventId'))
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<Budget[]>([])
  const { data, isLoading, isFetching, error } = useBudgetList(toBudgetQuery(eventId, state))
  //#endregion

  //#region Functions
  const canChange = access.canWrite && data !== undefined && !data.isCompleted && data.isModuleEnabled
  const currency = data?.currencyCode ?? ''
  //#endregion

  //#region Handlers
  const pickEvent = (id: number) => {
    setState(INITIAL_TABLE_STATE)
    setParams({ eventId: String(id) })
  }

  const addBudget = () => {
    const formState: BudgetFormState = { eventId: eventId ?? 0 }
    void navigate('/add-budget', { state: formState })
  }

  const confirmDelete = () => {
    if (toDelete.length === 0 || eventId === undefined) return
    const allOnPage = data?.items.length === toDelete.length && state.pageIndex > 0
    remove.mutate({ eventId, input: { ids: toBudgetIds(toDelete) } }, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete([])
        if (allOnPage) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete([]) },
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
      const formState: BudgetFormState = { eventId: eventId ?? 0, id: row.id }
      return canChange
        ? [
            { key: 'edit', id: 'menuItemEditBudget', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-budget', { state: formState }) } },
            { key: 'delete', id: 'menuItemDeleteBudget', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete([row]) } },
          ]
        : [{ key: 'view', id: 'menuItemViewBudget', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate('/edit-budget', { state: formState }) } }]
    }),
  ], [eventId, canChange, currency, navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={eventId !== undefined}>
            <EventMoreMenu id="menuBudgetMore" items={[{ key: 'chooseEvent', id: 'menuItemChooseAnotherEvent', label: 'Choose Another Event', icon: <Icon as={ArrowLeftRight} />, onSelect: () => { setParams({}) } }]} />
            <Show when={canChange}>
              <Button id="btnAddBudget" startIcon={<Icon as={Plus} />} onClick={addBudget}>Add Budget</Button>
            </Show>
          </Show>
        }
      />
      <Show when={eventId === undefined}>
        <BudgetEventPicker pageTitle={PAGE_TITLE} onPick={pickEvent} />
      </Show>
      <Show when={eventId !== undefined}>
        <Show when={error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
        </Show>
        <Show when={data}>
          <EventBand id="txtBudgetEventName" eventId={eventId} name={data?.eventName} />
          <BudgetLockNotice pageTitle={PAGE_TITLE} isCompleted={data?.isCompleted ?? false} isModuleEnabled={data?.isModuleEnabled ?? true} />
          <Grid cols={data?.targetAmount === null || data?.targetAmount === undefined ? 4 : 3}>
            <StatCard label="Total Estimated" value={amountText(data?.totalEstimated ?? 0, currency)} />
            <Show when={data?.targetAmount !== null && data?.targetAmount !== undefined}>
              <StatCard label="Fund Raised" value={amountText(data?.fundRaised ?? 0, currency)} />
              <StatCard label="Fund Raising Target" value={amountText(data?.targetAmount ?? 0, currency)} />
            </Show>
            <StatCard label="Total Allotted" value={amountText(data?.totalAllotted ?? 0, currency)} />
            <StatCard label="Total Expenses" value={amountText(data?.totalExpenses ?? 0, currency)} />
            <StatCard label="Total Paid" value={amountText(data?.totalPaid ?? 0, currency)} />
          </Grid>
        </Show>
        <DataTable
          id="tblBudgets"
          actionsPlacement="end"
          columns={columns}
          data={data?.items ?? []}
          getRowId={(row) => String(row.id)}
          loading={isLoading || isFetching}
          searchPlaceholder="Search By Budget Name"
          exportFileName="budgets"
          emptyTitle="No Budgets Found"
          emptyDescription={canChange ? 'Try a different search, or add the first budget.' : 'Try a different search.'}
          selectable={canChange}
          bulkActions={(rows) => (
            <Button id="btnDeleteSelectedBudgets" size="sm" variant="danger" startIcon={<Icon as={Trash2} />} onClick={() => { setToDelete(rows) }}>Delete Selected</Button>
          )}
          server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        />
      </Show>
      <ConfirmDialog
        id="dlgDeleteBudget"
        open={toDelete.length > 0}
        title={toDelete.length > 1 ? 'Delete Budgets' : 'Delete Budget'}
        message={toDelete.length === 1 ? `The Budget ${toDelete[0]?.name ?? ''} Will Be Deleted With Its Expenses And Attachments. This Cannot Be Undone.` : `${String(toDelete.length)} Budgets Will Be Deleted With Their Expenses And Attachments. This Cannot Be Undone.`}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete([]) }}
      />
    </Stack>
  )
  //#endregion
}

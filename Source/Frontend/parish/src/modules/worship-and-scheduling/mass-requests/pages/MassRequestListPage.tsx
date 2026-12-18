import { useMemo, useState } from 'react'
import { Check, Pencil, Plus, Trash2, X } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { DatePicker, Select, type DateRange } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { formatAmount } from '@app/utilities/format'
import { useDeleteMassRequest, useMassRequestOptions, useMassRequests } from '../hooks/useMassRequests'
import type { MassRequestRow } from '../types/MassRequest.types'
import {
  MASS_REQUEST_PATHS,
  MASS_REQUEST_STATUS_OPTIONS,
  isRequested,
  massRequestStatusText,
  massRequestStatusTone,
  requesterKindText,
  toMassRequestQuery,
} from '../utils/massRequestUtils'
import { MassRequestDecisionDialog, type MassRequestDecision } from './partials/MassRequestDecisionDialog'

const PAGE_TITLE = 'Mass Requests'

const NO_RANGE: DateRange = { from: '', to: '' }

/**
 * Mass Requests (legacy `mass-requests`, feature 62, owner decision O7): staff see the requests the API answers for the parish, filtered by status and request
 * date (no church filter: the Parish app offers no mission parish, so the parish is the only church to choose), searched (a prefix of the requester's name, the
 * dedicated to or the intention) and sorted on the server (`requestedAt` newest first by default, `firstChoiceDate`, `requesterName`, `status`, `intention`); they approve with the amount or reject with the reason (the legacy did this on New
 * Registrations). A parishioner of role 10 (the member view, from the API's options) sees only the own requests with the legacy member columns and never
 * decides. Edit and Delete are offered only while a request is Requested; the API checks every rule again.
 */
export default function MassRequestListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(MASS_REQUEST_PATHS.list)
  const options = useMassRequestOptions()
  const remove = useDeleteMassRequest()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [status, setStatus] = useState('')
  const [range, setRange] = useState<DateRange>(NO_RANGE)
  const [toDelete, setToDelete] = useState<MassRequestRow | null>(null)
  const [toDecide, setToDecide] = useState<MassRequestRow | null>(null)
  const [decision, setDecision] = useState<MassRequestDecision>('approve')
  const { data, isLoading, isFetching, error } = useMassRequests(toMassRequestQuery(state, status, range))
  //#endregion

  //#region Functions
  const isMemberView = options.data?.isMemberView === true
  const canDecide = access.canWrite && !isMemberView
  //#endregion

  //#region Handlers
  const firstPage = () => { setState((current) => ({ ...current, pageIndex: 0 })) }
  const changeStatus = (value: string) => { setStatus(value); firstPage() }
  const changeRange = (value: DateRange) => { setRange(value); firstPage() }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete(null)
        if (data?.items.length === 1 && state.pageIndex > 0) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MassRequestRow>[]>(() => {
    const statusColumn: ColumnDef<MassRequestRow> = { id: 'status', header: 'Approval Status', accessorFn: (row) => massRequestStatusText(row.status), cell: ({ row }) => <Badge tone={massRequestStatusTone(row.original.status)}>{massRequestStatusText(row.original.status)}</Badge> }
    const actions = actionsColumn<MassRequestRow>((row) => [
      ...(access.canWrite && isRequested(row)
        ? [
            { key: 'edit', id: 'menuItemEditMassRequest', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(MASS_REQUEST_PATHS.edit, { state: { id: row.id } }) } },
            { key: 'delete', id: 'menuItemDeleteMassRequest', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
          ]
        : []),
      ...(canDecide && isRequested(row)
        ? [
            { key: 'approve', id: 'menuItemApproveMassRequest', label: 'Approve', icon: <Icon as={Check} />, onSelect: () => { setDecision('approve'); setToDecide(row) } },
            { key: 'reject', id: 'menuItemRejectMassRequest', label: 'Reject', icon: <Icon as={X} />, tone: 'danger' as const, onSelect: () => { setDecision('reject'); setToDecide(row) } },
          ]
        : []),
    ])
    if (isMemberView)
      return [
        { id: 'dedicatedTo', header: 'Dedicated To', accessorFn: (row) => row.dedicatedTo || '-', enableSorting: false },
        { id: 'intention', header: 'Intention', accessorKey: 'intention' },
        { id: 'firstChoiceDate', header: 'First Choice Date', accessorFn: (row) => formatDate(row.firstChoiceDate) },
        { id: 'secondChoiceDate', header: 'Second Choice Date', accessorFn: (row) => formatDate(row.secondChoiceDate), enableSorting: false },
        statusColumn,
        { id: 'decidedAt', header: 'Date Of Response', accessorFn: (row) => formatDate(row.decidedAt), enableSorting: false },
        { id: 'decisionReason', header: 'Reason', accessorFn: (row) => row.decisionReason || '-', enableSorting: false },
        actions,
      ]
    return [
      { id: 'requesterKind', header: 'Request By', accessorFn: (row) => requesterKindText(row.requesterKind), enableSorting: false },
      { id: 'familyName', header: 'Family Name', accessorFn: (row) => row.familyName || '-', enableSorting: false },
      { id: 'requesterName', header: 'Requester Name', accessorKey: 'requesterName' },
      { id: 'dedicatedTo', header: 'Dedicated To', accessorFn: (row) => row.dedicatedTo || '-', enableSorting: false },
      { id: 'intention', header: 'Intention', accessorKey: 'intention' },
      { id: 'email', header: 'Email', accessorFn: (row) => row.email || '-', enableSorting: false },
      { id: 'mobile', header: 'Mobile Number', accessorFn: (row) => row.mobile || '-', enableSorting: false },
      { id: 'churchName', header: 'Parish', accessorKey: 'churchName', enableSorting: false },
      { id: 'firstChoiceDate', header: 'First Choice Date', accessorFn: (row) => formatDate(row.firstChoiceDate) },
      { id: 'secondChoiceDate', header: 'Second Choice Date', accessorFn: (row) => formatDate(row.secondChoiceDate), enableSorting: false },
      statusColumn,
      { id: 'paymentAmount', header: 'Amount', accessorFn: (row) => (row.paymentAmount === null || row.paymentAmount === undefined ? '-' : formatAmount(row.paymentAmount)), enableSorting: false },
      { id: 'decidedAt', header: 'Date Of Response', accessorFn: (row) => formatDate(row.decidedAt), enableSorting: false },
      { id: 'requestedAt', header: 'Request Date', accessorFn: (row) => formatDate(row.requestedAt) },
      actions,
    ]
  }, [navigate, access.canWrite, canDecide, isMemberView])
  //#endregion

  //#region Render
  if (options.isLoading) return <PageSpinner />

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={access.canWrite}>
            <Button id="btnAddMassRequest" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(MASS_REQUEST_PATHS.add) }}>Add Mass Request</Button>
          </Show>
        }
      />
      <Show when={isMemberView}>
        <Alert id="txtMassRequestSteps" tone="info" title="How It Works">The parish office approves or rejects each request. The Approval Status column shows the answer.</Alert>
      </Show>
      <Show when={error ?? options.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error ?? options.error)}</Alert>
      </Show>
      <FilterBar>
        <Select id="filterStatus" label="Approval Status" value={status} placeholder="All" options={[...MASS_REQUEST_STATUS_OPTIONS]} searchable={false} onChange={(value) => { changeStatus((value ?? '')) }} />
        <DatePicker name="filterRequestDateFrom" label="Request Date From" format="MM/dd/yyyy" outputFormat="yyyy-MM-dd" maxDate={range.to || undefined} value={range.from} onChange={(from) => { changeRange({ ...range, from }) }} />
        <DatePicker name="filterRequestDateTo" label="Request Date To" format="MM/dd/yyyy" outputFormat="yyyy-MM-dd" minDate={range.from || undefined} value={range.to} onChange={(to) => { changeRange({ ...range, to }) }} />
      </FilterBar>
      <DataTable
        id="tblMassRequests"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="mass-requests"
        emptyTitle="No Mass Requests Found"
        emptyDescription={access.canWrite ? 'Try different filters, or add a mass request.' : 'Try different filters.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteMassRequest"
        open={toDelete !== null}
        title="Delete Mass Request"
        message="Are you sure to delete this Mass Request?"
        recordName={toDelete ? formatDate(toDelete.firstChoiceDate) : undefined}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
      <MassRequestDecisionDialog request={toDecide} decision={decision} pageTitle={PAGE_TITLE} onClose={() => { setToDecide(null) }} />
    </Stack>
  )
  //#endregion
}

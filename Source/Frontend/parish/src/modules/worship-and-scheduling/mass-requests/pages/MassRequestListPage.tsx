import { useMemo, useState } from 'react'
import { Check, Eye, Pencil, Plus, Trash2, X } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { DatePicker, Select, type DateRange } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteMassRequest, useMassRequestOptions, useMassRequests } from '../hooks/useMassRequests'
import type { MassRequestRow } from '../types/MassRequest.types'
import { MASS_REQUEST_PATHS, MASS_REQUEST_STATUS_OPTIONS, isRequested, massRequestStatusText, massRequestStatusTone, toMassRequestQuery } from '../utils/massRequestUtils'
import { MassRequestDecisionDialog, type MassRequestDecision } from './partials/MassRequestDecisionDialog'
import { MassRequestViewModal } from './partials/MassRequestViewModal'

const PAGE_TITLE = 'Mass Requests'

const NO_RANGE: DateRange = { from: '', to: '' }

/** The newest request first, until the person sorts another way. */
const INITIAL_STATE: TableState = { ...INITIAL_TABLE_STATE, sorting: [{ id: 'requestedAt', desc: true }] }

/**
 * Mass Requests (legacy `mass-requests`, feature 62, owner decision O7): staff see the requests the API answers for the parish in one table, filtered by status and
 * request date (no church filter: the Parish app offers no mission parish), searched (a prefix of the requester's name, the dedicated to or the intention) and
 * paged on the server (`requestedAt` newest first); they approve with the amount or reject with the reason (the legacy did this on New Registrations). A
 * parishioner of role 10 (the member view, from the API's options) sees only the own requests without the requester and contact facts and never decides. Edit and
 * Delete are offered only while a request is Requested; the API checks every rule again.
 */
export default function MassRequestListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(MASS_REQUEST_PATHS.list)
  const options = useMassRequestOptions()
  const remove = useDeleteMassRequest()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_STATE)
  const [status, setStatus] = useState('')
  const [range, setRange] = useState<DateRange>(NO_RANGE)
  const [viewing, setViewing] = useState<MassRequestRow | null>(null)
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
  const columns = useMemo<ColumnDef<MassRequestRow>[]>(() => [
    { id: 'intention', header: 'Intention', accessorKey: 'intention', enableSorting: false },
    { id: 'dedicatedTo', header: 'Dedicated To', accessorFn: (row) => row.dedicatedTo || '-', enableSorting: false },
    ...(isMemberView ? [] : [{ id: 'requesterName', header: 'Requested By', accessorFn: (row: MassRequestRow) => row.requesterName, enableSorting: false }]),
    { id: 'firstChoiceDate', header: 'First Choice Date', accessorFn: (row) => formatDate(row.firstChoiceDate), enableSorting: false },
    { id: 'requestedAt', header: 'Requested On', accessorFn: (row) => formatDate(row.requestedAt) },
    { id: 'status', header: 'Status', accessorFn: (row) => massRequestStatusText(row.status), enableSorting: false, cell: ({ row }) => <Badge tone={massRequestStatusTone(row.original.status)}>{massRequestStatusText(row.original.status)}</Badge> },
    actionsColumn<MassRequestRow>((row) => [
      { key: 'view', id: 'menuItemViewMassRequest', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { setViewing(row) } },
      ...(isRequested(row) && canDecide
        ? [
          { key: 'approve', id: 'menuItemApproveMassRequest', label: 'Approve', icon: <Icon as={Check} />, onSelect: () => { setDecision('approve'); setToDecide(row) } },
          { key: 'reject', id: 'menuItemRejectMassRequest', label: 'Reject', icon: <Icon as={X} />, onSelect: () => { setDecision('reject'); setToDecide(row) } },
        ]
        : []),
      ...(isRequested(row) && access.canWrite
        ? [
          { key: 'edit', id: 'menuItemEditMassRequest', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(MASS_REQUEST_PATHS.edit, { state: { id: row.id } }) } },
          { key: 'delete', id: 'menuItemDeleteMassRequest', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ]
        : []),
    ]),
  ], [navigate, access.canWrite, canDecide, isMemberView])
  //#endregion

  //#region Render
  if (options.isLoading) return <PageSpinner />
  const filtered = state.search !== '' || status !== '' || range.from !== '' || range.to !== ''

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite
          ? <Button id="btnAddMassRequest" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(MASS_REQUEST_PATHS.add) }}>Add Mass Request</Button>
          : undefined}
      />
      <Show when={isMemberView}>
        <Alert id="txtMassRequestSteps" tone="info" title="How It Works">The parish office approves or rejects each request. The status of each request shows the answer.</Alert>
      </Show>
      <Show when={error ?? options.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error ?? options.error)}</Alert>
      </Show>
      <DataTable
        id="tblMassRequests"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={(row) => { setViewing(row) }}
        loading={isLoading || isFetching}
        exportFileName="mass-requests"
        emptyTitle="No Mass Requests Found"
        emptyDescription={filtered ? 'Try different filters.' : access.canWrite ? 'Add a mass request to start.' : 'No mass request is recorded yet.'}
        filters={(
          <>
            <Select id="filterStatus" label="Approval Status" value={status} placeholder="All Status" options={[...MASS_REQUEST_STATUS_OPTIONS]} onChange={(value) => { changeStatus(value ?? '') }} />
            <DatePicker name="filterRequestDateFrom" label="Request Date From" placeholder="Select start date" format="MM/dd/yyyy" outputFormat="yyyy-MM-dd" maxDate={range.to || undefined} value={range.from} onChange={(from) => { changeRange({ ...range, from }) }} />
            <DatePicker name="filterRequestDateTo" label="Request Date To" placeholder="Select end date" format="MM/dd/yyyy" outputFormat="yyyy-MM-dd" minDate={range.from || undefined} value={range.to} onChange={(to) => { changeRange({ ...range, to }) }} />
          </>
        )}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      {viewing ? <MassRequestViewModal request={viewing} isMemberView={isMemberView} onClose={() => { setViewing(null) }} /> : null}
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

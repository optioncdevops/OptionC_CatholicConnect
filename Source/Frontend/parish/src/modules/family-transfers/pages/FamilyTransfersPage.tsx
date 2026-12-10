import { useMemo, useState } from 'react'
import { Ban, Check, Eye, Pencil, Undo2, XCircle } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate, formatUtcDateTime } from '@app/utilities/dateFormat'
import { useCancelFamilyTransfer, useFamilyTransferList } from '../hooks/useFamilyTransfers'
import type { FamilyTransferDecision, FamilyTransferRow } from '../types/FamilyTransfer.types'
import { FAMILY_TRANSFER_BOXES, FAMILY_TRANSFER_STATUS_FILTERS, familyTransferStatusTone, toFamilyTransferQuery } from '../utils/familyTransferUtils'
import { FamilyTransferCorrectionDialog } from './partials/FamilyTransferCorrectionDialog'
import { FamilyTransferDecisionDialog } from './partials/FamilyTransferDecisionDialog'
import { FamilyTransferDetailsDialog } from './partials/FamilyTransferDetailsDialog'

const PAGE_TITLE = 'Family Transfers'

/**
 * Family Transfers (`/family-transfers`, feature 307, phase 16 step E): the transfer requests the parish sends (Outgoing) or receives once the source parish
 * approved them (Incoming), paged, searched and sorted on the server, with a status filter. With Read/Write (decision F22: by default Admin, Pastor and the
 * parish staff roles) the source parish approves, returns or rejects a pending request and corrects or cancels a returned one; the destination parish accepts
 * (the family moves at once, decision F21), returns or rejects it. A request is made from the Families page or by the Head of Family. The API checks the
 * parish, the status and the role again.
 */
export default function FamilyTransfersPage() {
  //#region Hooks
  const access = useFeatureAccess('/family-transfers')
  const cancel = useCancelFamilyTransfer()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [boxFilter, setBoxFilter] = useState('1')
  const [statusFilter, setStatusFilter] = useState('')
  const [target, setTarget] = useState<{ item: FamilyTransferRow; decision: FamilyTransferDecision } | null>(null)
  const [detailsOf, setDetailsOf] = useState<FamilyTransferRow | null>(null)
  const [toCorrect, setToCorrect] = useState<FamilyTransferRow | null>(null)
  const [toCancel, setToCancel] = useState<FamilyTransferRow | null>(null)
  const query = toFamilyTransferQuery(state, boxFilter, statusFilter)
  const { data, isLoading, isFetching, error } = useFamilyTransferList(query)
  const outgoing = query.box === 1
  //#endregion

  //#region Handlers
  const selectBox = (value: string | null) => {
    setBoxFilter(value ?? '1')
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const selectStatus = (value: string | null) => {
    setStatusFilter(value ?? '')
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const confirmCancel = () => {
    if (!toCancel) return
    cancel.mutate({ id: toCancel.id }, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToCancel(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToCancel(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<FamilyTransferRow>[]>(() => {
    const decide = (row: FamilyTransferRow, decision: FamilyTransferDecision) => () => { setTarget({ item: row, decision }) }
    return [
      { id: 'code', header: 'Request Ref', accessorKey: 'code' },
      { id: 'requestedAt', header: 'Requested On', accessorFn: (row) => formatUtcDateTime(row.requestedAt) },
      { id: 'familyName', header: 'Family', accessorFn: (row) => `${row.familyName} (${row.familyCode})` },
      { id: 'headName', header: 'Head Of Family', accessorFn: (row) => row.headName ?? '-', enableSorting: false },
      { id: 'fromParishName', header: 'From Parish', accessorFn: (row) => `${row.fromParishName} (${row.fromDioceseName})` },
      { id: 'toParishName', header: 'To Parish', accessorFn: (row) => `${row.toParishName} (${row.toDioceseName})` },
      { id: 'proposedOn', header: 'Proposed Date', accessorFn: (row) => formatDate(row.proposedOn), enableSorting: false },
      { id: 'statusName', header: 'Status', accessorKey: 'statusName', cell: ({ row }) => <Badge tone={familyTransferStatusTone(row.original.status)} dot>{row.original.statusName}</Badge> },
      { id: 'requestedByName', header: 'Requested By', accessorFn: (row) => row.requestedByName ?? '-', enableSorting: false },
      actionsColumn<FamilyTransferRow>((row) => {
        const sourceTurn = access.canWrite && outgoing && row.status === 1
        const destinationTurn = access.canWrite && !outgoing && row.status === 2
        return [
          { key: 'details', id: 'menuItemFamilyTransferDetails', label: 'Details', icon: <Icon as={Eye} />, onSelect: () => { setDetailsOf(row) } },
          ...(sourceTurn ? [{ key: 'approve', id: 'menuItemApproveFamilyTransfer', label: 'Approve', icon: <Icon as={Check} />, onSelect: decide(row, 'approve') }] : []),
          ...(destinationTurn ? [{ key: 'accept', id: 'menuItemAcceptFamilyTransfer', label: 'Accept', icon: <Icon as={Check} />, onSelect: decide(row, 'accept') }] : []),
          ...(sourceTurn || destinationTurn
            ? [
                { key: 'return', id: 'menuItemReturnFamilyTransfer', label: 'Return', icon: <Icon as={Undo2} />, onSelect: decide(row, 'return') },
                { key: 'reject', id: 'menuItemRejectFamilyTransfer', label: 'Reject', icon: <Icon as={XCircle} />, tone: 'danger' as const, onSelect: decide(row, 'reject') },
              ]
            : []),
          ...(access.canWrite && outgoing && row.status === 3 ? [{ key: 'correct', id: 'menuItemCorrectFamilyTransfer', label: 'Correct And Resubmit', icon: <Icon as={Pencil} />, onSelect: () => { setToCorrect(row) } }] : []),
          ...(access.canWrite && outgoing && (row.status === 1 || row.status === 3)
            ? [{ key: 'cancel', id: 'menuItemCancelFamilyTransfer', label: 'Cancel Request', icon: <Icon as={Ban} />, tone: 'danger' as const, onSelect: () => { setToCancel(row) } }]
            : []),
        ]
      }),
    ]
  }, [access.canWrite, outgoing])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} description="Requests to move a family to another parish: the source parish approves, the destination parish accepts." />
      <FilterBar>
        <Select id="filterFamilyTransferBox" label="Requests" value={boxFilter} options={FAMILY_TRANSFER_BOXES} onChange={selectBox} clearable={false} searchable={false} />
        <Select id="filterFamilyTransferStatus" label="Filter By Status" placeholder="All statuses" value={statusFilter} options={FAMILY_TRANSFER_STATUS_FILTERS} onChange={selectStatus} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblFamilyTransfers"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="family-transfers"
        emptyTitle="No Transfer Requests"
        emptyDescription={outgoing ? 'Request a transfer from the Families page.' : 'Requests appear here once the source parish approves them.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <FamilyTransferDecisionDialog target={target} pageTitle={PAGE_TITLE} onClose={() => { setTarget(null) }} />
      <FamilyTransferDetailsDialog item={detailsOf} pageTitle={PAGE_TITLE} onClose={() => { setDetailsOf(null) }} />
      <FamilyTransferCorrectionDialog item={toCorrect} pageTitle={PAGE_TITLE} onClose={() => { setToCorrect(null) }} />
      <ConfirmDialog
        id="dlgCancelFamilyTransfer"
        open={toCancel !== null}
        title="Cancel Request"
        message={toCancel ? `The transfer request ${toCancel.code} for ${toCancel.familyName} will be canceled.` : ''}
        confirmLabel="Cancel Request"
        tone="danger"
        loading={cancel.isPending}
        onConfirm={confirmCancel}
        onCancel={() => { setToCancel(null) }}
      />
    </Stack>
  )
  //#endregion
}

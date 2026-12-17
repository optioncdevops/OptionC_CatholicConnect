import { useMemo, useState } from 'react'
import { Ban, Eye, Pencil, Plus } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate, formatUtcDateTime } from '@app/utilities/dateFormat'
import { useCancelMyFamilyTransfer, useMyFamilyTransferList } from '../hooks/useMyFamilyTransfers'
import type { MyFamilyTransferRow } from '../types/MyFamilyTransfer.types'
import { isActiveMyFamilyTransfer, myFamilyTransferParishNote, myFamilyTransferStatusTone } from '../utils/myFamilyTransferUtils'
import { MyFamilyTransferDetailsDialog } from './partials/MyFamilyTransferDetailsDialog'
import { MyFamilyTransferFormDialog } from './partials/MyFamilyTransferFormDialog'

const PAGE_TITLE = 'Family Transfer'

/**
 * Family Transfer (`/family-transfer`, menu "My Family", feature 306, phase 16 step E): the transfer requests of the member's own family, latest first (a
 * bounded list, bound in the browser). The Head of Family asks to move the family to a parish of any diocese (decisions F5, F7); the family's parish approves
 * it, then the destination parish accepts it and the family moves (decision F21). The requester corrects a returned request or cancels one that is still with
 * the family's parish. The API checks the head, the open requests and the status again.
 */
export default function MyFamilyTransferPage() {
  //#region Hooks
  const access = useFeatureAccess('/family-transfer')
  const cancel = useCancelMyFamilyTransfer()
  const { data, isLoading, isFetching, error } = useMyFamilyTransferList()
  //#endregion

  //#region States
  const [formOpen, setFormOpen] = useState(false)
  const [toCorrect, setToCorrect] = useState<MyFamilyTransferRow | null>(null)
  const [detailsOf, setDetailsOf] = useState<MyFamilyTransferRow | null>(null)
  const [toCancel, setToCancel] = useState<MyFamilyTransferRow | null>(null)
  const hasActive = (data ?? []).some(isActiveMyFamilyTransfer)
  //#endregion

  //#region Handlers
  const openNew = () => {
    setToCorrect(null)
    setFormOpen(true)
  }

  const closeForm = () => {
    setFormOpen(false)
    setToCorrect(null)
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
  const columns = useMemo<ColumnDef<MyFamilyTransferRow>[]>(() => [
    { id: 'code', header: 'Request Ref', accessorKey: 'code' },
    { id: 'requestedAt', header: 'Requested On', accessorFn: (row) => formatUtcDateTime(row.requestedAt) },
    { id: 'toParishName', header: 'To Parish', accessorFn: (row) => `${row.toParishName} (${row.toDioceseName})` },
    { id: 'proposedOn', header: 'Proposed Date', accessorFn: (row) => formatDate(row.proposedOn) },
    { id: 'statusName', header: 'Status', accessorKey: 'statusName', cell: ({ row }) => <Badge tone={myFamilyTransferStatusTone(row.original.status)} dot>{row.original.statusName}</Badge> },
    { id: 'effectiveOn', header: 'Transferred On', accessorFn: (row) => formatDate(row.effectiveOn) },
    { id: 'parishNote', header: 'Parish Note', accessorFn: (row) => myFamilyTransferParishNote(row) ?? '-', enableSorting: false },
    actionsColumn<MyFamilyTransferRow>((row) => [
      { key: 'details', id: 'menuItemMyFamilyTransferDetails', label: 'Details', icon: <Icon as={Eye} />, onSelect: () => { setDetailsOf(row) } },
      ...(access.canWrite && row.isRequester && row.status === 3
        ? [{ key: 'correct', id: 'menuItemCorrectMyFamilyTransfer', label: 'Correct And Resubmit', icon: <Icon as={Pencil} />, onSelect: () => { setToCorrect(row); setFormOpen(true) } }]
        : []),
      ...(access.canWrite && row.isRequester && (row.status === 1 || row.status === 3)
        ? [{ key: 'cancel', id: 'menuItemCancelMyFamilyTransfer', label: 'Cancel Request', icon: <Icon as={Ban} />, tone: 'danger' as const, onSelect: () => { setToCancel(row) } }]
        : []),
    ]),
  ], [access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        description="Ask to move your family to another parish. Only the Head of Family can make a request."
        actions={
          <Show when={access.canWrite}>
            <Button id="btnNewMyFamilyTransfer" startIcon={<Icon as={Plus} />} onClick={openNew} disabled={hasActive}>New Request</Button>
          </Show>
        }
      />
      <Alert id="txtFamilyTransferSteps" tone="info" title="How It Works">Your parish approves the request first, then the destination parish accepts it. The Status column shows the current step.</Alert>
      <Show when={hasActive}>
        <Alert tone="info" title="Request In Progress">Your family has an open transfer request; a new one can be made once it is completed, rejected or canceled.</Alert>
      </Show>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblMyFamilyTransfers"
        columns={columns}
        data={data ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="family-transfer-requests"
        emptyTitle="No Transfer Requests"
        emptyDescription={access.canWrite ? 'Ask to move your family with New Request.' : 'Your family has no transfer request.'}
      />
      <MyFamilyTransferFormDialog open={formOpen} item={toCorrect} pageTitle={PAGE_TITLE} onClose={closeForm} />
      <MyFamilyTransferDetailsDialog item={detailsOf} pageTitle={PAGE_TITLE} onClose={() => { setDetailsOf(null) }} />
      <ConfirmDialog
        id="dlgCancelMyFamilyTransfer"
        open={toCancel !== null}
        title="Cancel Request"
        message={toCancel ? `The transfer request ${toCancel.code} to ${toCancel.toParishName} will be canceled.` : ''}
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

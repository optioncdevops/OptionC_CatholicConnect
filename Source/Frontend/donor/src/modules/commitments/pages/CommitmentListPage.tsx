import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { formatMoney } from '@app/utilities/money'
import { useDeleteCommitment, useMyCommitments } from '../hooks/useCommitments'
import type { Commitment, CommitmentListQuery } from '../types/Commitment.types'
import { COMMITMENT_PATHS, commitmentRowKey, isItemPledge, orDash, toDeleteTarget, toPageQuery } from '../utils/commitmentUtils'
import { COMMITMENT_MESSAGES } from '../validators/Commitment.validator'

const PAGE_TITLE = 'My Commitments'

/**
 * My Commitments (`/my-commitments`, Donor; legacy `my-commitments`): the caller's open item pledges (any organisation) and unpaid money
 * pledges, paged and sorted on the server (`date`, the default newest first, `event`). An item pledge is edited on the pledge page of its
 * event, a money pledge on Make Donation in edit mode (`{ donationId }`); either can be deleted. Each delete is confirmed first.
 */
export default function CommitmentListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(COMMITMENT_PATHS.list)
  const remove = useDeleteCommitment()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<Commitment | null>(null)
  const query: CommitmentListQuery = toPageQuery(state)
  const { data, isLoading, isFetching, error } = useMyCommitments(query)
  //#endregion

  //#region Handlers
  const handlePledge = () => { void navigate(COMMITMENT_PATHS.pledge) }

  const confirmDelete = () => {
    if (!toDelete) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate(toDeleteTarget(toDelete), {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete(null)
        if (lastOnPage) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<Commitment>[]>(() => {
    const action: ColumnDef<Commitment> = {
      id: 'action',
      header: 'Action',
      enableSorting: false,
      meta: { system: true },
      cell: ({ row }) => (
        <Row gap={2}>
          <Button
            id={`btnEditCommitment${row.id}`}
            size="sm"
            variant="outline"
            startIcon={<Icon as={Pencil} />}
            onClick={() => {
              if (isItemPledge(row.original)) void navigate(COMMITMENT_PATHS.pledge, { state: { eventId: row.original.eventId } })
              else void navigate(COMMITMENT_PATHS.donation, { state: { donationId: row.original.donationId } })
            }}
          >
            Edit
          </Button>
          <Button id={`btnDeleteCommitment${row.id}`} size="sm" variant="danger" startIcon={<Icon as={Trash2} />} onClick={() => { setToDelete(row.original) }}>Delete</Button>
        </Row>
      ),
    }
    return [
      ...(access.canWrite ? [action] : []),
      { id: 'event', header: 'Event Name', accessorFn: (row) => orDash(row.eventName) },
      { id: 'groupName', header: 'Group Name', accessorFn: (row) => orDash(row.groupName), enableSorting: false },
      { id: 'giftName', header: 'Gift Name', accessorFn: (row) => orDash(row.giftName), enableSorting: false },
      { id: 'date', header: 'Committed Date', accessorFn: (row) => formatDate(row.committedOn) },
      { id: 'committedQuantity', header: 'Committed Quantity', accessorFn: (row) => orDash(row.committedQuantity), enableSorting: false, meta: { align: 'right' } },
      { id: 'amount', header: 'Committed Amount', accessorFn: (row) => formatMoney(row.amount), enableSorting: false, meta: { align: 'right' } },
    ]
  }, [access.canWrite, navigate])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite ? <Button id="btnAddCommitment" startIcon={<Icon as={Plus} />} onClick={handlePledge}>Add Commitment</Button> : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblMyCommitments"
        columns={columns}
        data={data?.items ?? []}
        getRowId={commitmentRowKey}
        loading={isLoading || isFetching}
        searchable={false}
        exportFileName="my-commitments"
        emptyTitle="No Commitments Found"
        emptyDescription={access.canWrite ? 'Add a commitment to pledge items to an event.' : undefined}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteCommitment"
        open={toDelete !== null}
        title="Delete Commitment"
        message={COMMITMENT_MESSAGES.deleteQuestion}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}

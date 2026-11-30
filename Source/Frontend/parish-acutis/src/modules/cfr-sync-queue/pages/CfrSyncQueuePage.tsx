import { useCallback, useMemo, useState } from 'react'
import { ListChecks, Plus, RefreshCw } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { useCfrSyncQueueList, useQueueCfrSyncPending, useRetryCfrSyncQueueItem } from '../hooks/useCfrSyncQueue'
import type { CfrSyncQueueListQuery, CfrSyncQueueRow, CfrSyncQueueStatus } from '../types/CfrSyncQueue.types'
import { CFR_SYNC_QUEUE_PATH, CFR_SYNC_QUEUE_STATUS, CFR_SYNC_QUEUE_STATUS_LABELS } from '../utils/cfrSyncQueueUtils'
import { CfrSyncQueueParishModal } from './partials/CfrSyncQueueParishModal'

const PAGE_TITLE = 'CFR Sync Queue'

/**
 * The queue of the automatic CFR sync (menu feature 16): the parishes (with their missions and users) that wait for the background worker, or were given up after repeated failures.
 * A save of a parish queues it by itself; here a user can queue one parish, queue every parish that was never synced, and queue a Given Up row again. Paged, sorted, searched and
 * filtered on the server; the column ids are the sort keys the API whitelists (`parishName`, `dioceseName`, `status`, `attempts`, `nextAttemptAt`, `createdAt`). A Read Only role sees the
 * queue and no action. The result of every push is on the CFR Sync - Parish page (its history).
 */
export default function CfrSyncQueuePage() {
  //#region Hooks
  const access = useFeatureAccess(CFR_SYNC_QUEUE_PATH)
  const queuePending = useQueueCfrSyncPending()
  const retry = useRetryCfrSyncQueueItem()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [status, setStatus] = useState<string | null>(null)
  const [queueOpen, setQueueOpen] = useState(false)
  // The server data follows the table state and the status filter (the query key holds the whole query).
  const query: CfrSyncQueueListQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
    status: status === null ? undefined : (Number(status) as CfrSyncQueueStatus),
  }
  const { data, isLoading, isFetching, error } = useCfrSyncQueueList(query)
  //#endregion

  //#region Handlers
  const handleStatusChange = (value: string | null) => {
    setStatus(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const handleQueuePending = () => {
    queuePending.mutate(undefined, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }

  const retryItem = retry.mutate
  const handleRetry = useCallback((id: number) => {
    retryItem(id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }, [retryItem])
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CfrSyncQueueRow>[]>(() => [
    { id: 'parishName', header: 'Parish', accessorKey: 'parishName' },
    { id: 'parishCode', header: 'Code', accessorKey: 'parishCode', enableSorting: false },
    { id: 'dioceseName', header: 'Diocese', accessorKey: 'dioceseName' },
    {
      id: 'status',
      header: 'Status',
      accessorKey: 'status',
      cell: ({ row }) => <Badge tone={row.original.status === CFR_SYNC_QUEUE_STATUS.givenUp ? 'danger' : 'info'} dot>{CFR_SYNC_QUEUE_STATUS_LABELS[row.original.status]}</Badge>,
    },
    { id: 'attempts', header: 'Attempts', accessorKey: 'attempts' },
    { id: 'nextAttemptAt', header: 'Next Attempt', accessorFn: (item) => (item.status === CFR_SYNC_QUEUE_STATUS.givenUp ? '' : formatUtcDateTime(item.nextAttemptAt)) },
    { id: 'lastError', header: 'Last Error', accessorKey: 'lastError', enableSorting: false },
    { id: 'createdAt', header: 'Queued', accessorFn: (item) => formatUtcDateTime(item.createdAt) },
    actionsColumn<CfrSyncQueueRow>((item) => [
      ...(access.canWrite && item.status === CFR_SYNC_QUEUE_STATUS.givenUp
        ? [{ key: 'retry', id: 'menuItemRetryCfrSyncQueue', label: 'Retry', icon: <Icon as={RefreshCw} />, disabled: retry.isPending, onSelect: () => { handleRetry(item.id) } }]
        : []),
    ]),
  ], [access.canWrite, retry.isPending, handleRetry])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite
          ? (
            <Row gap={3}>
              <Button id="btnQueuePendingParishes" variant="outline" startIcon={<Icon as={ListChecks} />} loading={queuePending.isPending} onClick={handleQueuePending}>Queue Pending Parishes</Button>
              <Button id="btnQueueParish" startIcon={<Icon as={Plus} />} onClick={() => { setQueueOpen(true) }}>Queue Parish</Button>
            </Row>
          )
          : undefined}
      />
      <Text id="txtCfrSyncQueueInfo" size="sm" tone="muted">A saved parish is sent to CFR in the background with its mission parishes and users. A row that fails is tried again later and given up after repeated failures.</Text>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <FilterBar>
        <Select
          id="filterCfrSyncQueueStatus"
          label="Status"
          placeholder="All Statuses"
          value={status}
          options={[
            { value: String(CFR_SYNC_QUEUE_STATUS.waiting), label: CFR_SYNC_QUEUE_STATUS_LABELS[CFR_SYNC_QUEUE_STATUS.waiting] },
            { value: String(CFR_SYNC_QUEUE_STATUS.givenUp), label: CFR_SYNC_QUEUE_STATUS_LABELS[CFR_SYNC_QUEUE_STATUS.givenUp] },
          ]}
          onChange={handleStatusChange}
        />
      </FilterBar>
      <DataTable
        id="tblCfrSyncQueue"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="cfr-sync-queue"
        emptyTitle="The Queue Is Empty"
        emptyDescription="Every saved parish has been sent to CFR, or try a different search or status."
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <Show when={queueOpen}>
        <CfrSyncQueueParishModal open={queueOpen} pageTitle={PAGE_TITLE} onClose={() => { setQueueOpen(false) }} />
      </Show>
    </Stack>
  )
  //#endregion
}

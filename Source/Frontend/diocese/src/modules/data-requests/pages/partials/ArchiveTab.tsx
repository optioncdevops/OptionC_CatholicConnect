import { useMemo, useState } from 'react'
import { ListChecks, RotateCcw } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Show, Stack } from '@app/components/layout'
import { Alert, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useArchivedRequests, useCompleteDataRequest } from '../../hooks/useDataRequests'
import type { DataRequestSummary } from '../../types/DataRequest.types'
import { DATA_REQUEST_PATHS, DATA_REQUEST_TITLE, acceptedText } from '../../utils/dataRequestUtils'

interface ArchiveTabProps {
  /** Whether the user may change data requests (Read/Write on the menu feature). */
  canWrite: boolean
}

/**
 * The completed (archived) data requests (legacy "Archived Data Requests"). The legacy API sends the whole archive, which grows without bound
 * (client-mode table). Each row opens its submissions; a writer can reverse the archive (asked first), so schools must answer it again.
 */
export function ArchiveTab({ canWrite }: ArchiveTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  const { data, isLoading, isFetching, error } = useArchivedRequests()
  const complete = useCompleteDataRequest()
  //#endregion

  //#region States
  const [toRestore, setToRestore] = useState<DataRequestSummary | null>(null)
  //#endregion

  //#region Handlers
  const handleConfirmRestore = () => {
    if (!toRestore) return
    complete.mutate({ requestId: toRestore.id, isComplete: false }, {
      onSuccess: (result) => { notify.result(DATA_REQUEST_TITLE, result); setToRestore(null) },
      onError: (e) => { notify.failure(DATA_REQUEST_TITLE, e); setToRestore(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<DataRequestSummary>[]>(() => [
    { id: 'categoryName', header: 'Category', accessorKey: 'categoryName' },
    { id: 'name', header: 'Request Name', accessorKey: 'name' },
    { id: 'createdDate', header: 'Created', accessorKey: 'createdDate', cell: ({ row }) => formatDate(row.original.createdDate) },
    { id: 'archivedDate', header: 'Archived', accessorKey: 'archivedDate', cell: ({ row }) => formatDate(row.original.archivedDate) },
    { id: 'submissions', header: 'Accepted Submissions', accessorFn: (request) => acceptedText(request.counts), enableSorting: false },
    actionsColumn<DataRequestSummary>((request) => [
      { key: 'submissions', id: 'menuItemViewArchivedSubmissions', label: 'View Submissions', icon: <Icon as={ListChecks} />, onSelect: () => { void navigate(DATA_REQUEST_PATHS.submissions, { state: { id: request.id } }) } },
      ...(canWrite
        ? [{ key: 'restore', id: 'menuItemReverseArchive', label: 'Reverse Archive', icon: <Icon as={RotateCcw} />, onSelect: () => { setToRestore(request) } }]
        : []),
    ]),
  ], [navigate, canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={DATA_REQUEST_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblArchivedDataRequests"
        columns={columns}
        data={data ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by request or category..."
        exportFileName="data-requests-archived"
        onRowClick={(row) => { void navigate(DATA_REQUEST_PATHS.submissions, { state: { id: row.id } }) }}
        emptyTitle="No Archived Data Requests"
        emptyDescription="A completed data request is listed here."
      />
      <ConfirmDialog
        id="dlgReverseArchive"
        open={toRestore !== null}
        title="Reverse Archive"
        message={`Reversing the archive of ${toRestore?.name ?? 'this data request'} will again require schools to fulfill it. Are you sure?`}
        confirmLabel="Reverse Archive"
        confirmIcon={<Icon as={RotateCcw} />}
        loading={complete.isPending}
        onConfirm={handleConfirmRestore}
        onCancel={() => { setToRestore(null) }}
      />
    </Stack>
  )
  //#endregion
}

import { useMemo, useState } from 'react'
import { Archive, Ban, ListChecks, Pencil } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useCancelDataRequest, useCompleteDataRequest, useDataRequestList } from '../../hooks/useDataRequests'
import type { DataRequestSummary } from '../../types/DataRequest.types'
import { DATA_REQUEST_PATHS, DATA_REQUEST_TITLE, acceptedText, dueBadge } from '../../utils/dataRequestUtils'

interface RequestsTabProps {
  /** Whether the user may change data requests (Read/Write on the menu feature). */
  canWrite: boolean
}

/** The confirmation open on the tab: cancel or complete one request. */
type PendingAction = { kind: 'cancel' | 'complete'; request: DataRequestSummary }

/**
 * The active data requests (legacy "Data Request View"), by due date. The legacy API sends the whole list, so the table pages, sorts and searches
 * in the browser. Each row opens its submissions; a writer can edit, complete and archive, or cancel it (both asked first).
 */
export function RequestsTab({ canWrite }: RequestsTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  const { data, isLoading, isFetching, error } = useDataRequestList()
  const cancel = useCancelDataRequest()
  const complete = useCompleteDataRequest()
  //#endregion

  //#region States
  const [pending, setPending] = useState<PendingAction | null>(null)
  //#endregion

  //#region Handlers
  const handleConfirm = () => {
    if (!pending) return
    const done = {
      onSuccess: (result: Parameters<typeof notify.result>[1]) => { notify.result(DATA_REQUEST_TITLE, result); setPending(null) },
      onError: (e: unknown) => { notify.failure(DATA_REQUEST_TITLE, e); setPending(null) },
    }
    if (pending.kind === 'cancel') cancel.mutate(pending.request.id, done)
    else complete.mutate({ requestId: pending.request.id, isComplete: true }, done)
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<DataRequestSummary>[]>(() => [
    { id: 'categoryName', header: 'Category', accessorKey: 'categoryName' },
    { id: 'name', header: 'Request Name', accessorKey: 'name' },
    {
      id: 'dueDate',
      header: 'Due Date',
      accessorKey: 'dueDate',
      cell: ({ row }) => {
        const badge = dueBadge(row.original)
        return (
          <Row gap={2}>
            <Text as="span">{formatDate(row.original.dueDate)}</Text>
            {badge ? <Badge tone={badge.tone}>{badge.label}</Badge> : null}
          </Row>
        )
      },
    },
    { id: 'typeName', header: 'Type', accessorKey: 'typeName' },
    { id: 'isMandatory', header: 'Mandatory', accessorFn: (request) => (request.isMandatory ? 'Yes' : 'No') },
    { id: 'submissions', header: 'Accepted Submissions', accessorFn: (request) => acceptedText(request.counts), enableSorting: false },
    { id: 'missing', header: 'Missing', accessorFn: (request) => request.counts.missing, meta: { align: 'right' } },
    { id: 'pending', header: 'New', accessorFn: (request) => request.counts.pending, meta: { align: 'right' } },
    { id: 'accepted', header: 'Accepted', accessorFn: (request) => request.counts.accepted, meta: { align: 'right' } },
    { id: 'rejected', header: 'Rejected', accessorFn: (request) => request.counts.rejected, meta: { align: 'right' } },
    actionsColumn<DataRequestSummary>((request) => [
      { key: 'submissions', id: 'menuItemViewSubmissions', label: 'View Submissions', icon: <Icon as={ListChecks} />, onSelect: () => { void navigate(DATA_REQUEST_PATHS.submissions, { state: { id: request.id } }) } },
      ...(canWrite
        ? [
            { key: 'edit', id: 'menuItemEditDataRequest', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(DATA_REQUEST_PATHS.edit, { state: { id: request.id } }) } },
            { key: 'complete', id: 'menuItemCompleteDataRequest', label: 'Complete And Archive', icon: <Icon as={Archive} />, onSelect: () => { setPending({ kind: 'complete', request }) } },
            { key: 'cancel', id: 'menuItemCancelDataRequest', label: 'Cancel Request', icon: <Icon as={Ban} />, tone: 'danger' as const, onSelect: () => { setPending({ kind: 'cancel', request }) } },
          ]
        : []),
    ]),
  ], [navigate, canWrite])
  //#endregion

  //#region Render
  const isCancel = pending?.kind === 'cancel'
  return (
    <Stack gap={4}>
      <Show when={error}>
        <Alert tone="danger" title={DATA_REQUEST_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblDataRequests"
        columns={columns}
        data={data ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by request or category..."
        exportFileName="data-requests"
        onRowClick={(row) => { void navigate(DATA_REQUEST_PATHS.submissions, { state: { id: row.id } }) }}
        emptyTitle="No Active Data Requests"
        emptyDescription="Add a data request to ask the schools for information."
      />
      <ConfirmDialog
        id={isCancel ? 'dlgCancelDataRequest' : 'dlgCompleteDataRequest'}
        open={pending !== null}
        title={isCancel ? 'Cancel Data Request' : 'Complete And Archive'}
        message={isCancel
          ? `Are you sure that you want to cancel ${pending.request.name}? Its submissions are no longer listed.`
          : `Are you sure that you want to complete and archive ${pending?.request.name ?? 'this data request'}? Schools will no longer be able to make submissions.`}
        confirmLabel={isCancel ? 'Cancel Request' : 'Complete And Archive'}
        confirmIcon={<Icon as={isCancel ? Ban : Archive} />}
        tone={isCancel ? 'danger' : 'primary'}
        loading={cancel.isPending || complete.isPending}
        onConfirm={handleConfirm}
        onCancel={() => { setPending(null) }}
      />
    </Stack>
  )
  //#endregion
}

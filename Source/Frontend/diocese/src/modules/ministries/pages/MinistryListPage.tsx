import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteMinistry, useMinistryList } from '../hooks/useMinistries'
import type { MinistrySummary } from '../types/Ministry.types'
import { ministryKindFromPath, statusLabel, toMinistryQuery, type MinistryKindConfig } from '../utils/ministryUtils'

/** The list of one ministry body (council, commissions, associations or communities): paged, sorted and searched on the server. */
function MinistryList({ kind }: { kind: MinistryKindConfig }) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(kind.paths.list)
  const remove = useDeleteMinistry(kind)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<MinistrySummary | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error, refetch } = useMinistryList(kind, toMinistryQuery(state))
  //#endregion

  //#region Handlers
  const handleConfirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(kind.title, result); setToDelete(null) },
      onError: (e) => { notify.failure(kind.title, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MinistrySummary>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'establishedOn', header: 'Establishment Date', accessorFn: (ministry) => formatDate(ministry.establishedOn) },
    { id: 'directorNames', header: 'Director', accessorFn: (ministry) => ministry.directorNames ?? '-', enableSorting: false },
    { id: 'activeMemberCount', header: 'Members', accessorKey: 'activeMemberCount', enableSorting: false },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (ministry) => statusLabel(ministry.isActive),
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{statusLabel(row.original.isActive)}</Badge>,
    },
    actionsColumn<MinistrySummary>((ministry) => [
          { key: 'edit', id: access.canWrite ? `menuItemEdit${kind.label}` : `menuItemView${kind.label}`, label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={access.canWrite ? Pencil : Eye} />, onSelect: () => { void navigate(kind.paths.edit, { state: { id: ministry.id } }) } },
          ...(access.canWrite ? [
            { key: 'delete', id: `menuItemDelete${kind.label}`, label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(ministry) } }
          ] : []),
        ], (ministry) => ministry.name),
  ], [navigate, access.canWrite, kind])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={kind.title}
        actions={access.canWrite ? (
          <Button id={`btnAdd${kind.label}`} startIcon={<Icon as={Plus} />} onClick={() => { void navigate(kind.paths.add) }}>{kind.addLabel}</Button>
        ) : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={kind.title}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id={`tbl${kind.label}`}
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        searchPlaceholder={kind.searchPlaceholder}
        exportFileName={kind.exportFileName}
        onRowClick={(row) => { void navigate(kind.paths.edit, { state: { id: row.id } }) }}
        emptyTitle={kind.emptyTitle}
        emptyDescription={access.canWrite ? `Try a different search, or add ${kind.emptyDescription}.` : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id={`dlgDelete${kind.label}`}
        open={toDelete !== null}
        title={`Delete ${kind.label}`}
        message={`Delete ${toDelete?.name ?? `This ${kind.label}`}? This Cannot Be Undone.`}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={handleConfirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}

/** The list screen of the four bodies (`/councils`, `/commissions`, `/associations`, `/communities`): the kind is chosen by the route. */
export default function MinistryListPage() {
  const kind = ministryKindFromPath(useLocation().pathname)
  return kind ? <MinistryList key={kind.key} kind={kind} /> : <Navigate to="/" replace />
}

import { useMemo, useState } from 'react'
import { CalendarDays, NotebookPen, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteMinistry, useMinistries } from '../hooks/useMinistries'
import type { MinistryKind, MinistryRow } from '../types/Ministry.types'
import { MINISTRY_KINDS, ministryKindFromPath, toMinistryQuery } from '../utils/ministryUtils'

/**
 * Councils, Associations and Communities (legacy "Council", "Groups And Associations", "Communities"): the ministries of the page's kind in the signed-in
 * user's parish, paged, searched (prefix of the name) and sorted on the server (the column ids are the sort keys the API whitelists: `name`, `establishedOn`,
 * `status`), with the active directors and the number of active members. The kind comes from the route. A delete removes the members, meetings and activities with the ministry (script 951).
 */
export default function MinistryListPage() {
  const { pathname } = useLocation()
  const kind = ministryKindFromPath(pathname)
  return <MinistryList key={kind} kind={kind} />
}

/** The grid of one page; keyed by the kind, so moving between the three pages starts with a fresh table state. */
function MinistryList({ kind }: { kind: MinistryKind }) {
  //#region Hooks
  const navigate = useNavigate()
  const config = MINISTRY_KINDS[kind]
  const access = useFeatureAccess(config.listPath)
  const remove = useDeleteMinistry(kind)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<MinistryRow | null>(null)
  const { data, isLoading, isFetching, error } = useMinistries(kind, toMinistryQuery(state))
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(config.listTitle, result)
        setToDelete(null)
        if (data?.items.length === 1 && state.pageIndex > 0) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(config.listTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<MinistryRow>[]>(() => [
    { id: 'name', header: `${config.singular} Name`, accessorKey: 'name' },
    { id: 'establishedOn', header: 'Establishment Date', accessorFn: (row) => formatDate(row.establishedOn) },
    { id: 'directors', header: 'Director', accessorFn: (row) => row.directorNames ?? '-', enableSorting: false },
    { id: 'members', header: 'Active Members', accessorKey: 'activeMemberCount', enableSorting: false },
    { id: 'status', header: 'Status', accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive'), cell: ({ row }) => (
      <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{row.original.isActive ? 'Active' : 'Inactive'}</Badge>
    ) },
    actionsColumn<MinistryRow>((row) => [
      { key: 'edit', id: access.canWrite ? `menuItemEdit${config.idPart}` : `menuItemView${config.idPart}`, label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(config.editPath, { state: { id: row.id } }) } },
      { key: 'activities', id: `menuItem${config.idPart}Activities`, label: 'Activities', icon: <Icon as={CalendarDays} />, onSelect: () => { void navigate('/parent-activities', { state: { kind, parentId: row.id } }) } },
      { key: 'meetings', id: `menuItem${config.idPart}Meetings`, label: 'Meetings', icon: <Icon as={NotebookPen} />, onSelect: () => { void navigate('/ministry-meetings', { state: { kind, ministryId: row.id } }) } },
      ...(access.canWrite
        ? [{ key: 'delete', id: `menuItemDelete${config.idPart}`, label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]
        : []),
    ]),
  ], [navigate, access.canWrite, config, kind])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={config.listTitle}
        actions={
          <Show when={access.canWrite}>
            <Button id={`btnAdd${config.idPart}`} startIcon={<Icon as={Plus} />} onClick={() => { void navigate(config.addPath) }}>{config.addLabel}</Button>
          </Show>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={config.listTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id={`tbl${config.idPart}List`}
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={(row) => { void navigate(config.editPath, { state: { id: row.id } }) }}
        loading={isLoading || isFetching}
        exportFileName={config.exportName}
        emptyTitle={`No ${config.listTitle} Found`}
        emptyDescription={access.canWrite ? 'Try a different search, or add the first one.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id={`dlgDelete${config.idPart}`}
        open={toDelete !== null}
        title={`Delete ${config.singular}`}
        message={`Are you sure to delete this ${config.singular}? Its members, meetings and activities are deleted too. This cannot be undone.`}
        recordName={toDelete?.name}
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

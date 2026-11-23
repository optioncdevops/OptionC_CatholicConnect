import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { joinFilled } from '@app/utilities/valueConvert'
import { useDeleteReligiousPerson, useReligiousPeople } from '../hooks/useReligiousPeople'
import type { ReligiousKind, ReligiousPersonRow } from '../types/ReligiousPerson.types'
import { RELIGIOUS_CHOOSES_PARISH } from '../utils/religiousPortal'
import { RELIGIOUS_KINDS, congregationText, religiousKindFromPath, toReligiousPersonQuery } from '../utils/religiousPersonUtils'

/**
 * Religious Men, Religious Women and Seminarians (legacy "Religious Men Details", "Religious Women Details", "Semenarian Details"): the people of the page's
 * type in the user's scope (the parish in the Parish portal, the diocese in the Diocese portal), paged, searched (prefix of the last name, first name or
 * e-mail) and sorted on the server (the column ids are the sort keys the API whitelists: `name`, `designation`, `parishName`, `email`). The kind comes from
 * the route. The legacy "Approve to be certified as an ordained priest" action belongs to the priests (phase of the Diocese portal) and is not offered here.
 */
export default function ReligiousPeopleListPage() {
  const { pathname } = useLocation()
  const kind = religiousKindFromPath(pathname)
  return <ReligiousPeopleList key={kind} kind={kind} />
}

/** The grid of one page; keyed by the kind, so moving between the three pages starts with a fresh table state. */
function ReligiousPeopleList({ kind }: { kind: ReligiousKind }) {
  //#region Hooks
  const navigate = useNavigate()
  const config = RELIGIOUS_KINDS[kind]
  const access = useFeatureAccess(config.listPath)
  const remove = useDeleteReligiousPerson(kind)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<ReligiousPersonRow | null>(null)
  const { data, isLoading, isFetching, error, refetch } = useReligiousPeople(kind, toReligiousPersonQuery(state))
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
  const columns = useMemo<ColumnDef<ReligiousPersonRow>[]>(() => [
    { id: 'name', header: 'Name', accessorFn: (row) => joinFilled([row.lastName, row.firstName]) },
    { id: 'designation', header: 'Designation', accessorKey: 'designationName' },
    ...(RELIGIOUS_CHOOSES_PARISH || kind === 'seminarians'
      ? [{ id: 'parishName', header: 'Parish', accessorFn: (row: ReligiousPersonRow) => joinFilled([row.parishName, row.missionParishName], ' / ') || '-' }]
      : [{ id: 'missionParish', header: 'Mission Parish', accessorFn: (row: ReligiousPersonRow) => row.missionParishName ?? '-', enableSorting: false }]),
    { id: 'congregation', header: 'Congregation', accessorFn: (row) => congregationText(row), enableSorting: false },
    { id: 'email', header: 'Email', accessorKey: 'email' },
    { id: 'mobile', header: 'Mobile Number', accessorKey: 'mobile', enableSorting: false },
    { id: 'signIn', header: 'Sign-In', accessorFn: (row) => (row.hasPortalAccess ? 'Yes' : 'No'), enableSorting: false, cell: ({ row }) => (
      <Badge tone={row.original.hasPortalAccess ? 'success' : 'neutral'} dot>{row.original.hasPortalAccess ? 'Yes' : 'No'}</Badge>
    ) },
    actionsColumn<ReligiousPersonRow>((row) => [
      { key: 'edit', id: access.canWrite ? 'menuItemEditPerson' : 'menuItemViewPerson', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(config.editPath, { state: { id: row.id } }) } },
      ...(access.canWrite
        ? [{ key: 'delete', id: 'menuItemDeletePerson', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]
        : []),
    ], (row) => joinFilled([row.firstName, row.lastName], ' ')),
  ], [navigate, access.canWrite, config.editPath, kind])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={config.listTitle}
        actions={
          <Show when={access.canWrite}>
            <Button id="btnAddPerson" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(config.addPath) }}>{config.addLabel}</Button>
          </Show>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={config.listTitle}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblReligiousPeople"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        searchPlaceholder="Search by last name, first name or email"
        exportFileName={config.exportName}
        onRowClick={(row) => { void navigate(config.editPath, { state: { id: row.id } }) }}
        emptyTitle="No Records Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first one.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeletePerson"
        open={toDelete !== null}
        title={`Delete ${config.singular}`}
        message={toDelete ? `${joinFilled([toDelete.firstName, toDelete.lastName], ' ')} Will Be Deleted With The Sign-In Account And The Photo. This Cannot Be Undone.` : ''}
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

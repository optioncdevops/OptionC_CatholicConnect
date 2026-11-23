import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { usePortalRole } from '@app/hooks/usePortalRole'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useDeleteHouse, useHousePresences, useHouses } from '../hooks/useHouses'
import type { HouseSummary } from '../types/House.types'
import { ACTIVE_OPTIONS, toHouseQuery, toPresenceOptions } from '../utils/houseUtils'
import { HouseFormModal } from './partials/HouseFormModal'

const PAGE_TITLE = 'Houses'

/** The dialog state of the page: closed, adding a house or editing one. */
type HouseDialog = { mode: 'closed' } | { mode: 'add' } | { mode: 'edit'; id: number }

/**
 * Houses: the houses of the congregation in every diocese of the scope (`House/GetHouses`): Name, Diocese, Type, Parish, Local Superior, Residents,
 * Established On, Active, paged, sorted and searched on the server, with the Diocese and Active filters. A Provincial adds, edits and deletes; a Local Superior
 * sees the own house and may only edit it (a preview: the API decides).
 */
export default function HouseListPage() {
  //#region Hooks
  const access = useFeatureAccess(PORTAL_PATHS.houses)
  const role = usePortalRole()
  const presences = useHousePresences()
  const remove = useDeleteHouse()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [presenceId, setPresenceId] = useState<string | null>(null)
  const [active, setActive] = useState<string | null>(null)
  const [dialog, setDialog] = useState<HouseDialog>({ mode: 'closed' })
  const [toDelete, setToDelete] = useState<HouseSummary | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useHouses(toHouseQuery(state, presenceId, active))
  const canAdd = access.canWrite && role.isProvincial
  //#endregion

  //#region Handlers
  const handlePresenceChange = (value: string | null) => {
    setPresenceId(value)
    setState({ ...state, pageIndex: 0 })
  }

  const handleActiveChange = (value: string | null) => {
    setActive(value)
    setState({ ...state, pageIndex: 0 })
  }

  const handleConfirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<HouseSummary>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'diocese', header: 'Diocese', accessorKey: 'dioceseName' },
    { id: 'houseType', header: 'Type', accessorKey: 'houseTypeName' },
    { id: 'parish', header: 'Parish', accessorFn: (row) => row.parishName ?? '-' },
    { id: 'localSuperior', header: 'Local Superior', accessorFn: (row) => row.localSuperiorName ?? '-', enableSorting: false },
    { id: 'residents', header: 'Residents', accessorFn: (row) => intToText(row.residentCount ?? 0), enableSorting: false },
    { id: 'establishedOn', header: 'Established On', accessorFn: (row) => formatDate(row.establishedOn) },
    {
      id: 'active',
      header: 'Active',
      accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive'),
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{row.original.isActive ? 'Active' : 'Inactive'}</Badge>,
    },
    ...(access.canWrite
      ? [actionsColumn<HouseSummary>((row) => [
          { key: 'edit', id: 'menuItemEditHouse', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setDialog({ mode: 'edit', id: row.id }) } },
          ...(role.isProvincial
            ? [{ key: 'delete', id: 'menuItemDeleteHouse', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]
            : []),
        ])]
      : []),
  ], [access.canWrite, role.isProvincial])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={canAdd ? <Button id="btnAddHouse" startIcon={<Icon as={Plus} />} onClick={() => { setDialog({ mode: 'add' }) }}>Add House</Button> : undefined}
      />
      <FilterBar>
        <Select id="filterHouseDiocese" label="Diocese" placeholder="All" clearable options={toPresenceOptions(presences.data ?? [])} value={presenceId} onChange={handlePresenceChange} loading={presences.isFetching} />
        <Select id="filterHouseActive" label="Active" placeholder="All" clearable searchable={false} options={[...ACTIVE_OPTIONS]} value={active} onChange={handleActiveChange} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblHouses"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by house name..."
        exportFileName="houses"
        emptyTitle="No Houses Found"
        emptyDescription={canAdd ? 'Try a different search, or add the first house.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <Show when={dialog.mode !== 'closed'}>
        <HouseFormModal pageTitle={PAGE_TITLE} houseId={dialog.mode === 'edit' ? dialog.id : undefined} presences={presences.data ?? []} onClose={() => { setDialog({ mode: 'closed' }) }} />
      </Show>
      <ConfirmDialog
        id="dlgDeleteHouse"
        open={toDelete !== null}
        title="Delete House"
        message={`Delete ${toDelete ? toDelete.name : 'This House'}? This Cannot Be Undone.`}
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

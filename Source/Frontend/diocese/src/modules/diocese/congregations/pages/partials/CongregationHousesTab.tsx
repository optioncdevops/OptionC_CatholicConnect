import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterAction, FilterBar, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useCongregationHouses, useDeleteCongregationHouse } from '../../hooks/useCongregationDetails'
import type { CongregationDetailTabProps, CongregationHouseSummary } from '../../types/Congregation.types'
import { ACTIVE_OPTIONS, congregationRecordPath, toHouseQuery, toRecordState } from '../../utils/congregationUtils'

/**
 * The Houses tab: the houses of the congregation in the diocese with the Local Superior and the number of current Residents (RC4), paged, sorted and searched on the server,
 * with an Active filter, Add House and Edit (the house form page), and Delete (refused by the API while the house has current residents).
 */
export function CongregationHousesTab({ kind, presence, canWrite }: CongregationDetailTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  const remove = useDeleteCongregationHouse(kind)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [active, setActive] = useState<string | null>(null)
  const [toDelete, setToDelete] = useState<CongregationHouseSummary | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useCongregationHouses(kind, toHouseQuery(presence.id, state, active))
  //#endregion

  //#region Handlers
  const handleActiveChange = (value: string | null) => {
    setActive(value)
    setState({ ...state, pageIndex: 0 })
  }

  const handleConfirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(kind.title, result); setToDelete(null) },
      onError: (e) => { notify.failure(kind.title, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<CongregationHouseSummary>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'type', header: 'Type', accessorKey: 'houseTypeName' },
    { id: 'parish', header: 'Parish', accessorFn: (row) => row.parishName ?? '-' },
    { id: 'localSuperior', header: 'Local Superior', accessorFn: (row) => row.localSuperiorName ?? '-', enableSorting: false },
    { id: 'residents', header: 'Residents', accessorFn: (row) => row.residentCount ?? 0, enableSorting: false, meta: { align: 'right' } },
    { id: 'city', header: 'City', accessorFn: (row) => row.city ?? '-' },
    { id: 'establishedOn', header: 'Established On', accessorFn: (row) => formatDate(row.establishedOn) },
    {
      id: 'active',
      header: 'Active',
      accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive'),
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{row.original.isActive ? 'Active' : 'Inactive'}</Badge>,
    },
    actionsColumn<CongregationHouseSummary>((row) => (canWrite
      ? [
          { key: 'edit', id: `menuItemEdit${kind.label}House`, label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(congregationRecordPath(kind, 'house', 'edit'), { state: toRecordState(presence.id, undefined, { id: row.id }) }) } },
          { key: 'delete', id: `menuItemDelete${kind.label}House`, label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { setToDelete(row) } },
        ]
      : [{ key: 'view', id: `menuItemView${kind.label}House`, label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(congregationRecordPath(kind, 'house', 'edit'), { state: toRecordState(presence.id, undefined, { id: row.id }) }) } }])),
  ], [canWrite, kind, navigate, presence.id])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <FilterBar>
        <Select id={`filter${kind.label}HouseActive`} label="Active" placeholder="All" clearable searchable={false} options={[...ACTIVE_OPTIONS]} value={active} onChange={handleActiveChange} />
        <Show when={canWrite}>
          <FilterAction>
            <Button id={`btnAdd${kind.label}House`} startIcon={<Icon as={Plus} />} onClick={() => { void navigate(congregationRecordPath(kind, 'house', 'add'), { state: toRecordState(presence.id) }) }}>Add House</Button>
          </FilterAction>
        </Show>
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={kind.title}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id={`tbl${kind.label}Houses`}
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName={`${kind.exportFileName}-houses`}
        emptyTitle="No Houses Found"
        emptyDescription={canWrite ? 'Try a different search, or add the first house.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id={`dlgDelete${kind.label}House`}
        open={toDelete !== null}
        title="Delete House"
        message="Are you sure to delete this House? This cannot be undone."
        recordName={toDelete?.name}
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

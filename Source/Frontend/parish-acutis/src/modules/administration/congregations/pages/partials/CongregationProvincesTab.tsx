import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Row, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { joinFilled } from '@app/utilities/valueConvert'
import { loadAllProvinces, useDeleteProvince, useProvinceList } from '../../hooks/useCongregations'
import type { ProvinceListQuery, ProvinceSummary } from '../../types/Congregation.types'
import { CONGREGATION_PATHS } from '../../utils/congregationUtils'

const PAGE_TITLE = 'Congregation Details'

/** The Provinces tab of a saved congregation: paged on the server (sort keys `name`, `city`, `provincialSuperior`, `isActive`); a province a diocese or an active portal user uses (the API's `inUse`) cannot be deleted. */
export default function CongregationProvincesTab({ congregationId, canWrite }: { congregationId: number; canWrite: boolean }) {
  //#region Hooks
  const navigate = useNavigate()
  const remove = useDeleteProvince()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [deleteId, setDeleteId] = useState<number | null>(null)
  //#endregion

  //#region Functions
  const query: ProvinceListQuery = {
    congregationId,
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
  }
  const { data, isLoading, isFetching, error } = useProvinceList(query)
  //#endregion

  //#region Handlers
  const handleConfirmDelete = () => {
    if (deleteId === null) return
    const lastOnPage = data?.items.length === 1 && state.pageIndex > 0
    remove.mutate(deleteId, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setDeleteId(null)
        if (lastOnPage) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setDeleteId(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ProvinceSummary>[]>(() => [
    { id: 'name', header: 'Province', accessorKey: 'name' },
    { id: 'city', header: 'Location', accessorFn: (row) => joinFilled([row.city, row.stateName, row.countryName]) },
    { id: 'provincialSuperior', header: 'Provincial Superior', accessorFn: (row) => row.provincialSuperior ?? '' },
    { id: 'contact', header: 'Contact', accessorFn: (row) => joinFilled([row.email, row.phone]), enableSorting: false },
    {
      id: 'isActive',
      header: 'Active',
      accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive'),
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{row.original.isActive ? 'Active' : 'Inactive'}</Badge>,
    },
    actionsColumn<ProvinceSummary>((row) => [
      { key: 'edit', id: 'menuItemEditProvince', label: canWrite ? 'Edit' : 'View', icon: <Icon as={canWrite ? Pencil : Eye} />, onSelect: () => { void navigate(CONGREGATION_PATHS.editProvince, { state: { congregationId, id: row.id } }) } },
      ...(canWrite
        ? [{ key: 'delete', id: 'menuItemDeleteProvince', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, disabled: row.inUse, onSelect: () => { setDeleteId(row.id) } }]
        : []),
    ]),
  ], [navigate, canWrite, congregationId])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={canWrite}>
        <Row justify="end">
          <Button id="btnAddProvince" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(CONGREGATION_PATHS.addProvince, { state: { congregationId } }) }}>Add Province</Button>
        </Row>
      </Show>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblProvinces"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="congregation-provinces"
        exportAll={{ load: () => loadAllProvinces(query), onError: (e) => { notify.failure(PAGE_TITLE, e) } }}
        emptyTitle="No Provinces Found"
        emptyDescription={canWrite ? 'Add the first province of this congregation.' : 'This congregation has no provinces.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteProvince"
        open={deleteId !== null}
        title="Delete Province"
        message="Are you sure to delete this Province? This cannot be undone."
        recordName={data?.items.find((row) => row.id === deleteId)?.name}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={handleConfirmDelete}
        onCancel={() => { setDeleteId(null) }}
      />
    </Stack>
  )
  //#endregion
}

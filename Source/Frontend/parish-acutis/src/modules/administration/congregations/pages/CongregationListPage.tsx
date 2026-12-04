import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { loadAllCongregations, useCongregationList, useDeleteCongregation } from '../hooks/useCongregations'
import type { CongregationListQuery, CongregationSummary } from '../types/Congregation.types'
import { CONGREGATION_PATHS, CONGREGATION_RIGHT_OPTIONS, CONGREGATION_TYPE_OPTIONS, canonicalRightLabel, congregationTypeLabel } from '../utils/congregationUtils'

const PAGE_TITLE = 'Congregations'

/**
 * The global congregation master (Religious Congregations RC2): paged, sorted and searched on the server, with the type and right filters.
 * The column ids are the sort keys the API whitelists (`name`, `abbreviation`, `type`, `right`, `dioceses`). A congregation that a diocese
 * or a province or an active portal user uses (the API's `inUse`) cannot be deleted.
 */
export default function CongregationListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(CONGREGATION_PATHS.list)
  const remove = useDeleteCongregation()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [congregationType, setCongregationType] = useState<string | null>(null)
  const [canonicalRight, setCanonicalRight] = useState<string | null>(null)
  const [deleteId, setDeleteId] = useState<number | null>(null)
  //#endregion

  //#region Functions
  const query: CongregationListQuery = {
    pageNumber: state.pageIndex + 1,
    pageSize: state.pageSize,
    search: state.search || undefined,
    sortBy: state.sorting[0]?.id,
    sortDescending: state.sorting[0]?.desc,
    congregationType: toPositiveInt(congregationType),
    canonicalRight: toPositiveInt(canonicalRight),
  }
  const { data, isLoading, isFetching, error } = useCongregationList(query)
  //#endregion

  //#region Handlers
  const handleTypeChange = (value: string | null) => {
    setCongregationType(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const handleRightChange = (value: string | null) => {
    setCanonicalRight(value)
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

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
  const columns = useMemo<ColumnDef<CongregationSummary>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'abbreviation', header: 'Abbreviation', accessorFn: (row) => row.abbreviation ?? '' },
    { id: 'type', header: 'Type', accessorFn: (row) => congregationTypeLabel(row.congregationType) },
    { id: 'right', header: 'Canonical Right', accessorFn: (row) => canonicalRightLabel(row.canonicalRight) },
    { id: 'dioceses', header: 'Dioceses', accessorKey: 'dioceseCount' },
    {
      id: 'isActive',
      header: 'Active',
      accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive'),
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{row.original.isActive ? 'Active' : 'Inactive'}</Badge>,
      enableSorting: false,
    },
    actionsColumn<CongregationSummary>((row) => [
      { key: 'edit', id: 'menuItemEditCongregation', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={access.canWrite ? Pencil : Eye} />, onSelect: () => { void navigate(CONGREGATION_PATHS.edit, { state: { id: row.id } }) } },
      ...(access.canWrite
        ? [{ key: 'delete', id: 'menuItemDeleteCongregation', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, disabled: row.inUse, onSelect: () => { setDeleteId(row.id) } }]
        : []),
    ]),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite ? <Button id="btnAddCongregation" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(CONGREGATION_PATHS.add) }}>Add Congregation</Button> : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <FilterBar>
        <Select id="filterCongregationType" label="Type" placeholder="All Types" value={congregationType} options={[...CONGREGATION_TYPE_OPTIONS]} searchable={false} onChange={handleTypeChange} />
        <Select id="filterCanonicalRight" label="Canonical Right" placeholder="All Rights" value={canonicalRight} options={[...CONGREGATION_RIGHT_OPTIONS]} searchable={false} onChange={handleRightChange} />
      </FilterBar>
      <DataTable
        id="tblCongregations"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="congregations"
        emptyTitle="No Congregations Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first congregation.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
        exportAll={{ load: () => loadAllCongregations(query), onError: (e) => { notify.failure(PAGE_TITLE, e) } }}
      />
      <ConfirmDialog
        id="dlgDeleteCongregation"
        open={deleteId !== null}
        title="Delete Congregation"
        message="Are you sure to delete this Congregation from the master? This cannot be undone."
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

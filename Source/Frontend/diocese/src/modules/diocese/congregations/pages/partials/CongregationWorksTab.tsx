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
import { useCongregationWorkOptions, useCongregationWorks, useDeleteCongregationWork } from '../../hooks/useCongregationDetails'
import type { CongregationDetailTabProps, CongregationWorkSummary } from '../../types/Congregation.types'
import { ACTIVE_OPTIONS, congregationRecordPath, toLookupOptions, toRecordState, toWorkQuery } from '../../utils/congregationUtils'

/**
 * The Works tab (RC5): the works of the congregation in the diocese (schools, hospitals, retreat houses, ...) with the Head (the current Principal or Administrator assigned to the
 * work), paged, sorted and searched on the server, with Active and Type filters, Add Work and Edit (the work form page), and Delete (refused by the API while current assignments
 * point at the work).
 */
export function CongregationWorksTab({ kind, presence, canWrite }: CongregationDetailTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  const remove = useDeleteCongregationWork(kind)
  const options = useCongregationWorkOptions(kind)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [active, setActive] = useState<string | null>(null)
  const [workType, setWorkType] = useState<string | null>(null)
  const [toDelete, setToDelete] = useState<CongregationWorkSummary | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useCongregationWorks(kind, toWorkQuery(presence.id, state, active, workType))
  //#endregion

  //#region Handlers
  const handleActiveChange = (value: string | null) => {
    setActive(value)
    setState({ ...state, pageIndex: 0 })
  }

  const handleWorkTypeChange = (value: string | null) => {
    setWorkType(value)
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
  const columns = useMemo<ColumnDef<CongregationWorkSummary>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'type', header: 'Type', accessorKey: 'workTypeName' },
    { id: 'parish', header: 'Parish', accessorFn: (row) => row.parishName ?? '-' },
    { id: 'head', header: 'Head', accessorFn: (row) => row.headName ?? '-', enableSorting: false },
    { id: 'city', header: 'City', accessorFn: (row) => row.city ?? '-' },
    { id: 'startedOn', header: 'Started On', accessorFn: (row) => formatDate(row.startedOn) },
    {
      id: 'active',
      header: 'Active',
      accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive'),
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{row.original.isActive ? 'Active' : 'Inactive'}</Badge>,
    },
    actionsColumn<CongregationWorkSummary>((row) => (canWrite
      ? [
          { key: 'edit', id: `menuItemEdit${kind.label}Work`, label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(congregationRecordPath(kind, 'work', 'edit'), { state: toRecordState(presence.id, undefined, { id: row.id }) }) } },
          { key: 'delete', id: `menuItemDelete${kind.label}Work`, label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { setToDelete(row) } },
        ]
      : [{ key: 'view', id: `menuItemView${kind.label}Work`, label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(congregationRecordPath(kind, 'work', 'edit'), { state: toRecordState(presence.id, undefined, { id: row.id }) }) } }])),
  ], [canWrite, kind, navigate, presence.id])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <FilterBar>
        <Select id={`filter${kind.label}WorkActive`} label="Active" placeholder="All" clearable searchable={false} options={[...ACTIVE_OPTIONS]} value={active} onChange={handleActiveChange} />
        <Select
          id={`filter${kind.label}WorkType`}
          label="Type"
          placeholder="All"
          clearable
          searchable={false}
          options={toLookupOptions(options.data?.workTypes ?? [])}
          loading={options.isFetching}
          value={workType}
          onChange={handleWorkTypeChange}
        />
        <Show when={canWrite}>
          <FilterAction>
            <Button id={`btnAdd${kind.label}Work`} startIcon={<Icon as={Plus} />} onClick={() => { void navigate(congregationRecordPath(kind, 'work', 'add'), { state: toRecordState(presence.id) }) }}>Add Work</Button>
          </FilterAction>
        </Show>
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={kind.title}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id={`tbl${kind.label}Works`}
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName={`${kind.exportFileName}-works`}
        emptyTitle="No Works Found"
        emptyDescription={canWrite ? 'Try a different search, or add the first work.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id={`dlgDelete${kind.label}Work`}
        open={toDelete !== null}
        title="Delete Work"
        message="Are you sure to delete this Work? This cannot be undone."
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

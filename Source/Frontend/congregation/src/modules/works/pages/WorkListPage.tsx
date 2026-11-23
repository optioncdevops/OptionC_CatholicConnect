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
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteWork, useWorkOptions, useWorkPresences, useWorks } from '../hooks/useWorks'
import type { WorkSummary } from '../types/Work.types'
import { ACTIVE_OPTIONS, toLookupOptions, toPresenceOptions, toWorkQuery } from '../utils/workUtils'
import { WorkFormModal } from './partials/WorkFormModal'

const PAGE_TITLE = 'Works'

/** The dialog state of the page: closed, adding a work or editing one. */
type WorkDialog = { mode: 'closed' } | { mode: 'add' } | { mode: 'edit'; id: number }

/**
 * Works: the works of the congregation in every diocese of the scope (`Work/GetWorks`, Provincial only): Name, Type, Diocese, Parish, Head, Started On,
 * Active, paged, sorted and searched on the server, with the Diocese, Type and Active filters, Add Work, Edit and Delete.
 */
export default function WorkListPage() {
  //#region Hooks
  const access = useFeatureAccess(PORTAL_PATHS.works)
  const presences = useWorkPresences()
  const types = useWorkOptions(undefined, '')
  const remove = useDeleteWork()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [presenceId, setPresenceId] = useState<string | null>(null)
  const [workTypeId, setWorkTypeId] = useState<string | null>(null)
  const [active, setActive] = useState<string | null>(null)
  const [dialog, setDialog] = useState<WorkDialog>({ mode: 'closed' })
  const [toDelete, setToDelete] = useState<WorkSummary | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error } = useWorks(toWorkQuery(state, presenceId, workTypeId, active))
  //#endregion

  //#region Handlers
  const resetPage = () => { setState({ ...state, pageIndex: 0 }) }

  const handleConfirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<WorkSummary>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'workType', header: 'Type', accessorKey: 'workTypeName' },
    { id: 'diocese', header: 'Diocese', accessorKey: 'dioceseName' },
    { id: 'parish', header: 'Parish', accessorFn: (row) => row.parishName ?? '-' },
    { id: 'head', header: 'Head', accessorFn: (row) => row.headName ?? '-', enableSorting: false },
    { id: 'startedOn', header: 'Started On', accessorFn: (row) => formatDate(row.startedOn) },
    {
      id: 'active',
      header: 'Active',
      accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive'),
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{row.original.isActive ? 'Active' : 'Inactive'}</Badge>,
    },
    ...(access.canWrite
      ? [actionsColumn<WorkSummary>((row) => [
          { key: 'edit', id: 'menuItemEditWork', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { setDialog({ mode: 'edit', id: row.id }) } },
          { key: 'delete', id: 'menuItemDeleteWork', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ])]
      : []),
  ], [access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite ? <Button id="btnAddWork" startIcon={<Icon as={Plus} />} onClick={() => { setDialog({ mode: 'add' }) }}>Add Work</Button> : undefined}
      />
      <FilterBar>
        <Select id="filterWorkDiocese" label="Diocese" placeholder="All" clearable options={toPresenceOptions(presences.data ?? [])} value={presenceId} onChange={(value) => { setPresenceId(value); resetPage() }} loading={presences.isFetching} />
        <Select id="filterWorkType" label="Type" placeholder="All" clearable searchable={false} options={toLookupOptions(types.data?.workTypes ?? [])} value={workTypeId} onChange={(value) => { setWorkTypeId(value); resetPage() }} loading={types.isFetching} />
        <Select id="filterWorkActive" label="Active" placeholder="All" clearable searchable={false} options={[...ACTIVE_OPTIONS]} value={active} onChange={(value) => { setActive(value); resetPage() }} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblWorks"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by work name..."
        exportFileName="works"
        emptyTitle="No Works Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first work.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <Show when={dialog.mode !== 'closed'}>
        <WorkFormModal pageTitle={PAGE_TITLE} workId={dialog.mode === 'edit' ? dialog.id : undefined} presences={presences.data ?? []} onClose={() => { setDialog({ mode: 'closed' }) }} />
      </Show>
      <ConfirmDialog
        id="dlgDeleteWork"
        open={toDelete !== null}
        title="Delete Work"
        message={`Delete ${toDelete ? toDelete.name : 'This Work'}? This Cannot Be Undone.`}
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

import { useMemo, useState } from 'react'
import { CalendarDays, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteProgram, usePrograms } from '../hooks/usePrograms'
import type { ProgramRow } from '../types/Program.types'
import { programStatusText, programStatusTone, toProgramQuery } from '../utils/programUtils'

const PAGE_TITLE = 'Programs'

/**
 * Programs (legacy "Program Details"): the programs of the signed-in user's parish, paged, searched (prefix of the name) and sorted on the server (the column
 * ids are the sort keys the API whitelists: `name`, `establishedOn`, `status`).
 */
export default function ProgramListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/programs')
  const remove = useDeleteProgram()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<ProgramRow | null>(null)
  const { data, isLoading, isFetching, error } = usePrograms(toProgramQuery(state))
  //#endregion

  //#region Handlers
  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete(null)
        if (data?.items.length === 1 && state.pageIndex > 0) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ProgramRow>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'establishedOn', header: 'Establishment Date', accessorFn: (row) => formatDate(row.establishedOn) },
    { id: 'vision', header: 'Vision', accessorFn: (row) => row.vision ?? '-', enableSorting: false },
    { id: 'mission', header: 'Mission', accessorFn: (row) => row.mission ?? '-', enableSorting: false },
    { id: 'status', header: 'Status', accessorFn: (row) => programStatusText(row.status), cell: ({ row }) => (
      <Badge tone={programStatusTone(row.original.status)} dot>{programStatusText(row.original.status)}</Badge>
    ) },
    actionsColumn<ProgramRow>((row) => [
      { key: 'edit', id: access.canWrite ? 'menuItemEditProgram' : 'menuItemViewProgram', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-program', { state: { id: row.id } }) } },
      { key: 'activities', id: 'menuItemProgramActivities', label: 'Activities', icon: <Icon as={CalendarDays} />, onSelect: () => { void navigate('/parent-activities', { state: { kind: 'program', parentId: row.id } }) } },
      ...(access.canWrite
        ? [{ key: 'delete', id: 'menuItemDeleteProgram', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]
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
        actions={
          <Show when={access.canWrite}>
            <Button id="btnAddProgram" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-program') }}>Add Program</Button>
          </Show>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblPrograms"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={(row) => { void navigate('/edit-program', { state: { id: row.id } }) }}
        loading={isLoading || isFetching}
        exportFileName="programs"
        emptyTitle="No Programs Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first program.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteProgram"
        open={toDelete !== null}
        title="Delete Program"
        message="Are you sure to delete this Program? Its activities are deleted too. This cannot be undone."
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

import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteProgram, useProgramList } from '../hooks/usePrograms'
import type { ProgramSummary } from '../types/Program.types'
import { toMinistryQuery } from '../utils/ministryUtils'
import { PROGRAM_PATHS, PROGRAM_TITLE, programStatusLabel, programStatusTone } from '../utils/programUtils'

/** The list of programs (legacy `view-program-details`): paged, sorted and searched on the server. */
export default function ProgramListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(PROGRAM_PATHS.list)
  const remove = useDeleteProgram()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<ProgramSummary | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error, refetch } = useProgramList(toMinistryQuery(state))
  //#endregion

  //#region Handlers
  const handleConfirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(PROGRAM_TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(PROGRAM_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<ProgramSummary>[]>(() => [
    { id: 'name', header: 'Program', accessorKey: 'name' },
    { id: 'establishedOn', header: 'Establishment Date', accessorFn: (program) => formatDate(program.establishedOn) },
    {
      id: 'status',
      header: 'Status',
      accessorFn: (program) => programStatusLabel(program.status),
      cell: ({ row }) => <Badge tone={programStatusTone(row.original.status)} dot>{programStatusLabel(row.original.status)}</Badge>,
    },
    actionsColumn<ProgramSummary>((program) => [
          { key: 'edit', id: access.canWrite ? 'menuItemEditProgram' : 'menuItemViewProgram', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={access.canWrite ? Pencil : Eye} />, onSelect: () => { void navigate(PROGRAM_PATHS.edit, { state: { id: program.id } }) } },
          ...(access.canWrite ? [
            { key: 'delete', id: 'menuItemDeleteProgram', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(program) } }
          ] : []),
        ], (program) => program.name),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PROGRAM_TITLE}
        actions={access.canWrite ? (
          <Button id="btnAddProgram" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(PROGRAM_PATHS.add) }}>Add Program</Button>
        ) : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={PROGRAM_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblPrograms"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        searchPlaceholder="Search by name..."
        exportFileName="program-details"
        onRowClick={(row) => { void navigate(PROGRAM_PATHS.edit, { state: { id: row.id } }) }}
        emptyTitle="No Programs Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first program.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteProgram"
        open={toDelete !== null}
        title="Delete Program"
        message={`Delete ${toDelete?.name ?? 'This Program'}? This Cannot Be Undone.`}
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

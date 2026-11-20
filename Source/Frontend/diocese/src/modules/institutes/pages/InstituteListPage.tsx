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
import { useDeleteInstitute, useInstituteList } from '../hooks/useInstitutes'
import type { Institute } from '../types/Institute.types'
import { INSTITUTE_PATHS, manageByLabel, statusLabel, toInstituteQuery } from '../utils/instituteUtils'

const PAGE_TITLE = 'Institute Details'

/** The institutes of the diocese (legacy `/institute`): paged, sorted and searched on the server. */
export default function InstituteListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(INSTITUTE_PATHS.list)
  const remove = useDeleteInstitute()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<Institute | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error, refetch } = useInstituteList(toInstituteQuery(state))
  //#endregion

  //#region Handlers
  const handleConfirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setToDelete(null) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<Institute>[]>(() => [
    { id: 'code', header: 'Institute Id', accessorKey: 'code' },
    { id: 'name', header: 'Institute Name', accessorKey: 'name' },
    { id: 'manageBy', header: 'Manage By', accessorFn: (institute) => manageByLabel(institute.manageBy) },
    {
      id: 'isActive',
      header: 'Status',
      accessorFn: (institute) => statusLabel(institute.isActive),
      cell: ({ row }) => <Badge tone={row.original.isActive ? 'success' : 'neutral'} dot>{statusLabel(row.original.isActive)}</Badge>,
    },
    actionsColumn<Institute>((institute) => access.canWrite
      ? [
          { key: 'edit', id: 'menuItemEditInstitute', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(INSTITUTE_PATHS.edit, { state: { id: institute.id } }) } },
          { key: 'delete', id: 'menuItemDeleteInstitute', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { setToDelete(institute) } },
        ]
      : [
          { key: 'view', id: 'menuItemViewInstitute', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(INSTITUTE_PATHS.edit, { state: { id: institute.id } }) } },
        ], (institute) => institute.name),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite ? (
          <Button id="btnAddInstitute" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(INSTITUTE_PATHS.add) }}>Add Institute</Button>
        ) : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblInstitutes"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by name or id..."
        exportFileName="institute-details"
        onRowClick={(row) => { void navigate(INSTITUTE_PATHS.edit, { state: { id: row.id } }) }}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        emptyTitle="No Institutes Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first institute.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteInstitute"
        open={toDelete !== null}
        title="Delete Institute"
        message={`Delete ${toDelete?.name ?? 'This Institute'}? This Cannot Be Undone.`}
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

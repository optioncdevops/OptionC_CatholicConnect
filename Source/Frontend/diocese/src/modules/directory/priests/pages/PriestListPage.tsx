import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { joinFilled } from '@app/utilities/valueConvert'
import { formatPhoneDisplay } from '@app/utilities/inputFormat'
import { useDeletePriest, usePriestList } from '../hooks/usePriests'
import type { PriestSummary } from '../types/Priest.types'
import { PRIEST_PATHS, priestRoleText, toPriestQuery } from '../utils/priestUtils'

const PAGE_TITLE = 'Pastors Details'

/** The list opens sorted by first name (the order the API returns with no sort), so the First Name header shows the active sort and its direction. */
const FIRST_NAME_SORT: TableState = { ...INITIAL_TABLE_STATE, sorting: [{ id: 'firstName', desc: false }] }

/** The pastors of the diocese (legacy `/priests`): bishop, pastors, associate and assistant pastors, paged, sorted and searched on the server. */
export default function PriestListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(PRIEST_PATHS.list)
  const remove = useDeletePriest()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(FIRST_NAME_SORT)
  const [toDelete, setToDelete] = useState<PriestSummary | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error, refetch } = usePriestList(toPriestQuery(state))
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
  const columns = useMemo<ColumnDef<PriestSummary>[]>(() => [
    { id: 'firstName', header: 'First Name', accessorKey: 'firstName' },
    { id: 'lastName', header: 'Last Name', accessorFn: (priest) => priest.lastName ?? '-' },
    { id: 'parishName', header: 'Current Parish', accessorFn: (priest) => priest.parishName ?? '-' },
    { id: 'roleName', header: 'Role', accessorFn: priestRoleText },
    { id: 'designationName', header: 'Designation', accessorFn: (priest) => priest.designationName ?? '-' },
    { id: 'congregation', header: 'Congregation', accessorFn: (priest) => priest.congregationAbbreviation ?? priest.congregationName ?? 'Diocesan', enableSorting: false },
    { id: 'email', header: 'Email', accessorFn: (priest) => priest.contactEmail ?? priest.email },
    { id: 'mobile', header: 'Mobile Number', accessorFn: (priest) => formatPhoneDisplay(priest.mobile) || '-' },
    actionsColumn<PriestSummary>((priest) => [
          { key: 'edit', id: access.canWrite ? 'menuItemEditPriest' : 'menuItemViewPriest', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={access.canWrite ? Pencil : Eye} />, onSelect: () => { void navigate(PRIEST_PATHS.edit, { state: { id: priest.id } }) } },
          ...(access.canWrite ? [
            { key: 'delete', id: 'menuItemDeletePriest', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, disabled: priest.isReferred, onSelect: () => { setToDelete(priest) } }
          ] : []),
        ], (priest) => joinFilled([priest.firstName, priest.lastName], ' ')),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite ? (
          <Button id="btnAddPriest" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(PRIEST_PATHS.add) }}>Add Pastor</Button>
        ) : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblPriests"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        exportFileName="pastors-details"
        onRowClick={(row) => { void navigate(PRIEST_PATHS.edit, { state: { id: row.id } }) }}
        emptyTitle="No Pastors Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first pastor.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeletePriest"
        open={toDelete !== null}
        title="Delete Pastor"
        message="Are you sure to delete this Pastor? This cannot be undone."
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

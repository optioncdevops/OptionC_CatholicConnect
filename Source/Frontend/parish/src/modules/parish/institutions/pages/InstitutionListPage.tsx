import { useMemo, useState } from 'react'
import { Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteInstitution, useInstitutions } from '../hooks/useInstitutions'
import type { InstitutionRow } from '../types/Institution.types'
import { managedByText, toInstitutionQuery } from '../utils/institutionUtils'

const PAGE_TITLE = 'Institutions'

/**
 * Institutions (legacy `institutions`, "Institutions Details"): the schools, hospitals and similar bodies of the signed-in user's parish, paged, searched
 * (prefix of the name or the id) and sorted on the server (the column ids are the sort keys the API whitelists: `code`, `name`, `managedBy`,
 * `establishedOn`, `city`). A delete removes the office bearers with the institution.
 */
export default function InstitutionListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/institutions')
  const remove = useDeleteInstitution()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<InstitutionRow | null>(null)
  const { data, isLoading, isFetching, error } = useInstitutions(toInstitutionQuery(state))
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
  const columns = useMemo<ColumnDef<InstitutionRow>[]>(() => [
    { id: 'code', header: 'Institution Id', accessorKey: 'code' },
    { id: 'name', header: 'Institution Name', accessorKey: 'name' },
    { id: 'managedBy', header: 'Managed By', accessorFn: (row) => managedByText(row.isManagedByParish) },
    { id: 'establishedOn', header: 'Establishment Date', accessorFn: (row) => formatDate(row.establishedOn) },
    { id: 'mobile', header: 'Mobile Number', accessorKey: 'mobile', enableSorting: false },
    { id: 'city', header: 'City', accessorKey: 'city' },
    { id: 'members', header: 'Active Members', accessorKey: 'activeMemberCount', enableSorting: false },
    actionsColumn<InstitutionRow>((row) => [
      { key: 'edit', id: access.canWrite ? 'menuItemEditInstitution' : 'menuItemViewInstitution', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-institution', { state: { id: row.id } }) } },
      ...(access.canWrite
        ? [{ key: 'delete', id: 'menuItemDeleteInstitution', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]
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
            <Button id="btnAddInstitution" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-institution') }}>Add Institution</Button>
          </Show>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblInstitutions"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={(row) => { void navigate('/edit-institution', { state: { id: row.id } }) }}
        loading={isLoading || isFetching}
        exportFileName="institutions"
        emptyTitle="No Institutions Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first institution.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteInstitution"
        open={toDelete !== null}
        title="Delete Institution"
        message={toDelete ? `${toDelete.name} Will Be Deleted With Its Office Bearers. This Cannot Be Undone.` : ''}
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

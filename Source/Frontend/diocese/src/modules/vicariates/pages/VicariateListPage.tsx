import { useMemo, useState } from 'react'
import { Eye, Pencil, Plus, Trash2, Upload } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteVicariate, useVicariateList } from '../hooks/useVicariates'
import type { VicariateSummary } from '../types/Vicariate.types'
import { VICARIATE_PATHS, toVicariateQuery } from '../utils/vicariateUtils'

const PAGE_TITLE = 'Vicariate Details'

/** The vicariates of the diocese (legacy `/vicariate-details`): paged, sorted and searched on the server. */
export default function VicariateListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(VICARIATE_PATHS.list)
  const remove = useDeleteVicariate()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<VicariateSummary | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error, refetch } = useVicariateList(toVicariateQuery(state))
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
  const columns = useMemo<ColumnDef<VicariateSummary>[]>(() => [
    { id: 'code', header: 'Id', accessorKey: 'code' },
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'vicarName', header: 'Vicar General', accessorFn: (vicariate) => vicariate.vicarName ?? '-' },
    { id: 'establishedOn', header: 'Establishment Date', accessorFn: (vicariate) => formatDate(vicariate.establishedOn) },
    { id: 'email', header: 'Email', accessorKey: 'email' },
    actionsColumn<VicariateSummary>((vicariate) => access.canWrite
      ? [
          { key: 'edit', id: 'menuItemEditVicariate', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(VICARIATE_PATHS.edit, { state: { id: vicariate.id } }) } },
          { key: 'delete', id: 'menuItemDeleteVicariate', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger', onSelect: () => { setToDelete(vicariate) } },
        ]
      : [
          { key: 'view', id: 'menuItemViewVicariate', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(VICARIATE_PATHS.edit, { state: { id: vicariate.id } }) } },
        ], (vicariate) => vicariate.name),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite ? (
          <Row gap={2}>
            <Button id="btnImportVicariates" variant="outline" startIcon={<Icon as={Upload} />} onClick={() => { void navigate(VICARIATE_PATHS.import) }}>Import</Button>
            <Button id="btnAddVicariate" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(VICARIATE_PATHS.add) }}>Add Vicariate</Button>
          </Row>
        ) : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblVicariates"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        searchPlaceholder="Search by name or id..."
        exportFileName="vicariate-details"
        onRowClick={(row) => { void navigate(VICARIATE_PATHS.edit, { state: { id: row.id } }) }}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        emptyTitle="No Vicariates Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first vicariate.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteVicariate"
        open={toDelete !== null}
        title="Delete Vicariate"
        message={`Delete ${toDelete?.name ?? 'This Vicariate'}? This Cannot Be Undone.`}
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

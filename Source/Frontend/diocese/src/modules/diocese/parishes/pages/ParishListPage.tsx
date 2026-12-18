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
import { formatPhoneDisplay } from '@app/utilities/inputFormat'
import { useDeleteParish, useParishList } from '../hooks/useParishes'
import type { ParishSummary } from '../types/Parish.types'
import { PARISH_PATHS, parishAddressLines, parishStateName, toParishQuery } from '../utils/parishUtils'

const PAGE_TITLE = 'Parish Details'

/** The parishes of the diocese (legacy `/parish-details`): paged, sorted and searched on the server; View opens the profile. */
export default function ParishListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(PARISH_PATHS.list)
  const remove = useDeleteParish()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<ParishSummary | null>(null)
  //#endregion

  //#region Functions
  const { data, isLoading, isFetching, error, refetch } = useParishList(toParishQuery(state))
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
  const columns = useMemo<ColumnDef<ParishSummary>[]>(() => [
    { id: 'code', header: 'Parish Id', accessorKey: 'code' },
    { id: 'name', header: 'Parish Name', accessorKey: 'name' },
    { id: 'patron', header: 'Patron', accessorKey: 'patron' },
    { id: 'vicariateName', header: 'Deanery', accessorFn: (parish) => parish.vicariateName ?? '-' },
    { id: 'establishedOn', header: 'Establishment Date', accessorFn: (parish) => formatDate(parish.establishedOn) },
    { id: 'pastorName', header: 'Parish Priest', accessorFn: (parish) => parish.pastorName ?? '-' },
    { id: 'address', header: 'Address', accessorFn: (parish) => parishAddressLines(parish) },
    { id: 'city', header: 'City', accessorKey: 'city' },
    { id: 'stateName', header: 'State', accessorFn: (parish) => parishStateName(parish) },
    { id: 'zipCode', header: 'Zip Code', accessorKey: 'zipCode' },
    { id: 'mobile', header: 'Mobile Number', accessorFn: (parish) => formatPhoneDisplay(parish.mobile), enableSorting: false },
    actionsColumn<ParishSummary>((parish) => [
      { key: 'view', id: 'menuItemViewParish', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(PARISH_PATHS.profile, { state: { id: parish.id } }) } },
      ...(access.canWrite
        ? [
            { key: 'edit', id: 'menuItemEditParish', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate(PARISH_PATHS.edit, { state: { id: parish.id } }) } },
            { key: 'delete', id: 'menuItemDeleteParish', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(parish) } },
          ]
        : []),
    ], (parish) => parish.name),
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
            <Button id="btnImportParishes" variant="outline" startIcon={<Icon as={Upload} />} onClick={() => { void navigate(PARISH_PATHS.import) }}>Import</Button>
            <Button id="btnAddParish" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(PARISH_PATHS.add) }}>Add Parish</Button>
          </Row>
        ) : undefined}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblParishes"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="parish-details"
        onRowClick={(row) => { void navigate(PARISH_PATHS.profile, { state: { id: row.id } }) }}
        error={error ? errorMessage(error) : undefined}
        onRetry={() => { void refetch() }}
        emptyTitle="No Parishes Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first parish.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteParish"
        open={toDelete !== null}
        title="Delete Parish"
        message="Are you sure to delete this Parish? Its administrator login is closed as well. This cannot be undone."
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

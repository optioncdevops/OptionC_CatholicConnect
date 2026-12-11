import { useMemo, useState } from 'react'
import { Copy, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteWorshipService, useWorshipServices } from '../hooks/useWorshipPlanner'
import type { WorshipServiceRow } from '../types/WorshipPlanner.types'
import { timeRange, toWorshipQuery } from '../utils/worshipPlannerUtils'

const PAGE_TITLE = 'Worship Services'

/**
 * Worship Services (legacy `planning-setup`): the services of the parish, paged, searched (prefix of the title) and sorted on the server (`serviceDate`, latest
 * first, `title`); Edit opens the service with its Teams, Schedules and Rehearsals tabs, Copy starts a new service from it (P53).
 */
export default function WorshipServiceListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/worship-services')
  const remove = useDeleteWorshipService()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [toDelete, setToDelete] = useState<WorshipServiceRow | null>(null)
  const { data, isLoading, isFetching, error } = useWorshipServices(toWorshipQuery(state))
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
  const columns = useMemo<ColumnDef<WorshipServiceRow>[]>(() => [
    { id: 'title', header: 'Service Title', accessorKey: 'title' },
    { id: 'serviceDate', header: 'Date Of Service', accessorFn: (row) => formatDate(row.serviceDate) },
    { id: 'time', header: 'Time', accessorFn: (row) => timeRange(row.startsAt, row.endsAt), enableSorting: false },
    { id: 'place', header: 'Place', accessorKey: 'place', enableSorting: false },
    { id: 'isTemplate', header: 'Template', accessorFn: (row) => (row.isTemplate ? 'Yes' : 'No'), enableSorting: false },
    actionsColumn<WorshipServiceRow>((row) => [
      { key: 'edit', id: access.canWrite ? 'menuItemEditWorshipService' : 'menuItemViewWorshipService', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-worship-service', { state: { id: row.id } }) } },
      ...(access.canWrite
        ? [
            { key: 'copy', id: 'menuItemCopyWorshipService', label: 'Copy', icon: <Icon as={Copy} />, onSelect: () => { void navigate('/clone-worship-service', { state: { sourceId: row.id } }) } },
            { key: 'delete', id: 'menuItemDeleteWorshipService', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
          ]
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
            <Button id="btnAddWorshipService" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-worship-service') }}>Add Service</Button>
          </Show>
        }
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <DataTable
        id="tblWorshipServices"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        onRowClick={(row) => { void navigate('/edit-worship-service', { state: { id: row.id } }) }}
        loading={isLoading || isFetching}
        exportFileName="worship-services"
        emptyTitle="No Worship Services Found"
        emptyDescription={access.canWrite ? 'Try a different search, or add the first service.' : 'Try a different search.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgDeleteWorshipService"
        open={toDelete !== null}
        title="Delete Service"
        message="Are you sure to delete this Service? This cannot be undone."
        recordName={toDelete?.title}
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
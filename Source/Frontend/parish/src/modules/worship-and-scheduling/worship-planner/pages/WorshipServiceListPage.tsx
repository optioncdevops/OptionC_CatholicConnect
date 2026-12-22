import { useCallback, useMemo, useState } from 'react'
import { Copy, LayoutDashboard, List, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type RowActionItem, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, TabPanel, Tabs } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { useDeleteWorshipService, useWorshipServices } from '../hooks/useWorshipPlanner'
import type { WorshipServiceListView, WorshipServiceRow } from '../types/WorshipPlanner.types'
import { WORSHIP_SERVICE_LIST_VIEWS, timeRange, toWorshipQuery } from '../utils/worshipPlannerUtils'
import WorshipServiceCardGrid from './partials/WorshipServiceCardGrid'

const PAGE_TITLE = 'Worship Services'

/** The icon of each view tab (F-25). */
const VIEW_ICONS: Readonly<Record<WorshipServiceListView, AppIconComponent>> = { cards: LayoutDashboard, table: List }

/**
 * Worship Services (legacy `planning-setup`): the services of the parish, paged, searched (prefix of the title) and sorted on the server (`serviceDate`, latest
 * first, `title`); Edit opens the service with its Teams, Schedules and Rehearsals tabs, Copy starts a new service from it (P53). Two views share the paging,
 * the search and the sort: Cards (the default, one card per service, `WorshipServiceCardGrid`) and Table (2026-12-22).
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
  const [view, setView] = useState<WorshipServiceListView>('cards')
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
  /** The actions of one service: the table's action column and the card view use the same list. */
  const rowActions = useCallback((row: WorshipServiceRow): RowActionItem[] => [
    { key: 'edit', id: access.canWrite ? 'menuItemEditWorshipService' : 'menuItemViewWorshipService', label: access.canWrite ? 'Edit' : 'View', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-worship-service', { state: { id: row.id } }) } },
    ...(access.canWrite
      ? [
          { key: 'copy', id: 'menuItemCopyWorshipService', label: 'Copy', icon: <Icon as={Copy} />, onSelect: () => { void navigate('/clone-worship-service', { state: { sourceId: row.id } }) } },
          { key: 'delete', id: 'menuItemDeleteWorshipService', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
        ]
      : []),
  ], [navigate, access.canWrite])

  const columns = useMemo<ColumnDef<WorshipServiceRow>[]>(() => [
    { id: 'title', header: 'Service Title', accessorKey: 'title' },
    { id: 'serviceDate', header: 'Date Of Service', accessorFn: (row) => formatDate(row.serviceDate) },
    { id: 'time', header: 'Time', accessorFn: (row) => timeRange(row.startsAt, row.endsAt), enableSorting: false },
    { id: 'place', header: 'Place', accessorKey: 'place', enableSorting: false },
    { id: 'isTemplate', header: 'Template', accessorFn: (row) => (row.isTemplate ? 'Yes' : 'No'), enableSorting: false },
    actionsColumn<WorshipServiceRow>(rowActions),
  ], [rowActions])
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
      <Tabs
        id="tabsWorshipServiceView"
        items={WORSHIP_SERVICE_LIST_VIEWS.map((item) => ({ key: item.key, id: `tabWorshipServiceView${item.label}`, label: item.label, icon: <Icon as={VIEW_ICONS[item.key]} /> }))}
        value={view}
        onChange={setView}
      />
      <TabPanel tabsId="tabsWorshipServiceView" tabKey={view} tabId={`tabWorshipServiceView${view === 'cards' ? 'Cards' : 'Table'}`}>
        {view === 'cards' ? (
          <WorshipServiceCardGrid
            rows={data?.items ?? []}
            total={data?.totalCount ?? 0}
            state={state}
            onStateChange={setState}
            loading={isLoading || isFetching}
            actions={rowActions}
            emptyDescription={access.canWrite ? 'Try a different search, or add the first service.' : 'Try a different search.'}
          />
        ) : (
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
        )}
      </TabPanel>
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
import { useCallback, useMemo, useState } from 'react'
import { Archive, ArchiveRestore, ArrowUpDown, Ban, CircleCheck, Eye, Megaphone, Pencil, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { CommonSwitch, Select } from '@app/components/formControls'
import { FilterBar, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { formatUsDateTime } from '@app/utilities/dateFormat'
import { useDeleteStoreItem, useStoreItemAnnouncement, useStoreItemOptions, useStoreItems, useUpdateStoreItemStatus } from '../../hooks/useVirtualStore'
import type { StoreItemRow } from '../../types/VirtualStore.types'
import { STORE_PATHS, announcementState, emptyStoreItemFilters, lookupOptions, priceText, quantityText, toStoreItemQuery } from '../../utils/virtualStoreUtils'
import { STORE_OPERATION, STORE_PUBLISH_STATUS } from '../../validators/VirtualStore.validator'
import { StoreQuantityGridModal } from './StoreQuantityGridModal'
import { StoreAvailabilityBadge, StorePublishBadge } from './StoreStatusBadges'

export interface StaffItemsTabProps {
  pageTitle: string
  canWrite: boolean
}

/** Every row action (details, edit, active or inactive, announce, archive, delete) shows as an icon; none moves into the "..." menu. */
const MAX_DIRECT_ACTIONS = 6

/** A status change waiting for the confirmation of the staff member (an archive throws the item out of the member list). */
interface PendingArchive {
  ids: number[]
  label: string
}

/**
 * The Items tab of the staff page: the items of the parish bound on the server (search by name, short description or code prefix; filters Category, Status, Publish
 * Status and Not Updated Recently; sorted by name, code, category, quantity, status or last update). A row can be opened (details), edited, made active or inactive,
 * archived, restored, announced or (a Draft that was never published) deleted; the selected rows can be published, unpublished,
 * archived or have their quantities changed in one grid; the list prints and exports with the filters applied.
 */
export function StaffItemsTab({ pageTitle, canWrite }: StaffItemsTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  const options = useStoreItemOptions()
  const { mutate: changeStatus, isPending: statusPending } = useUpdateStoreItemStatus()
  const remove = useDeleteStoreItem()
  const { mutate: readAnnouncement } = useStoreItemAnnouncement()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState(emptyStoreItemFilters)
  const [gridRows, setGridRows] = useState<StoreItemRow[]>([])
  const [toArchive, setToArchive] = useState<PendingArchive | null>(null)
  const [toDelete, setToDelete] = useState<StoreItemRow | null>(null)
  const query = toStoreItemQuery(filters, state)
  const { data, isLoading, isFetching, error } = useStoreItems(query)
  //#endregion

  //#region Handlers
  const changeFilters = (patch: Partial<typeof filters>) => {
    setFilters((current) => ({ ...current, ...patch }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const runStatus = useCallback((ids: number[], operation: number) => {
    changeStatus({ ids, operation }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToArchive(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToArchive(null) },
    })
  }, [changeStatus, pageTitle])

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        setToDelete(null)
        if (data?.items.length === 1 && state.pageIndex > 0) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }

  const openAnnouncement = useCallback((row: StoreItemRow) => {
    readAnnouncement(row.id, {
      onSuccess: (result) => { void navigate(STORE_PATHS.announcement, { state: announcementState(result.data.title, result.data.text) }) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }, [readAnnouncement, navigate, pageTitle])

  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StoreItemRow>[]>(() => [
    { id: 'name', header: 'Item Name', accessorKey: 'name' },
    { id: 'code', header: 'Item Code', accessorFn: (row) => row.code ?? '-' },
    { id: 'category', header: 'Category', accessorKey: 'categoryName' },
    { id: 'quantity', header: 'Quantity Available', accessorFn: (row) => quantityText(row.quantity, row.unitName) },
    { id: 'price', header: 'Price', enableSorting: false, accessorFn: (row) => (row.price === null ? 'No Price' : priceText(row.price, null)) },
    { id: 'status', header: 'Availability', accessorFn: (row) => row.availabilityId, cell: ({ row }) => <StoreAvailabilityBadge availabilityId={row.original.availabilityId} /> },
    { id: 'publishStatus', header: 'Status', accessorFn: (row) => row.publishStatus, cell: ({ row }) => <StorePublishBadge publishStatus={row.original.publishStatus} />, enableSorting: false },
    { id: 'updated', header: 'Last Updated', accessorFn: (row) => formatUsDateTime(row.lastUpdated) },
    actionsColumn<StoreItemRow>((row) => {
      const archived = row.publishStatus === STORE_PUBLISH_STATUS.archived
      const published = row.publishStatus === STORE_PUBLISH_STATUS.published
      const view = { key: 'view', id: 'menuItemViewStoreItem', label: 'View Details', icon: <Icon as={Eye} />, onSelect: () => { void navigate(STORE_PATHS.itemDetails, { state: { id: row.id } }) } }
      if (!canWrite) return [view]
      return [
        view,
        ...(archived
          ? [{ key: 'restore', id: 'menuItemRestoreStoreItem', label: 'Restore', icon: <Icon as={ArchiveRestore} />, onSelect: () => { runStatus([row.id], STORE_OPERATION.restore) } }]
          : [
              { key: 'edit', id: 'menuItemEditStoreItem', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-store-item', { state: { id: row.id } }) } },
              published
                ? { key: 'deactivate', id: 'menuItemDeactivateStoreItem', label: 'Make Inactive', icon: <Icon as={Ban} />, onSelect: () => { runStatus([row.id], STORE_OPERATION.unpublish) } }
                : { key: 'activate', id: 'menuItemActivateStoreItem', label: 'Make Active', icon: <Icon as={CircleCheck} />, onSelect: () => { runStatus([row.id], STORE_OPERATION.publish) } },
              ...(published ? [{ key: 'announce', id: 'menuItemAnnounceStoreItem', label: 'Announce', icon: <Icon as={Megaphone} />, onSelect: () => { openAnnouncement(row) } }] : []),
              { key: 'archive', id: 'menuItemArchiveStoreItem', label: 'Archive', icon: <Icon as={Archive} />, onSelect: () => { setToArchive({ ids: [row.id], label: row.name }) } },
            ]),
        ...(row.publishStatus === STORE_PUBLISH_STATUS.draft
          ? [{ key: 'delete', id: 'menuItemDeleteStoreItem', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]
          : []),
      ]
    }, (row) => row.name, MAX_DIRECT_ACTIONS),
  ], [canWrite, navigate, runStatus, openAnnouncement])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error ?? options.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error ?? options.error)}</Alert>
      </Show>
      <FilterBar>
        <Select id="filterStoreItemCategory" label="Category" placeholder="All" value={filters.categoryId} onChange={(value) => { changeFilters({ categoryId: value ?? '' }) }} options={lookupOptions(options.data?.categories ?? [])} />
        <Select id="filterStoreItemAvailability" label="Availability" placeholder="All" value={filters.availabilityId} onChange={(value) => { changeFilters({ availabilityId: value ?? '' }) }} options={lookupOptions(options.data?.availabilities ?? [])} />
        <Select id="filterStoreItemPublishStatus" label="Status" placeholder="Not Archived" value={filters.publishStatus} onChange={(value) => { changeFilters({ publishStatus: value ?? '' }) }} options={lookupOptions(options.data?.publishStatuses ?? [])} hint="Clear the status to show every item that is not archived." />
        <CommonSwitch name="chkStoreStaleOnly" label="Not Updated Recently" checked={filters.staleOnly} onCheckedChange={(checked) => { changeFilters({ staleOnly: checked }) }} />
      </FilterBar>
      <DataTable
        id="tblStoreItems"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        selectable={canWrite}
        bulkActions={(rows) => (
          <Row gap={2} wrap>
            <Button id="btnBulkPublishStoreItems" size="sm" variant="outline" startIcon={<Icon as={CircleCheck} />} loading={statusPending} onClick={() => { runStatus(rows.map((row) => row.id), STORE_OPERATION.publish) }}>Make Active</Button>
            <Button id="btnBulkUnpublishStoreItems" size="sm" variant="outline" startIcon={<Icon as={Ban} />} loading={statusPending} onClick={() => { runStatus(rows.map((row) => row.id), STORE_OPERATION.unpublish) }}>Make Inactive</Button>
            <Button id="btnBulkArchiveStoreItems" size="sm" variant="outline" startIcon={<Icon as={Archive} />} onClick={() => { setToArchive({ ids: rows.map((row) => row.id), label: `${String(rows.length)} Selected Items` }) }}>Archive</Button>
            <Button id="btnBulkQuantitiesStoreItems" size="sm" variant="outline" startIcon={<Icon as={ArrowUpDown} />} onClick={() => { setGridRows(rows) }}>Update Quantities</Button>
          </Row>
        )}
        exportFileName="store-items"
        emptyTitle="No Items Found"
        emptyDescription={canWrite ? 'Try a different search or filter, or add the first item.' : 'There is no item to show.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <StoreQuantityGridModal rows={gridRows} pageTitle={pageTitle} onClose={() => { setGridRows([]) }} />
      <ConfirmDialog
        id="dlgArchiveStoreItems"
        open={toArchive !== null}
        title="Archive Items"
        message={toArchive ? `${toArchive.label} Will Be Archived And Hidden From The Members. You Can Restore Them Later.` : ''}
        confirmLabel="Archive"
        tone="warning"
        loading={statusPending}
        onConfirm={() => { if (toArchive) runStatus(toArchive.ids, STORE_OPERATION.archive) }}
        onCancel={() => { setToArchive(null) }}
      />
      <ConfirmDialog
        id="dlgDeleteStoreItem"
        open={toDelete !== null}
        title="Delete Item"
        message={toDelete ? `${toDelete.name} Will Be Deleted. This Cannot Be Undone.` : ''}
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

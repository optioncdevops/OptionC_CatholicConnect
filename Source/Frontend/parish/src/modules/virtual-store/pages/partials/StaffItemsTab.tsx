import { useCallback, useMemo, useState } from 'react'
import { Archive, ArchiveRestore, Ban, CircleCheck, Eye, Filter, Megaphone, Pencil, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Select } from '@app/components/formControls'
import { FilterAction, FilterBar, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { formatUsDateTime } from '@app/utilities/dateFormat'
import { useDeleteStoreItem, useStoreItemAnnouncement, useStoreItemOptions, useStoreItems, useUpdateStoreItemStatus } from '../../hooks/useVirtualStore'
import type { StoreItemRow } from '../../types/VirtualStore.types'
import { STORE_AVAILABILITY_VIEW, STORE_PATHS, STORE_PUBLISH_VIEW, announcementState, emptyStoreItemFilters, lookupOptions, priceText, toStoreItemQuery } from '../../utils/virtualStoreUtils'
import { STORE_OPERATION, STORE_PUBLISH_STATUS } from '../../validators/VirtualStore.validator'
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

/** A publish, unpublish or restore waiting for the confirmation of the staff member. */
interface PendingChange {
  id: number
  label: string
  operation: number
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
  const [toArchive, setToArchive] = useState<PendingArchive | null>(null)
  const [toChange, setToChange] = useState<PendingChange | null>(null)
  const [toDelete, setToDelete] = useState<StoreItemRow | null>(null)
  const hasFilter = filters.categoryId !== '' || filters.availabilityId !== '' || filters.publishStatus !== '' || filters.featuredOnly || filters.staleOnly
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
      onSuccess: (result) => { notify.result(pageTitle, result); setToArchive(null); setToChange(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToArchive(null); setToChange(null) },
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
    { id: 'quantity', header: 'Quantity Available', accessorKey: 'quantity' },
    { id: 'unit', header: 'Unit', enableSorting: false, accessorFn: (row) => row.unitName ?? '-' },
    { id: 'price', header: 'Price', enableSorting: false, accessorFn: (row) => (row.price === null ? 'No Price' : priceText(row.price, null)) },
    { id: 'status', header: 'Publication Status', accessorFn: (row) => STORE_PUBLISH_VIEW[row.publishStatus]?.label ?? '-', cell: ({ row }) => <StorePublishBadge publishStatus={row.original.publishStatus} /> },
    { id: 'stockStatus', header: 'Stock Status', enableSorting: false, accessorFn: (row) => STORE_AVAILABILITY_VIEW[row.availabilityId]?.label ?? '-', cell: ({ row }) => <StoreAvailabilityBadge availabilityId={row.original.availabilityId} /> },
    { id: 'updated', header: 'Last Updated', accessorFn: (row) => formatUsDateTime(row.lastUpdated) },
    actionsColumn<StoreItemRow>((row) => {
      const archived = row.publishStatus === STORE_PUBLISH_STATUS.archived
      const published = row.publishStatus === STORE_PUBLISH_STATUS.published
      const view = { key: 'view', id: 'menuItemViewStoreItem', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(STORE_PATHS.itemDetails, { state: { id: row.id } }) } }
      if (!canWrite) return [view]
      return [
        view,
        ...(archived
          ? [{ key: 'restore', id: 'menuItemRestoreStoreItem', label: 'Restore', icon: <Icon as={ArchiveRestore} />, onSelect: () => { setToChange({ id: row.id, label: row.name, operation: STORE_OPERATION.restore }) } }]
          : [
              { key: 'edit', id: 'menuItemEditStoreItem', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-store-item', { state: { id: row.id } }) } },
              published
                ? { key: 'deactivate', id: 'menuItemDeactivateStoreItem', label: 'Change Status', icon: <Icon as={Ban} />, onSelect: () => { setToChange({ id: row.id, label: row.name, operation: STORE_OPERATION.unpublish }) } }
                : { key: 'activate', id: 'menuItemActivateStoreItem', label: 'Change Status', icon: <Icon as={CircleCheck} />, onSelect: () => { setToChange({ id: row.id, label: row.name, operation: STORE_OPERATION.publish }) } },
              ...(published ? [{ key: 'announce', id: 'menuItemAnnounceStoreItem', label: 'Announce', icon: <Icon as={Megaphone} />, onSelect: () => { openAnnouncement(row) } }] : []),
              { key: 'archive', id: 'menuItemArchiveStoreItem', label: 'Archive', icon: <Icon as={Archive} />, onSelect: () => { setToArchive({ ids: [row.id], label: row.name }) } },
            ]),
        ...(row.publishStatus === STORE_PUBLISH_STATUS.draft
          ? [{ key: 'delete', id: 'menuItemDeleteStoreItem', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]
          : []),
      ]
    }, undefined, MAX_DIRECT_ACTIONS),
  ], [canWrite, navigate, openAnnouncement])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error ?? options.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error ?? options.error)}</Alert>
      </Show>
      <FilterBar fit tight>
        <Select id="filterStoreItemCategory" label="Category" placeholder="All" value={filters.categoryId} onChange={(value) => { changeFilters({ categoryId: value ?? '' }) }} options={lookupOptions(options.data?.categories ?? [])} />
        <Select id="filterStoreItemPublishStatus" label="Publication Status" placeholder="All Except Archived" value={filters.publishStatus} onChange={(value) => { changeFilters({ publishStatus: value ?? '' }) }} options={lookupOptions(options.data?.publishStatuses ?? [])} hint="Clear the status to show every item that is not archived." />
        <Select id="filterStoreItemStockStatus" label="Stock Status" placeholder="All" value={filters.availabilityId} onChange={(value) => { changeFilters({ availabilityId: value ?? '' }) }} options={lookupOptions(options.data?.availabilities ?? [])} />
        <FilterAction>
          <Button id="btnClearStoreItemFilters" variant="outline" startIcon={<Icon as={Filter} />} disabled={!hasFilter} onClick={() => { setFilters(emptyStoreItemFilters()); setState((current) => ({ ...current, pageIndex: 0 })) }}>Clear Filters</Button>
        </FilterAction>
      </FilterBar>
      <DataTable
        id="tblStoreItems"
        columns={columns}
        data={data?.items ?? []}
        getRowId={(row) => String(row.id)}
        loading={isLoading || isFetching}
        exportFileName="store-items"
        emptyTitle="No Items Found"
        emptyDescription={canWrite ? 'Try a different search or filter, or add the first item.' : 'There is no item to show.'}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <ConfirmDialog
        id="dlgArchiveStoreItems"
        open={toArchive !== null}
        title="Archive Items"
        message="Are you sure to archive this Item? It is hidden from the members. You can restore it later."
        recordName={toArchive?.label}
        confirmLabel="Archive"
        tone="warning"
        loading={statusPending}
        onConfirm={() => { if (toArchive) runStatus(toArchive.ids, STORE_OPERATION.archive) }}
        onCancel={() => { setToArchive(null) }}
      />
      <ConfirmDialog
        id="dlgChangeStoreItemStatus"
        open={toChange !== null}
        title={toChange?.operation === STORE_OPERATION.publish ? 'Publish Item' : toChange?.operation === STORE_OPERATION.unpublish ? 'Unpublish Item' : 'Restore Item'}
        message={toChange?.operation === STORE_OPERATION.publish ? 'Are you sure to publish this Item? It becomes visible to the members.' : toChange?.operation === STORE_OPERATION.unpublish ? 'Are you sure to unpublish this Item? It is hidden from the members.' : 'Are you sure to restore this Item?'}
        recordName={toChange?.label}
        confirmLabel={toChange?.operation === STORE_OPERATION.publish ? 'Publish' : toChange?.operation === STORE_OPERATION.unpublish ? 'Unpublish' : 'Restore'}
        tone="warning"
        loading={statusPending}
        onConfirm={() => { if (toChange) runStatus([toChange.id], toChange.operation) }}
        onCancel={() => { setToChange(null) }}
      />
      <ConfirmDialog
        id="dlgDeleteStoreItem"
        open={toDelete !== null}
        title="Delete Item"
        message="Are you sure to delete this Item? This cannot be undone."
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

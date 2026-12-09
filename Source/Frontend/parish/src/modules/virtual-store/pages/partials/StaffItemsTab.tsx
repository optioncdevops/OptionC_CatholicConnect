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
import { STORE_PATHS, announcementState, emptyStoreItemFilters, lookupOptions, priceText, quantityText, toStoreItemQuery } from '../../utils/virtualStoreUtils'
import { STORE_OPERATION, STORE_PUBLISH_STATUS } from '../../validators/VirtualStore.validator'
import { StoreItemStatusBadge } from './StoreStatusBadges'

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
  const [toArchive, setToArchive] = useState<PendingArchive | null>(null)
  const [toDelete, setToDelete] = useState<StoreItemRow | null>(null)
  const hasFilter = filters.categoryId !== '' || filters.availabilityId !== '' || filters.publishStatus !== '' || filters.featuredOnly || filters.staleOnly
  const statusValue = filters.availabilityId !== '' ? `a${filters.availabilityId}` : filters.publishStatus !== '' ? `p${filters.publishStatus}` : ''
  const statusOptions = [
    ...(options.data?.availabilities ?? []).map((item) => ({ value: `a${String(item.id)}`, label: item.name })),
    ...(options.data?.publishStatuses ?? []).filter((item) => item.id !== STORE_PUBLISH_STATUS.published).map((item) => ({ value: `p${String(item.id)}`, label: item.name })),
  ]
  const query = toStoreItemQuery(filters, state)
  const { data, isLoading, isFetching, error } = useStoreItems(query)
  //#endregion

  //#region Handlers
  const changeFilters = (patch: Partial<typeof filters>) => {
    setFilters((current) => ({ ...current, ...patch }))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  /** One Status filter, like the Status column: an availability (In Stock ...) means a published item with that availability, any other value is a publish status. */
  const changeStatusFilter = (value: string) => {
    const id = value.slice(1)
    if (value.startsWith('a')) changeFilters({ availabilityId: id, publishStatus: String(STORE_PUBLISH_STATUS.published) })
    else if (value.startsWith('p')) changeFilters({ availabilityId: '', publishStatus: id })
    else changeFilters({ availabilityId: '', publishStatus: '' })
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
    { id: 'status', header: 'Status', accessorFn: (row) => row.availabilityId, cell: ({ row }) => <StoreItemStatusBadge publishStatus={row.original.publishStatus} availabilityId={row.original.availabilityId} /> },
    { id: 'updated', header: 'Last Updated', accessorFn: (row) => formatUsDateTime(row.lastUpdated) },
    actionsColumn<StoreItemRow>((row) => {
      const archived = row.publishStatus === STORE_PUBLISH_STATUS.archived
      const published = row.publishStatus === STORE_PUBLISH_STATUS.published
      const view = { key: 'view', id: 'menuItemViewStoreItem', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { void navigate(STORE_PATHS.itemDetails, { state: { id: row.id } }) } }
      if (!canWrite) return [view]
      return [
        view,
        ...(archived
          ? [{ key: 'restore', id: 'menuItemRestoreStoreItem', label: 'Restore', icon: <Icon as={ArchiveRestore} />, onSelect: () => { runStatus([row.id], STORE_OPERATION.restore) } }]
          : [
              { key: 'edit', id: 'menuItemEditStoreItem', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-store-item', { state: { id: row.id } }) } },
              published
                ? { key: 'deactivate', id: 'menuItemDeactivateStoreItem', label: 'Change Status', icon: <Icon as={Ban} />, onSelect: () => { runStatus([row.id], STORE_OPERATION.unpublish) } }
                : { key: 'activate', id: 'menuItemActivateStoreItem', label: 'Change Status', icon: <Icon as={CircleCheck} />, onSelect: () => { runStatus([row.id], STORE_OPERATION.publish) } },
              ...(published ? [{ key: 'announce', id: 'menuItemAnnounceStoreItem', label: 'Announce', icon: <Icon as={Megaphone} />, onSelect: () => { openAnnouncement(row) } }] : []),
              { key: 'archive', id: 'menuItemArchiveStoreItem', label: 'Archive', icon: <Icon as={Archive} />, onSelect: () => { setToArchive({ ids: [row.id], label: row.name }) } },
            ]),
        ...(row.publishStatus === STORE_PUBLISH_STATUS.draft
          ? [{ key: 'delete', id: 'menuItemDeleteStoreItem', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]
          : []),
      ]
    }, undefined, MAX_DIRECT_ACTIONS),
  ], [canWrite, navigate, runStatus, openAnnouncement])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error ?? options.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error ?? options.error)}</Alert>
      </Show>
      <FilterBar fit tight>
        <Select id="filterStoreItemCategory" label="Category" placeholder="All" value={filters.categoryId} onChange={(value) => { changeFilters({ categoryId: value ?? '' }) }} options={lookupOptions(options.data?.categories ?? [])} />
        <Select id="filterStoreItemStatus" label="Status" placeholder="All Except Archived" value={statusValue} onChange={(value) => { changeStatusFilter(value ?? '') }} options={statusOptions} hint="Clear the status to show every item that is not archived." />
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

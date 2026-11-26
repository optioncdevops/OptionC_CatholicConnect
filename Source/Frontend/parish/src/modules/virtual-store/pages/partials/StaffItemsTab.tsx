import { useCallback, useMemo, useState } from 'react'
import { Archive, ArchiveRestore, ArrowUpDown, Eye, EyeOff, FileSpreadsheet, Megaphone, Pencil, Plus, Printer, Sparkles, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { CommonSwitch, Select } from '@app/components/formControls'
import { FilterBar, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { saveFile } from '@app/utilities/fileDownload'
import { useDeleteStoreItem, useStoreItemAnnouncement, useStoreItemOptions, useStoreItems, useStoreItemsExport, useUpdateStoreItemStatus } from '../../hooks/useVirtualStore'
import type { StoreItemRow } from '../../types/VirtualStore.types'
import { STORE_EXPORT_FILE_NAME, STORE_PATHS, announcementState, emptyStoreItemFilters, lookupOptions, quantityText, toStoreItemQuery } from '../../utils/virtualStoreUtils'
import { STORE_OPERATION, STORE_PUBLISH_STATUS } from '../../validators/VirtualStore.validator'
import { StoreQuantityGridModal } from './StoreQuantityGridModal'
import { StoreQuantityModal } from './StoreQuantityModal'
import { StoreAvailabilityBadge, StorePublishBadge } from './StoreStatusBadges'

export interface StaffItemsTabProps {
  pageTitle: string
  canWrite: boolean
}

/** A status change waiting for the confirmation of the staff member (an archive throws the item out of the member list). */
interface PendingArchive {
  ids: number[]
  label: string
}

/**
 * The Items tab of the staff page: the items of the parish bound on the server (search by name, short description or code prefix; filters Category, Status, Publish
 * Status, Featured and Not Updated Recently; sorted by name, code, category, quantity, status or last update). A row can be edited, have its quantity changed, be
 * published, unpublished, archived, restored, featured, announced or (a Draft that was never published) deleted; the selected rows can be published, unpublished,
 * archived, featured or have their quantities changed in one grid; the list prints and exports with the filters applied.
 */
export function StaffItemsTab({ pageTitle, canWrite }: StaffItemsTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  const options = useStoreItemOptions()
  const { mutate: changeStatus, isPending: statusPending } = useUpdateStoreItemStatus()
  const remove = useDeleteStoreItem()
  const { mutate: readAnnouncement } = useStoreItemAnnouncement()
  const exportItems = useStoreItemsExport()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [filters, setFilters] = useState(emptyStoreItemFilters)
  const [quantityItem, setQuantityItem] = useState<StoreItemRow | null>(null)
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

  const print = () => { void navigate(STORE_PATHS.print, { state: { query, backTo: STORE_PATHS.list } }) }

  const download = () => {
    exportItems.mutate(query, { onSuccess: (file) => { saveFile(file, STORE_EXPORT_FILE_NAME) }, onError: (e) => { notify.failure(pageTitle, e) } })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<StoreItemRow>[]>(() => [
    { id: 'name', header: 'Item Name', accessorKey: 'name' },
    { id: 'code', header: 'Item Code', accessorFn: (row) => row.code ?? '-' },
    { id: 'category', header: 'Category', accessorKey: 'categoryName' },
    { id: 'quantity', header: 'Quantity Available', accessorFn: (row) => quantityText(row.quantity, row.unitName) },
    { id: 'status', header: 'Availability', accessorFn: (row) => row.availabilityId, cell: ({ row }) => <StoreAvailabilityBadge availabilityId={row.original.availabilityId} /> },
    { id: 'publishStatus', header: 'Publish Status', accessorFn: (row) => row.publishStatus, cell: ({ row }) => <StorePublishBadge publishStatus={row.original.publishStatus} />, enableSorting: false },
    { id: 'featured', header: 'Featured', accessorFn: (row) => (row.isFeatured ? 'Yes' : 'No'), cell: ({ row }) => (row.original.isFeatured ? <Badge tone="gold">Featured</Badge> : <Text tone="subtle">-</Text>), enableSorting: false },
    { id: 'updated', header: 'Last Updated', accessorFn: (row) => formatDate(row.lastUpdated), cell: ({ row }) => (row.original.isStale ? <Badge tone="warning">{formatDate(row.original.lastUpdated)}</Badge> : formatDate(row.original.lastUpdated)) },
    actionsColumn<StoreItemRow>((row) => {
      const archived = row.publishStatus === STORE_PUBLISH_STATUS.archived
      const published = row.publishStatus === STORE_PUBLISH_STATUS.published
      if (!canWrite) return []
      return [
        ...(archived
          ? [{ key: 'restore', id: 'menuItemRestoreStoreItem', label: 'Restore', icon: <Icon as={ArchiveRestore} />, onSelect: () => { runStatus([row.id], STORE_OPERATION.restore) } }]
          : [
              { key: 'edit', id: 'menuItemEditStoreItem', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-store-item', { state: { id: row.id } }) } },
              { key: 'quantity', id: 'menuItemUpdateStoreQuantity', label: 'Update Quantity', icon: <Icon as={ArrowUpDown} />, onSelect: () => { setQuantityItem(row) } },
              published
                ? { key: 'unpublish', id: 'menuItemUnpublishStoreItem', label: 'Unpublish', icon: <Icon as={EyeOff} />, onSelect: () => { runStatus([row.id], STORE_OPERATION.unpublish) } }
                : { key: 'publish', id: 'menuItemPublishStoreItem', label: 'Publish', icon: <Icon as={Eye} />, onSelect: () => { runStatus([row.id], STORE_OPERATION.publish) } },
              { key: 'feature', id: 'menuItemFeatureStoreItem', label: row.isFeatured ? 'Remove From Featured' : 'Mark As Featured', icon: <Icon as={Sparkles} />, onSelect: () => { runStatus([row.id], row.isFeatured ? STORE_OPERATION.unfeature : STORE_OPERATION.feature) } },
              ...(published ? [{ key: 'announce', id: 'menuItemAnnounceStoreItem', label: 'Announce', icon: <Icon as={Megaphone} />, onSelect: () => { openAnnouncement(row) } }] : []),
              { key: 'archive', id: 'menuItemArchiveStoreItem', label: 'Archive', icon: <Icon as={Archive} />, onSelect: () => { setToArchive({ ids: [row.id], label: row.name }) } },
            ]),
        ...(row.publishStatus === STORE_PUBLISH_STATUS.draft
          ? [{ key: 'delete', id: 'menuItemDeleteStoreItem', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } }]
          : []),
      ]
    }, (row) => row.name),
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
        <Select id="filterStoreItemPublishStatus" label="Publish Status" placeholder="Not Archived" value={filters.publishStatus} onChange={(value) => { changeFilters({ publishStatus: value ?? '' }) }} options={lookupOptions(options.data?.publishStatuses ?? [])} hint="Clear the status to show every item that is not archived." />
        <CommonSwitch name="chkStoreFeaturedOnly" label="Featured Only" checked={filters.featuredOnly} onCheckedChange={(checked) => { changeFilters({ featuredOnly: checked }) }} />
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
            <Button id="btnBulkPublishStoreItems" size="sm" variant="outline" startIcon={<Icon as={Eye} />} loading={statusPending} onClick={() => { runStatus(rows.map((row) => row.id), STORE_OPERATION.publish) }}>Publish</Button>
            <Button id="btnBulkUnpublishStoreItems" size="sm" variant="outline" startIcon={<Icon as={EyeOff} />} loading={statusPending} onClick={() => { runStatus(rows.map((row) => row.id), STORE_OPERATION.unpublish) }}>Unpublish</Button>
            <Button id="btnBulkFeatureStoreItems" size="sm" variant="outline" startIcon={<Icon as={Sparkles} />} loading={statusPending} onClick={() => { runStatus(rows.map((row) => row.id), STORE_OPERATION.feature) }}>Mark As Featured</Button>
            <Button id="btnBulkArchiveStoreItems" size="sm" variant="outline" startIcon={<Icon as={Archive} />} onClick={() => { setToArchive({ ids: rows.map((row) => row.id), label: `${String(rows.length)} Selected Items` }) }}>Archive</Button>
            <Button id="btnBulkQuantitiesStoreItems" size="sm" variant="outline" startIcon={<Icon as={ArrowUpDown} />} onClick={() => { setGridRows(rows) }}>Update Quantities</Button>
          </Row>
        )}
        onRowClick={canWrite ? (row) => { if (row.publishStatus !== STORE_PUBLISH_STATUS.archived) void navigate('/edit-store-item', { state: { id: row.id } }) } : undefined}
        exportFileName="store-items"
        emptyTitle="No Items Found"
        emptyDescription={canWrite ? 'Try a different search or filter, or add the first item.' : 'There is no item to show.'}
        toolbarActions={(
          <Row gap={2} wrap>
            <Show when={canWrite}>
              <Button id="btnAddStoreItem" size="sm" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-store-item') }}>Add Item</Button>
            </Show>
            <Button id="btnPrintStoreItems" size="sm" variant="outline" startIcon={<Icon as={Printer} />} disabled={!data || data.totalCount === 0} onClick={print}>Print</Button>
            <Button id="btnExportStoreItems" size="sm" variant="outline" startIcon={<Icon as={FileSpreadsheet} />} disabled={!data || data.totalCount === 0} loading={exportItems.isPending} onClick={download}>Export To Excel</Button>
          </Row>
        )}
        server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
      />
      <StoreQuantityModal item={quantityItem} pageTitle={pageTitle} onClose={() => { setQuantityItem(null) }} />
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

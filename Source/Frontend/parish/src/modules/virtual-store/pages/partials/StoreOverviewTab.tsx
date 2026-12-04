import { useCallback, useMemo } from 'react'
import { CircleX, Eye, EyeOff, Layers, Pencil, Plus, Settings, Store, TriangleAlert } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DonutChartCard } from '@app/components/charts'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Grid, Row, Show, StatCard, Stack, Text } from '@app/components/layout'
import { Alert, Button, EmptyState, Icon, PageSpinner, PrimaryCard, ProgressBar } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useStoreOverview, useUpdateStoreItemStatus } from '../../hooks/useVirtualStore'
import type { StoreOverviewItem, StoreStaffTab } from '../../types/VirtualStore.types'
import { STORE_PATHS, overviewAvailabilityData, overviewCategoryMax, priceText } from '../../utils/virtualStoreUtils'
import { STORE_OPERATION, STORE_PUBLISH_STATUS } from '../../validators/VirtualStore.validator'
import { StoreItemImageTile } from './StoreItemImageTile'
import { StoreAvailabilityBadge, StorePublishBadge } from './StoreStatusBadges'


/** How many recently modified items the Dashboard lists. */
const RECENT_ITEM_COUNT = 5

export interface StoreOverviewTabProps {
  pageTitle: string
  /** True with a right on the Store Settings feature (118): the Store Settings quick action is shown. */
  canOpenSettings: boolean
  /** True with a right on the Store Inventory feature (119): the Update Stock quick action is shown. */
  canOpenInventory: boolean
  onSelectTab: (tab: StoreStaffTab) => void
}

/**
 * The Virtual Store tab of the staff page (the dashboard): six count cards, the store strip (name, location, hours, the in-person note), the Quick Actions, Items By
 * Availability (the donut with its legend), Items By Category (the bars) and the five Recently Modified Items (a click opens the item details) with a row menu (Edit, Publish or Unpublish).
 */
export function StoreOverviewTab({ pageTitle, canOpenSettings, canOpenInventory, onSelectTab }: StoreOverviewTabProps) {
  //#region Hooks
  const navigate = useNavigate()
  const overview = useStoreOverview()
  const { mutate: changeStatus } = useUpdateStoreItemStatus()
  //#endregion

  //#region Handlers
  const runStatus = useCallback((id: number, operation: number) => {
    changeStatus({ ids: [id], operation }, {
      onSuccess: (result) => { notify.result(pageTitle, result) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }, [changeStatus, pageTitle])
  //#endregion

  //#region Columns
  const currency = overview.data?.currency ?? null
  const columns = useMemo<ColumnDef<StoreOverviewItem>[]>(() => [
    { id: 'photo', header: 'Photo', enableSorting: false, cell: ({ row }) => <StoreItemImageTile itemId={row.original.id} imageId={row.original.mainImageId} name={row.original.name} scope="staff" aspect="thumb" /> },
    { id: 'name', header: 'Item Name', accessorKey: 'name' },
    { id: 'category', header: 'Category', accessorKey: 'categoryName' },
    { id: 'price', header: 'Price', accessorFn: (row) => (row.price === null ? 'No Price' : priceText(row.price, currency)) },
    { id: 'availability', header: 'Availability', accessorFn: (row) => row.availabilityId, cell: ({ row }) => <StoreAvailabilityBadge availabilityId={row.original.availabilityId} /> },
    { id: 'publishStatus', header: 'Status', accessorFn: (row) => row.publishStatus, cell: ({ row }) => <StorePublishBadge publishStatus={row.original.publishStatus} /> },
    { id: 'updated', header: 'Updated On', accessorFn: (row) => formatDate(row.lastUpdated) },
    actionsColumn<StoreOverviewItem>((row) => {
      const published = row.publishStatus === STORE_PUBLISH_STATUS.published
      return [
        { key: 'edit', id: 'menuItemEditRecentStoreItem', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-store-item', { state: { id: row.id } }) } },
        published
          ? { key: 'unpublish', id: 'menuItemUnpublishRecentStoreItem', label: 'Unpublish', icon: <Icon as={EyeOff} />, onSelect: () => { runStatus(row.id, STORE_OPERATION.unpublish) } }
          : { key: 'publish', id: 'menuItemPublishRecentStoreItem', label: 'Publish', icon: <Icon as={Eye} />, onSelect: () => { runStatus(row.id, STORE_OPERATION.publish) } },
      ]
    }, (row) => row.name),
  ], [currency, navigate, runStatus])
  //#endregion

  //#region Render
  if (overview.isLoading) return <PageSpinner />
  if (overview.error || !overview.data) return <Alert tone="danger" title={pageTitle}>{errorMessage(overview.error)}</Alert>

  const figures = overview.data
  const widest = overviewCategoryMax(figures)
  const recent = figures.recentItems.slice(0, RECENT_ITEM_COUNT)
  return (
    <Stack gap={6}>
      <Grid cols={4}>
        <StatCard label="Total Items" value={String(figures.totalItems)} icon={<Icon as={Layers} />} tone="primary" />
        <StatCard label="Available Items" value={String(figures.availableItems)} icon={<Icon as={Store} />} tone="info" />
        <StatCard label="Low Stock" value={String(figures.lowStockItems)} icon={<Icon as={TriangleAlert} />} tone="warning" />
        <StatCard label="Out Of Stock" value={String(figures.outOfStockItems)} icon={<Icon as={CircleX} />} tone="danger" />
      </Grid>
      <Grid cols={3}>
        <PrimaryCard id="cardStoreQuickActions" title="Quick Actions">
          <Stack gap={2}>
            <Button id="btnQuickAddStoreItem" variant="outline" fullWidth startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-store-item') }}>Add New Item</Button>
            <Button id="btnQuickManageStoreItems" variant="outline" fullWidth startIcon={<Icon as={Layers} />} onClick={() => { onSelectTab('items') }}>Manage Items</Button>
            <Button id="btnQuickManageStoreCategories" variant="outline" fullWidth startIcon={<Icon as={Store} />} onClick={() => { onSelectTab('categories') }}>Manage Categories</Button>
            <Show when={canOpenInventory}>
              <Button id="btnQuickUpdateStoreStock" variant="outline" fullWidth startIcon={<Icon as={Pencil} />} onClick={() => { onSelectTab('inventory') }}>Update Stock</Button>
            </Show>
            <Button id="btnQuickPublishStoreItems" variant="outline" fullWidth startIcon={<Icon as={Eye} />} onClick={() => { onSelectTab('items') }}>Publish / Unpublish</Button>
            <Show when={canOpenSettings}>
              <Button id="btnQuickStoreSettings" variant="outline" fullWidth startIcon={<Icon as={Settings} />} onClick={() => { onSelectTab('settings') }}>Store Settings</Button>
            </Show>
          </Stack>
        </PrimaryCard>
        <DonutChartCard title="Items By Availability" totalLabel="Items" data={overviewAvailabilityData(figures)} />
        <PrimaryCard id="cardStoreItemsByCategory" title="Items By Category">
          <Show when={figures.categories.length === 0}>
            <EmptyState compact title="No Items Yet" description="Add a category and an item to see them here." />
          </Show>
          <Stack gap={3}>
            {figures.categories.map((category) => (
              <Stack key={category.id} gap={1}>
                <Row gap={3} justify="between">
                  <Text id={`txtStoreCategoryName${String(category.id)}`}>{category.name}</Text>
                  <Text id={`txtStoreCategoryItems${String(category.id)}`} weight="semibold">{String(category.items)}</Text>
                </Row>
                <ProgressBar value={category.items} max={widest} tone="primary" />
              </Stack>
            ))}
          </Stack>
        </PrimaryCard>
      </Grid>
      <PrimaryCard id="cardStoreRecentItems" title={`Recently Modified Items (${String(recent.length)})`} actions={<Button id="btnViewAllStoreItems" variant="outline" size="sm" onClick={() => { onSelectTab('items') }}>View All</Button>} flush>
        <DataTable
          id="tblStoreRecentItems"
          columns={columns}
          data={recent}
          getRowId={(row) => String(row.id)}
          embedded
          onRowClick={(row) => { void navigate(STORE_PATHS.itemDetails, { state: { id: row.id } }) }}
          hidePrint
          emptyTitle="No Items Found"
          emptyDescription="Add the first item to see it here."
        />
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}

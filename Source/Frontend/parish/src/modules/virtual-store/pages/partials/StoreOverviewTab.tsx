import { useCallback, useMemo } from 'react'
import { Ban, CircleCheck, CircleX, Layers, Pencil, Plus, Store, TriangleAlert } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DonutChartCard } from '@app/components/charts'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { FigureBand } from '@app/components/portal'
import { Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, EmptyState, Icon, PageSpinner, PrimaryCard, ProgressBar } from '@app/components/ui'
import { formatUsDateTime } from '@app/utilities/dateFormat'
import { useStoreOverview, useUpdateStoreItemStatus } from '../../hooks/useVirtualStore'
import type { StoreOverviewItem, StoreStaffTab } from '../../types/VirtualStore.types'
import { STORE_PATHS, overviewAvailabilityData, overviewCategoryMax, priceText } from '../../utils/virtualStoreUtils'
import { STORE_OPERATION, STORE_PUBLISH_STATUS } from '../../validators/VirtualStore.validator'
import { StoreItemThumb } from './StoreItemImageTile'
import { StoreItemStatusBadge } from './StoreStatusBadges'

/** How many recently modified items the Dashboard lists. */
const RECENT_ITEM_COUNT = 5

export interface StoreOverviewTabProps {
  pageTitle: string
  /** True with a right on the Store Inventory feature (119): the stock figures open the Inventory tab. */
  canOpenInventory: boolean
  onSelectTab: (tab: StoreStaffTab) => void
}

/**
 * The Dashboard tab of the staff store page: a strip of five figures (each opens its tab), then Items By Availability, Items By Category and the five
 * Recently Modified Items (a click opens the item details) with a row menu (Edit, Publish or Unpublish). A store without items shows one starting card instead.
 */
export function StoreOverviewTab({ pageTitle, canOpenInventory, onSelectTab }: StoreOverviewTabProps) {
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
    { id: 'photo', header: 'Photo', enableSorting: false, cell: ({ row }) => <StoreItemThumb itemId={row.original.id} imageId={row.original.mainImageId} name={row.original.name} /> },
    { id: 'name', header: 'Item Name', accessorKey: 'name' },
    { id: 'category', header: 'Category', accessorKey: 'categoryName' },
    { id: 'price', header: 'Price', accessorFn: (row) => (row.price === null ? 'No Price' : priceText(row.price, currency)) },
    { id: 'availability', header: 'Status', accessorFn: (row) => row.availabilityId, cell: ({ row }) => <StoreItemStatusBadge publishStatus={row.original.publishStatus} availabilityId={row.original.availabilityId} /> },
    { id: 'updated', header: 'Updated On', accessorFn: (row) => formatUsDateTime(row.lastUpdated) },
    actionsColumn<StoreOverviewItem>((row) => {
      const published = row.publishStatus === STORE_PUBLISH_STATUS.published
      return [
        { key: 'edit', id: 'menuItemEditRecentStoreItem', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-store-item', { state: { id: row.id } }) } },
        published
          ? { key: 'unpublish', id: 'menuItemUnpublishRecentStoreItem', label: 'Unpublish', icon: <Icon as={Ban} />, onSelect: () => { runStatus(row.id, STORE_OPERATION.unpublish) } }
          : { key: 'publish', id: 'menuItemPublishRecentStoreItem', label: 'Publish', icon: <Icon as={CircleCheck} />, onSelect: () => { runStatus(row.id, STORE_OPERATION.publish) } },
      ]
    }, (row) => row.name),
  ], [currency, navigate, runStatus])
  //#endregion

  //#region Render
  if (overview.isLoading) return <PageSpinner />
  if (overview.error || !overview.data) return <Alert tone="danger" title={pageTitle}>{errorMessage(overview.error)}</Alert>

  const figures = overview.data
  const stockTab: StoreStaffTab = canOpenInventory ? 'inventory' : 'items'
  const stats = [
    { id: 'cardStoreTotalItems', tone: 'primary' as const, label: 'Total Items', value: figures.totalItems, icon: Layers, tab: 'items' as const },
    { id: 'cardStoreAvailableItems', tone: 'success' as const, label: 'Available Items', value: figures.availableItems, icon: Store, tab: 'items' as const },
    { id: 'cardStoreLowStock', tone: 'warning' as const, label: 'Low Stock', value: figures.lowStockItems, icon: TriangleAlert, tab: stockTab },
    { id: 'cardStoreOutOfStock', tone: 'danger' as const, label: 'Out Of Stock', value: figures.outOfStockItems, icon: CircleX, tab: stockTab },
    { id: 'cardStoreDraftItems', tone: 'info' as const, label: 'Draft Items', value: figures.draftItems, icon: Pencil, tab: 'items' as const },
  ]
  const recent = figures.recentItems.slice(0, RECENT_ITEM_COUNT)
  const widest = overviewCategoryMax(figures)

  return (
    <Stack gap={4}>
      <FigureBand
        id="secStoreFigures"
        items={stats.map((stat) => ({ id: stat.id, label: stat.label, value: String(stat.value), tone: stat.tone, zero: stat.value === 0, icon: <Icon as={stat.icon} />, onSelect: () => { onSelectTab(stat.tab) } }))}
      />
      <Show when={figures.totalItems === 0}>
        <PrimaryCard id="cardStoreStart">
          <EmptyState
            title="No Items Yet"
            description="Start with a category, then add your first item to the store."
            icon={<Icon as={Store} />}
            action={<Button id="btnStartStoreCategories" variant="outline" startIcon={<Icon as={Plus} />} onClick={() => { onSelectTab('master') }}>Add Category</Button>}
          />
        </PrimaryCard>
      </Show>
      <Show when={figures.totalItems > 0}>
        <Grid cols={2}>
          <DonutChartCard title="Items By Availability" totalLabel="Items" data={overviewAvailabilityData(figures)} />
          <PrimaryCard id="cardStoreItemsByCategory" title="Items By Category">
            <Show when={figures.categories.length === 0}>
              <EmptyState compact title="No Categories Yet" description="Add a category to group your items." />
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
        <PrimaryCard id="cardStoreRecentItems" title="Recently Modified Items" actions={<Button id="btnViewAllStoreItems" variant="outline" size="sm" onClick={() => { onSelectTab('items') }}>View All</Button>} flush>
          <DataTable
            id="tblStoreRecentItems"
            columns={columns}
            data={recent}
            getRowId={(row) => String(row.id)}
            embedded
            searchable={false}
            columnMenu={false}
            onRowClick={(row) => { void navigate(STORE_PATHS.itemDetails, { state: { id: row.id } }) }}
            hidePrint
            emptyTitle="No Items Found"
            emptyDescription="Add the first item to see it here."
          />
        </PrimaryCard>
      </Show>
    </Stack>
  )
  //#endregion
}

import { useState } from 'react'
import { ChevronLeft, ChevronRight, Filter, LayoutDashboard, List } from '@app/components/icons/fontAwesome'
import { useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { InputField, Select } from '@app/components/formControls'
import { FilterBar, FilterAction, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, EmptyState, Icon, IconButton, PageSpinner, PrimaryCard } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { notify } from '@app/components/feedback'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { STORE_ORDER_PATHS } from '../../utils/storeOrdersUtils'
import { useCart, useSaveCartLine, useShopOptions } from '../../hooks/useStoreOrders'
import { useCatalogBanner, useCatalogHighlights, useCatalogItems, useCatalogOptions } from '../../hooks/useVirtualStore'
import type { StoreCatalogItem } from '../../types/VirtualStore.types'
import { STORE_CATALOG_PAGE_SIZE, STORE_CATALOG_SORT_OPTIONS, catalogCategoryChips, STORE_PATHS, emptyStoreCatalogFilters, storeShopStateFrom, toStoreCatalogQuery, type StoreShopState } from '../../utils/virtualStoreUtils'
import { StoreInfoPanel } from './StoreInfoPanel'
import { StoreItemCard } from './StoreItemCard'

const PAGE_TITLE = 'Parish Store'

/**
 * The member page of the Parish Store (a Read Only role): the Parish Store banner, the category chips with their counts, the search, the sort (Newest is the default) and
 * the grid or list toggle, the Featured and New Arrivals strips (only on the first page with no filter), the items bound on the server (24 a page), and, on the right, Our
 * Parish Store and the Purchase In Person Only note. While the store is switched off the API still answers the banner, and the page says so instead of listing items.
 */
export function StoreMemberView() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const banner = useCatalogBanner()
  const shopAccess = useFeatureAccess(STORE_ORDER_PATHS.shopRights)
  const shopOptions = useShopOptions(shopAccess.canRead)
  const canOrder = shopAccess.canWrite && shopOptions.data?.orderingEnabled === true && shopOptions.data.onlinePaymentAvailable && shopOptions.data.hasMemberProfile
  const cart = useCart(canOrder)
  const saveLine = useSaveCartLine()
  //#endregion

  //#region States
  const [initial] = useState(() => storeShopStateFrom(location.state))
  const [filters, setFilters] = useState(initial.filters)
  const [searchText, setSearchText] = useState(initial.searchText)
  const [view, setView] = useState<StoreShopState['view']>(initial.view)
  const search = useDebounce(searchText, appConfig.searchDebounceMs)
  const enabled = banner.data?.isEnabled === true
  const items = useCatalogItems(toStoreCatalogQuery(filters, search), enabled)
  const highlights = useCatalogHighlights(enabled)
  const options = useCatalogOptions(enabled)
  const hasFilter = searchText !== '' || filters.categoryId !== ''
  //#endregion

  //#region Handlers
  const change = (patch: Partial<typeof filters>) => { setFilters((current) => ({ ...current, ...patch, pageIndex: 0 })) }
  const clearFilters = () => { setSearchText(''); setFilters(emptyStoreCatalogFilters()) }
  // The Shop keeps where it was left in its own history entry (the browser's Back) and gives it to the item it opens (Back To Store).
  const openItem = async (id: number) => {
    const shop: StoreShopState = { filters, searchText, view }
    await navigate(STORE_PATHS.list, { replace: true, state: { shop } })
    await navigate('/store-item', { state: { id, shop } })
  }
  const open = (item: StoreCatalogItem) => { void openItem(item.id) }

  const addToCart = (item: StoreCatalogItem) => {
    const inCart = cart.data?.lines.find((line) => line.itemId === item.id)?.quantity ?? 0
    saveLine.mutate({ itemId: item.id, quantity: inCart + 1 }, { onSuccess: (result) => { notify.result(PAGE_TITLE, result) }, onError: (e) => { notify.failure(PAGE_TITLE, e) } })
  }
  //#endregion

  //#region Render
  if (banner.isLoading) return <PageSpinner />
  if (banner.error || !banner.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(banner.error)}</Alert>
  if (!enabled) return <EmptyState title="The Parish Store Is Not Available Right Now" description="Please check again later, or contact the parish office." />

  const currency = banner.data.showPrices ? banner.data.currency : null
  const totalPages = Math.max(1, Math.ceil((items.data?.totalCount ?? 0) / STORE_CATALOG_PAGE_SIZE))
  const showStrips = !hasFilter && filters.pageIndex === 0
  const featured = highlights.data?.featured ?? []
  const arrivals = highlights.data?.newArrivals ?? []
  const chips = catalogCategoryChips(options.data ?? [])
  const cards = (list: StoreCatalogItem[]) => (
    <Grid cols={view === 'grid' ? 3 : 1}>{list.map((item) => <StoreItemCard key={item.id} item={item} currency={currency} layout={view} onOpen={open} onAddToCart={canOrder ? addToCart : undefined} addingToCart={saveLine.isPending} />)}</Grid>
  )
  return (
    <Stack gap={6}>
      <PrimaryCard id="cardStoreBanner" title={banner.data.storeName} description={banner.data.about ?? 'Browse the religious articles, books and gifts our parish store has available.'}>
        <Show when={banner.data.noticeText}>
          <Alert tone="warning" title="Notice">{banner.data.noticeText}</Alert>
        </Show>
      </PrimaryCard>
      <Grid cols="2-1">
        <Stack gap={4}>
          <Row gap={2} wrap>
            {chips.map((chip) => (
              <Button key={chip.id === '' ? 'all' : chip.id} id={`btnStoreCategory${chip.id === '' ? 'All' : chip.id}`} size="sm" variant={filters.categoryId === chip.id ? 'primary' : 'outline'} onClick={() => { change({ categoryId: chip.id }) }}>{chip.label}</Button>
            ))}
          </Row>
          <FilterBar fit>
            <InputField id="txtSearchStoreItems" label="Search" placeholder="Name, code or keyword" value={searchText} onChange={(e) => { setSearchText(e.target.value); setFilters((current) => ({ ...current, pageIndex: 0 })) }} />
            <Select id="filterStoreSort" label="Sort By" value={filters.sortBy} onChange={(value) => { change({ sortBy: value ?? 'newest' }) }} options={[...STORE_CATALOG_SORT_OPTIONS]} clearable={false} />
            <FilterAction>
              <Row gap={2}>
                <IconButton id="ibtnStoreGridView" label="Grid View" tone={view === 'grid' ? 'primary' : 'neutral'} icon={<Icon as={LayoutDashboard} />} onClick={() => { setView('grid') }} />
                <IconButton id="ibtnStoreListView" label="List View" tone={view === 'list' ? 'primary' : 'neutral'} icon={<Icon as={List} />} onClick={() => { setView('list') }} />
                <Button id="btnClearStoreFilters" variant="outline" startIcon={<Icon as={Filter} />} disabled={!hasFilter} onClick={clearFilters}>Clear Filters</Button>
              </Row>
            </FilterAction>
          </FilterBar>
          <Show when={showStrips && featured.length > 0}>
            <PrimaryCard id="cardStoreFeatured" title="Featured">{cards(featured)}</PrimaryCard>
          </Show>
          <Show when={showStrips && arrivals.length > 0}>
            <PrimaryCard id="cardStoreNewArrivals" title="New Arrivals">{cards(arrivals)}</PrimaryCard>
          </Show>
          <Show when={items.error}>
            <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(items.error)}</Alert>
          </Show>
          <Show when={items.isLoading}>
            <PageSpinner />
          </Show>
          <Show when={items.data && items.data.items.length === 0}>
            <EmptyState title="No Items Found" description="Try a different search or filter." action={<Button id="btnNoItemsClearFilters" variant="outline" onClick={clearFilters}>Clear Filters</Button>} />
          </Show>
          <Show when={items.data && items.data.items.length > 0}>
            <PrimaryCard id="cardStoreCatalog" title="Items" description={`${String(items.data?.totalCount ?? 0)} Items`}>
              <Stack gap={4}>
                {cards(items.data?.items ?? [])}
                <Row gap={3} justify="center">
                  <Button id="btnStorePreviousPage" variant="outline" size="sm" startIcon={<Icon as={ChevronLeft} />} disabled={filters.pageIndex === 0 || items.isFetching} onClick={() => { setFilters((current) => ({ ...current, pageIndex: current.pageIndex - 1 })) }}>Previous Page</Button>
                  <Text id="txtStorePageOf">{`Page ${String(filters.pageIndex + 1)} Of ${String(totalPages)}`}</Text>
                  <Button id="btnStoreNextPage" variant="outline" size="sm" endIcon={<Icon as={ChevronRight} />} disabled={filters.pageIndex + 1 >= totalPages || items.isFetching} onClick={() => { setFilters((current) => ({ ...current, pageIndex: current.pageIndex + 1 })) }}>Next Page</Button>
                </Row>
              </Stack>
            </PrimaryCard>
          </Show>
        </Stack>
        <StoreInfoPanel banner={banner.data} orderingEnabled={shopOptions.data?.orderingEnabled === true} deliveryEnabled={shopOptions.data?.deliveryEnabled === true} onlinePaymentEnabled={shopOptions.data?.onlinePaymentAvailable === true} />
      </Grid>
    </Stack>
  )
  //#endregion
}

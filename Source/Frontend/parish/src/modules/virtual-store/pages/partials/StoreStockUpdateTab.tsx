import { useState } from 'react'
import { ChevronLeft, ChevronRight, Filter } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { InputField, Select } from '@app/components/formControls'
import { FilterAction, FilterBar, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, EmptyState, Icon, PageSpinner, PrimaryCard } from '@app/components/ui'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { useStoreItemOptions, useStoreItems } from '../../hooks/useVirtualStore'
import { STORE_STOCK_PAGE_SIZE, emptyStoreStockFilters, lookupOptions, toStoreStockQuery } from '../../utils/virtualStoreUtils'
import { StoreQuantityGridForm } from './StoreQuantityGridForm'

export interface StoreStockUpdateTabProps {
  pageTitle: string
}

/**
 * The Master Stock Update tab of the staff page: the quantity grid as a page of its own. It lists the items that are not archived (search by name, filter by category, 50 a page,
 * bound on the server) with one number each and one reason for all, and saves every number of the page together. A change of page or filter drops the numbers not yet saved;
 * Cancel starts again from the saved numbers.
 */
export function StoreStockUpdateTab({ pageTitle }: StoreStockUpdateTabProps) {
  //#region Hooks
  const options = useStoreItemOptions()
  //#endregion

  //#region States
  const [filters, setFilters] = useState(emptyStoreStockFilters)
  const [searchText, setSearchText] = useState('')
  const [resetCount, setResetCount] = useState(0)
  const search = useDebounce(searchText, appConfig.searchDebounceMs)
  const { data, isLoading, isFetching, error } = useStoreItems(toStoreStockQuery(filters, search))
  const rows = data?.items ?? []
  const hasFilter = searchText !== '' || filters.categoryId !== ''
  const totalPages = Math.max(1, Math.ceil((data?.totalCount ?? 0) / STORE_STOCK_PAGE_SIZE))
  //#endregion

  //#region Handlers
  const clearFilters = () => { setSearchText(''); setFilters(emptyStoreStockFilters()) }
  const restart = () => { setResetCount((count) => count + 1) }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Show when={error ?? options.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error ?? options.error)}</Alert>
      </Show>
      <FilterBar>
        <InputField id="txtSearchStoreStock" label="Search" placeholder="Search by name, code or description" value={searchText} onChange={(e) => { setSearchText(e.target.value); setFilters((current) => ({ ...current, pageIndex: 0 })) }} />
        <Select id="filterStoreStockCategory" label="Category" placeholder="All" value={filters.categoryId} onChange={(value) => { setFilters((current) => ({ ...current, categoryId: value ?? '', pageIndex: 0 })) }} options={lookupOptions(options.data?.categories ?? [])} />
        <FilterAction>
          <Button id="btnClearStoreStockFilters" variant="outline" startIcon={<Icon as={Filter} />} disabled={!hasFilter} onClick={clearFilters}>Clear Filters</Button>
        </FilterAction>
      </FilterBar>
      <Show when={isLoading}>
        <PageSpinner />
      </Show>
      <Show when={data && rows.length === 0}>
        <EmptyState title="No Items Found" description="Try a different search or filter, or add the first item." />
      </Show>
      <Show when={rows.length > 0}>
        <PrimaryCard id="cardStoreStockUpdate" title="Master Stock Update" description={`${String(data?.totalCount ?? 0)} Items. Change the quantity of many items and save them together.`}>
          <Stack gap={4}>
            <StoreQuantityGridForm key={`${String(resetCount)}-${rows.map((row) => row.id).join('-')}`} rows={rows} pageTitle={pageTitle} onClose={restart} />
            <Row gap={3} justify="center">
              <Button id="btnStoreStockPreviousPage" variant="outline" size="sm" startIcon={<Icon as={ChevronLeft} />} disabled={filters.pageIndex === 0 || isFetching} onClick={() => { setFilters((current) => ({ ...current, pageIndex: current.pageIndex - 1 })) }}>Previous Page</Button>
              <Text id="txtStoreStockPageOf">{`Page ${String(filters.pageIndex + 1)} Of ${String(totalPages)}`}</Text>
              <Button id="btnStoreStockNextPage" variant="outline" size="sm" endIcon={<Icon as={ChevronRight} />} disabled={filters.pageIndex + 1 >= totalPages || isFetching} onClick={() => { setFilters((current) => ({ ...current, pageIndex: current.pageIndex + 1 })) }}>Next Page</Button>
            </Row>
          </Stack>
        </PrimaryCard>
      </Show>
    </Stack>
  )
  //#endregion
}

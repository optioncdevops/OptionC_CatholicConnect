import { useMemo, useState } from 'react'
import { Stack, Text } from '@app/components/layout'
import { AlertTriangle, ArrowDown, ChartColumn, History, Layers, SlidersHorizontal, type AppIconComponent } from '@app/components/icons/fontAwesome'
import { Icon, TabPanel, Tabs, type TabItem } from '@app/components/ui'
import { SectionHeading } from '@app/components/portal'
import type { StoreInventoryTab as StoreInventoryTabKey } from '../../types/VirtualStore.types'
import { STORE_INVENTORY_TABS } from '../../utils/storeInventoryUtils'
import { LowStockTab } from './LowStockTab'
import { MovementReportTab } from './MovementReportTab'
import { StockAdjustmentsTab } from './StockAdjustmentsTab'
import { StockBalanceTab } from './StockBalanceTab'
import { StockHistoryTab } from './StockHistoryTab'
import { StockInGrid } from './StockInGrid'

/** The icon of each sub-tab. */
const TAB_ICONS: Record<StoreInventoryTabKey, AppIconComponent> = {
  balance: Layers, stockIn: ArrowDown, stockOut: ArrowDown, adjustments: SlidersHorizontal, history: History, report: ChartColumn, lowStock: AlertTriangle,
}

export interface StoreInventoryTabProps {
  pageTitle: string
  /** True with Read/Write on the Store Inventory feature (119): the posting tabs and the row actions are shown. */
  canWrite: boolean
  /** The sub-tab the tab opens with (from a link of the item form), or undefined for the Stock Balance. */
  initialTab?: StoreInventoryTabKey
  /** The count of presses of the Stock In button of the page header: the Stock In sub-tab opens when it changes. */
  stockInRequest: number
  /** Tells the page which sub-tab is open, so its header shows the right button. */
  onSubTabChange: (tab: StoreInventoryTabKey) => void
}

/**
 * The Inventory tab of the staff page (feature 119): the stock ledger of the store. Sub-tabs Stock Balance, Stock In, Stock Adjustment, Stock History, Movement Report and
 * Low Stock. The quantity of an item is never typed on the item: it is the sum of its movements, so every change of stock is posted here with its date, reason and user.
 */
export function StoreInventoryTab({ pageTitle, canWrite, initialTab, stockInRequest, onSubTabChange }: StoreInventoryTabProps) {
  //#region States
  const [tab, setTab] = useState<StoreInventoryTabKey>(initialTab ?? 'balance')
  const [itemSearch, setItemSearch] = useState('')
  const [handledStockIn, setHandledStockIn] = useState(stockInRequest)
  //#endregion

  //#region Functions
  const tabs = useMemo<TabItem<StoreInventoryTabKey>[]>(
    () => STORE_INVENTORY_TABS.filter((item) => item.key !== 'stockOut' && (canWrite || (item.key !== 'stockIn' && item.key !== 'adjustments'))).map((item) => ({ key: item.key, id: item.id, label: item.label, icon: <Icon as={TAB_ICONS[item.key]} /> })),
    [canWrite],
  )
  /** Opens a sub-tab; an item chosen on a row of the Stock Balance or Low Stock tab arrives as the search text of the posting grid, so only that item is shown. */
  const open = (next: StoreInventoryTabKey, _itemId?: number, search?: string) => { setItemSearch(search ?? ''); setTab(next); onSubTabChange(next) }

  if (stockInRequest !== handledStockIn) {
    setHandledStockIn(stockInRequest)
    setTab('stockIn')
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Text id="txtInventorySubtitle" tone="muted">Record every change of stock here. Posted movements are never deleted: a correction is a linked reversal.</Text>
      <Tabs id="tabsStoreInventory" items={tabs} value={tab} onChange={open} />
      <TabPanel tabsId="tabsStoreInventory" tabKey={tab} tabId={tabs.find((item) => item.key === tab)?.id}>
        {tab === 'balance' ? (
          <Stack gap={6}>
            <StockBalanceTab pageTitle={pageTitle} canWrite={canWrite} onOpen={open} />
            <Stack gap={4}>
              <SectionHeading id="hdgStoreMovementReport" title="Movement Report" />
              <MovementReportTab pageTitle={pageTitle} />
            </Stack>
          </Stack>
        ) : null}
        {tab === 'stockIn' ? <StockInGrid pageTitle={pageTitle} initialSearch={itemSearch} /> : null}
        {tab === 'adjustments' ? <StockAdjustmentsTab pageTitle={pageTitle} initialSearch={itemSearch} /> : null}
        {tab === 'history' ? <StockHistoryTab pageTitle={pageTitle} canWrite={canWrite} /> : null}
        {tab === 'lowStock' ? <LowStockTab pageTitle={pageTitle} canWrite={canWrite} onOpen={open} /> : null}
      </TabPanel>
    </Stack>
  )
  //#endregion
}

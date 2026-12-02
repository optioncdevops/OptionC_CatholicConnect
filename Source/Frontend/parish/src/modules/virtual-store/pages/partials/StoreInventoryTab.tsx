import { useMemo, useState } from 'react'
import { Stack, Text } from '@app/components/layout'
import { AlertTriangle, ArrowDown, ArrowUp, ChartColumn, History, Layers, SlidersHorizontal, type AppIconComponent } from '@app/components/icons/fontAwesome'
import { ButtonNavbar, Icon, TabPanel, type ButtonNavbarItem } from '@app/components/ui'
import type { StoreInventoryTab as StoreInventoryTabKey } from '../../types/VirtualStore.types'
import { STORE_INVENTORY_TABS } from '../../utils/storeInventoryUtils'
import { LowStockTab } from './LowStockTab'
import { MovementReportTab } from './MovementReportTab'
import { StockAdjustmentsTab } from './StockAdjustmentsTab'
import { StockBalanceTab } from './StockBalanceTab'
import { StockHistoryTab } from './StockHistoryTab'
import { StockInForm } from './StockInForm'
import { StockOutForm } from './StockOutForm'

/** The icon of each sub-tab. */
const TAB_ICONS: Record<StoreInventoryTabKey, AppIconComponent> = {
  balance: Layers, stockIn: ArrowDown, stockOut: ArrowUp, adjustments: SlidersHorizontal, history: History, report: ChartColumn, lowStock: AlertTriangle,
}

export interface StoreInventoryTabProps {
  pageTitle: string
  /** True with Read/Write on the Store Inventory feature (119): the posting tabs and the row actions are shown. */
  canWrite: boolean
  /** The sub-tab the tab opens with (from a link of the item form), or undefined for the Stock Balance. */
  initialTab?: StoreInventoryTabKey
  /** The item the posting forms open with, or undefined. */
  initialItemId?: number
  /** The count of presses of the Stock In button of the page header: the Stock In sub-tab opens when it changes. */
  stockInRequest: number
  /** Tells the page which sub-tab is open, so its header shows the right button. */
  onSubTabChange: (tab: StoreInventoryTabKey) => void
}

/**
 * The Inventory tab of the staff page (feature 119): the stock ledger of the store. Sub-tabs Stock Balance, Stock In, Stock Out, Adjustments, Stock History, Movement Report and
 * Low Stock. The quantity of an item is never typed on the item: it is the sum of its movements, so every change of stock is posted here with its date, reason and user.
 */
export function StoreInventoryTab({ pageTitle, canWrite, initialTab, initialItemId, stockInRequest, onSubTabChange }: StoreInventoryTabProps) {
  //#region States
  const [tab, setTab] = useState<StoreInventoryTabKey>(initialTab ?? 'balance')
  const [itemId, setItemId] = useState<number | undefined>(initialItemId)
  const [handledStockIn, setHandledStockIn] = useState(stockInRequest)
  //#endregion

  //#region Functions
  const tabs = useMemo<ButtonNavbarItem<StoreInventoryTabKey>[]>(
    () => STORE_INVENTORY_TABS.filter((item) => canWrite || (item.key !== 'stockIn' && item.key !== 'stockOut' && item.key !== 'adjustments')).map((item) => ({ key: item.key, id: item.id, label: item.label, icon: <Icon as={TAB_ICONS[item.key]} /> })),
    [canWrite],
  )
  const open = (next: StoreInventoryTabKey, id?: number) => { setItemId(id); setTab(next); onSubTabChange(next) }

  if (stockInRequest !== handledStockIn) {
    setHandledStockIn(stockInRequest)
    setItemId(undefined)
    setTab('stockIn')
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Text id="txtInventorySubtitle" tone="muted">Record every change of stock here. Posted movements are never deleted: a correction is a linked reversal.</Text>
      <ButtonNavbar id="navStoreInventory" ariaLabel="Choose Section" items={tabs} value={tab} onChange={(next) => { open(next) }} />
      <TabPanel tabsId="tabsStoreInventory" tabKey={tab} tabId={tabs.find((item) => item.key === tab)?.id}>
        {tab === 'balance' ? <StockBalanceTab pageTitle={pageTitle} canWrite={canWrite} onOpen={open} /> : null}
        {tab === 'stockIn' ? <StockInForm key={itemId ?? 0} pageTitle={pageTitle} initialItemId={itemId} /> : null}
        {tab === 'stockOut' ? <StockOutForm key={itemId ?? 0} pageTitle={pageTitle} initialItemId={itemId} /> : null}
        {tab === 'adjustments' ? <StockAdjustmentsTab pageTitle={pageTitle} initialItemId={itemId} /> : null}
        {tab === 'history' ? <StockHistoryTab pageTitle={pageTitle} canWrite={canWrite} /> : null}
        {tab === 'report' ? <MovementReportTab pageTitle={pageTitle} /> : null}
        {tab === 'lowStock' ? <LowStockTab pageTitle={pageTitle} canWrite={canWrite} onOpen={open} /> : null}
      </TabPanel>
    </Stack>
  )
  //#endregion
}

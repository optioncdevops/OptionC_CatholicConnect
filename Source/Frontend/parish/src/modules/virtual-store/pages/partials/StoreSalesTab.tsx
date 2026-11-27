import { useMemo, useState } from 'react'
import { Stack, Text } from '@app/components/layout'
import { TabPanel, Tabs, type TabItem } from '@app/components/ui'
import type { StoreSalesSubTab } from '../../types/StoreSales.types'
import { STORE_SALES_TABS } from '../../utils/storeSalesUtils'
import { NewSaleForm } from './NewSaleForm'
import { SalesHistoryTab } from './SalesHistoryTab'
import { SalesSettingsTab } from './SalesSettingsTab'

export interface StoreSalesTabProps {
  pageTitle: string
  /** True with Read/Write on the Store Sales feature (120): the New Sale tab is shown. */
  canWrite: boolean
  /** True with Read on the Store Settings feature (118): the Sales Settings tab is shown. */
  canReadSettings: boolean
  /** True with Read/Write on the Store Settings feature (118): the Sales Settings can be saved. */
  canWriteSettings: boolean
}

/**
 * The Sales tab of the staff page (feature 120): New Sale (a walk-in customer or a member, items, discount, tax and payments), Sales History (the receipts, newest first) and, with the
 * right on Store Settings, Sales Settings. A sale posts a Sale movement to the stock ledger and a receipt number; it is never edited or deleted, a return corrects it.
 */
export function StoreSalesTab({ pageTitle, canWrite, canReadSettings, canWriteSettings }: StoreSalesTabProps) {
  //#region States
  const [tab, setTab] = useState<StoreSalesSubTab>(canWrite ? 'newSale' : 'history')
  const [receiptId, setReceiptId] = useState<number>()
  //#endregion

  //#region Functions
  const tabs = useMemo<TabItem<StoreSalesSubTab>[]>(
    () => STORE_SALES_TABS.filter((item) => (item.key === 'newSale' ? canWrite : item.key === 'settings' ? canReadSettings : true)).map((item) => ({ key: item.key, id: item.id, label: item.label })),
    [canWrite, canReadSettings],
  )
  const sold = (saleId: number) => { setReceiptId(saleId); setTab('history') }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Text id="txtSalesSubtitle" tone="muted">Sell items over the counter. Every sale gets a receipt number and takes its items out of stock. A mistake is corrected by a return, never by editing the sale.</Text>
      <Tabs id="tabsStoreSales" items={tabs} value={tab} onChange={(next) => { setReceiptId(undefined); setTab(next) }} />
      <TabPanel tabsId="tabsStoreSales" tabKey={tab} tabId={tabs.find((item) => item.key === tab)?.id}>
        {tab === 'newSale' ? <NewSaleForm pageTitle={pageTitle} onSold={sold} /> : null}
        {tab === 'history' ? <SalesHistoryTab key={receiptId ?? 0} pageTitle={pageTitle} initialSaleId={receiptId} /> : null}
        {tab === 'settings' ? <SalesSettingsTab pageTitle={pageTitle} canWrite={canWriteSettings} /> : null}
      </TabPanel>
    </Stack>
  )
  //#endregion
}

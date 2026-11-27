import { useMemo, useState } from 'react'
import { Stack } from '@app/components/layout'
import { TabPanel, Tabs, type TabItem } from '@app/components/ui'
import type { StoreOrdersSubTab } from '../../types/StoreOrders.types'
import { STORE_ORDERS_TABS } from '../../utils/storeOrdersUtils'
import { OrderQueueTab } from './OrderQueueTab'
import { OrderSettingsTab } from './OrderSettingsTab'

export interface StoreOrdersTabProps {
  pageTitle: string
  /** True with Read/Write on the Store Orders feature (123): an order can be moved on, completed, extended or cancelled. */
  canWrite: boolean
  /** True with Read on the Store Settings feature (118): the Order Settings tab is shown. */
  canReadSettings: boolean
  /** True with Read/Write on the Store Settings feature (118): the Order Settings can be saved. */
  canWriteSettings: boolean
}

/** The Orders tab of the staff page (feature 123): the Order Queue and, with the right on Store Settings, the Order Settings. */
export function StoreOrdersTab({ pageTitle, canWrite, canReadSettings, canWriteSettings }: StoreOrdersTabProps) {
  //#region States
  const [tab, setTab] = useState<StoreOrdersSubTab>('queue')
  //#endregion

  //#region Functions
  const tabs = useMemo<TabItem<StoreOrdersSubTab>[]>(() => STORE_ORDERS_TABS.filter((item) => item.key !== 'settings' || canReadSettings).map((item) => ({ key: item.key, id: item.id, label: item.label })), [canReadSettings])
  const activeTab = tabs.some((item) => item.key === tab) ? tab : 'queue'
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Tabs id="tabsStoreOrders" items={tabs} value={activeTab} onChange={setTab} />
      <TabPanel tabsId="tabsStoreOrders" tabKey={activeTab} tabId={tabs.find((item) => item.key === activeTab)?.id}>
        {activeTab === 'queue' ? <OrderQueueTab pageTitle={pageTitle} canWrite={canWrite} /> : null}
        {activeTab === 'settings' ? <OrderSettingsTab pageTitle={pageTitle} canWrite={canWriteSettings} /> : null}
      </TabPanel>
    </Stack>
  )
  //#endregion
}

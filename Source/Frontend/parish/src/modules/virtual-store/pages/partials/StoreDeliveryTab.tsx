import { useState } from 'react'
import { Stack } from '@app/components/layout'
import { TabPanel, Tabs } from '@app/components/ui'
import type { StoreDeliverySubTab } from '../../types/StoreDelivery.types'
import { STORE_DELIVERY_TABS } from '../../utils/storeDeliveryUtils'
import { DeliveryQueueTab } from './DeliveryQueueTab'
import { DeliveryZonesTab } from './DeliveryZonesTab'

export interface StoreDeliveryTabProps {
  pageTitle: string
  /** True with Read/Write on the Store Delivery feature (125): orders can be moved on and zones changed. */
  canWrite: boolean
}

/** The Delivery tab of the staff page (feature 125): the Delivery Queue and the Delivery Zones. The delivery settings are in the Order Settings of the Orders tab. */
export function StoreDeliveryTab({ pageTitle, canWrite }: StoreDeliveryTabProps) {
  //#region States
  const [tab, setTab] = useState<StoreDeliverySubTab>('queue')
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Tabs id="tabsStoreDelivery" items={STORE_DELIVERY_TABS.map((item) => ({ key: item.key, id: item.id, label: item.label }))} value={tab} onChange={setTab} />
      <TabPanel tabsId="tabsStoreDelivery" tabKey={tab} tabId={STORE_DELIVERY_TABS.find((item) => item.key === tab)?.id}>
        {tab === 'queue' ? <DeliveryQueueTab pageTitle={pageTitle} canWrite={canWrite} /> : null}
        {tab === 'zones' ? <DeliveryZonesTab pageTitle={pageTitle} canWrite={canWrite} /> : null}
      </TabPanel>
    </Stack>
  )
  //#endregion
}

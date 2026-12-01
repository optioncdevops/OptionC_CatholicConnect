import { useState } from 'react'
import { Stack } from '@app/components/layout'
import { ChartColumn, ListTodo, MapPin, type AppIconComponent } from '@app/components/icons/fontAwesome'
import { ButtonNavbar, Icon, TabPanel } from '@app/components/ui'
import type { StoreDeliverySubTab } from '../../types/StoreDelivery.types'
import { STORE_DELIVERY_TABS } from '../../utils/storeDeliveryUtils'
import { DeliveryQueueTab } from './DeliveryQueueTab'
import { DeliveryReportTab } from './DeliveryReportTab'
import { DeliveryZonesTab } from './DeliveryZonesTab'

/** The icon of each sub-tab. */
const TAB_ICONS: Record<StoreDeliverySubTab, AppIconComponent> = { queue: ListTodo, zones: MapPin, report: ChartColumn }

export interface StoreDeliveryTabProps {
  pageTitle: string
  /** True with Read/Write on the Store Delivery feature (125): orders can be moved on and zones changed. */
  canWrite: boolean
  /** The count of presses of the Add Zone button of the page header: passed to the zones. */
  addRequest: number
  /** Tells the page which sub-tab is open, so its header shows the right Add button. */
  onSubTabChange: (tab: StoreDeliverySubTab) => void
}

/** The Delivery tab of the staff page (feature 125): the Delivery Queue, the Delivery Zones and the Delivery Report. The delivery settings are in the Store Settings tab, under Orders And Delivery. */
export function StoreDeliveryTab({ pageTitle, canWrite, addRequest, onSubTabChange }: StoreDeliveryTabProps) {
  //#region States
  const [tab, setTab] = useState<StoreDeliverySubTab>('queue')
  //#endregion

  //#region Handlers
  const changeTab = (next: StoreDeliverySubTab) => {
    setTab(next)
    onSubTabChange(next)
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <ButtonNavbar id="navStoreDelivery" ariaLabel="Choose Section" items={STORE_DELIVERY_TABS.map((item) => ({ key: item.key, id: item.id, label: item.label, icon: <Icon as={TAB_ICONS[item.key]} /> }))} value={tab} onChange={changeTab} />
      <TabPanel tabsId="tabsStoreDelivery" tabKey={tab} tabId={STORE_DELIVERY_TABS.find((item) => item.key === tab)?.id}>
        {tab === 'queue' ? <DeliveryQueueTab pageTitle={pageTitle} canWrite={canWrite} /> : null}
        {tab === 'zones' ? <DeliveryZonesTab pageTitle={pageTitle} canWrite={canWrite} addRequest={addRequest} /> : null}
        {tab === 'report' ? <DeliveryReportTab pageTitle={pageTitle} /> : null}
      </TabPanel>
    </Stack>
  )
  //#endregion
}

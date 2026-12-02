import { useEffect, useMemo, useState } from 'react'
import { Stack, Text } from '@app/components/layout'
import { BadgePercent, ClipboardList, CreditCard, Store, type AppIconComponent } from '@app/components/icons/fontAwesome'
import { ButtonNavbar, Icon, TabPanel, type ButtonNavbarItem } from '@app/components/ui'
import type { StoreSettingsSubTab } from '../../types/VirtualStore.types'
import { STORE_SETTINGS_TABS } from '../../utils/virtualStoreUtils'
import { OrderSettingsTab } from './OrderSettingsTab'
import { PaymentSettingsTab } from './PaymentSettingsTab'
import { SalesSettingsTab } from './SalesSettingsTab'
import { StoreSettingsTab } from './StoreSettingsTab'

/** The icon of each section. */
const TAB_ICONS: Record<StoreSettingsSubTab, AppIconComponent> = { general: Store, orders: ClipboardList, sales: BadgePercent, payments: CreditCard }

export interface StoreSettingsSectionsTabProps {
  pageTitle: string
  /** True with Read on the Store Settings feature (118): the Store, Orders And Delivery and Sales sections are shown. */
  canReadStore: boolean
  /** True with Read/Write on the Store Settings feature (118): those sections can be saved. */
  canWriteStore: boolean
  /** True with Read on the Store Online Payment feature (126): the Online Payment section is shown. */
  canReadPayments: boolean
  /** True with Read/Write on the Store Online Payment feature (126): the payment settings and the merchant account can be saved. */
  canWritePayments: boolean
  /** Told the label of the open section (Store, Orders And Delivery, Sales, Online Payment), so the page can name its top band after it. */
  onSectionChange?: (label: string | undefined) => void
}

/**
 * The Store Settings tab of the staff page: every setting of the store in one place, as sections. Store (on or off, name, hours, contact, what members see), Orders And Delivery (ordering,
 * the hold, the limits, pickup instructions, delivery), Sales (tax, receipts, returns, discounts) and Online Payment (card payment on or off, pay at pickup, the hold, the merchant account).
 * Each section keeps its own right: Store, Orders And Delivery and Sales need the Store Settings right (118), Online Payment needs the Store Online Payment right (126).
 */
export function StoreSettingsSectionsTab({ pageTitle, canReadStore, canWriteStore, canReadPayments, canWritePayments, onSectionChange }: StoreSettingsSectionsTabProps) {
  //#region States
  const [tab, setTab] = useState<StoreSettingsSubTab>('general')
  //#endregion

  //#region Functions
  const tabs = useMemo<ButtonNavbarItem<StoreSettingsSubTab>[]>(
    () => STORE_SETTINGS_TABS.filter((item) => (item.key === 'payments' ? canReadPayments : canReadStore)).map((item) => ({ key: item.key, id: item.id, label: item.label, icon: <Icon as={TAB_ICONS[item.key]} /> })),
    [canReadStore, canReadPayments],
  )
  const activeTab = tabs.some((item) => item.key === tab) ? tab : tabs[0]?.key
  const activeLabel = STORE_SETTINGS_TABS.find((item) => item.key === activeTab)?.label
  useEffect(() => { onSectionChange?.(activeLabel) }, [activeLabel, onSectionChange])
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Text id="txtStoreSettingsSubtitle" tone="muted">Every setting of the store is here: the store itself, how members order, how sales are recorded and how members pay online.</Text>
      <ButtonNavbar id="navStoreSettings" ariaLabel="Choose Section" items={tabs} value={activeTab ?? 'general'} onChange={setTab} />
      <TabPanel tabsId="tabsStoreSettings" tabKey={activeTab ?? 'general'} tabId={tabs.find((item) => item.key === activeTab)?.id}>
        {activeTab === 'general' ? <StoreSettingsTab pageTitle={pageTitle} canWrite={canWriteStore} /> : null}
        {activeTab === 'orders' ? <OrderSettingsTab pageTitle={pageTitle} canWrite={canWriteStore} /> : null}
        {activeTab === 'sales' ? <SalesSettingsTab pageTitle={pageTitle} canWrite={canWriteStore} /> : null}
        {activeTab === 'payments' ? <PaymentSettingsTab pageTitle={pageTitle} canWrite={canWritePayments} /> : null}
      </TabPanel>
    </Stack>
  )
  //#endregion
}

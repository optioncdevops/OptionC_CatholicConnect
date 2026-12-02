import { useState } from 'react'
import { Stack, Text } from '@app/components/layout'
import { CalendarDays, CreditCard, Tags, type AppIconComponent } from '@app/components/icons/fontAwesome'
import { ButtonNavbar, Icon, TabPanel, type ButtonNavbarItem } from '@app/components/ui'
import type { StoreReportsSubTab } from '../../types/StoreSales.types'
import { STORE_REPORTS_TABS } from '../../utils/storeSalesUtils'
import { DailySalesReport } from './DailySalesReport'
import { ItemSalesReport } from './ItemSalesReport'
import { PaymentSummaryReport } from './PaymentSummaryReport'

export interface StoreReportsTabProps {
  pageTitle: string
}

/** The sub-tabs of the Reports tab as the tab strip draws them. */
const TAB_ICONS: Record<StoreReportsSubTab, AppIconComponent> = { daily: CalendarDays, items: Tags, payments: CreditCard }

const REPORT_TABS: ButtonNavbarItem<StoreReportsSubTab>[] = STORE_REPORTS_TABS.map((item) => ({ key: item.key, id: item.id, label: item.label, icon: <Icon as={TAB_ICONS[item.key]} /> }))

/**
 * The Reports tab of the staff page (feature 122, the Admin and the Pastor by default): Daily Sales, Item Sales and Payment Summary for a period, each with Export To Excel. The
 * figures are read from the saved sales and returns, so they do not change when a price or the tax rate changes later.
 */
export function StoreReportsTab({ pageTitle }: StoreReportsTabProps) {
  //#region States
  const [tab, setTab] = useState<StoreReportsSubTab>('daily')
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Text id="txtReportsSubtitle" tone="muted">Sales reports for a period. Money is shown in the currency of Store Settings.</Text>
      <ButtonNavbar id="navStoreReports" ariaLabel="Choose Report" items={REPORT_TABS} value={tab} onChange={setTab} />
      <TabPanel tabsId="tabsStoreReports" tabKey={tab} tabId={REPORT_TABS.find((item) => item.key === tab)?.id}>
        {tab === 'daily' ? <DailySalesReport pageTitle={pageTitle} /> : null}
        {tab === 'items' ? <ItemSalesReport pageTitle={pageTitle} /> : null}
        {tab === 'payments' ? <PaymentSummaryReport pageTitle={pageTitle} /> : null}
      </TabPanel>
    </Stack>
  )
  //#endregion
}

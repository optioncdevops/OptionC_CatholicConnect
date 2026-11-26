import { useMemo, useState } from 'react'
import { Plus } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { PageHeader, Stack, Text } from '@app/components/layout'
import { Button, Icon, TabPanel, Tabs, type TabItem } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { STORE_PATHS } from '../utils/virtualStoreUtils'
import { StaffCategoriesTab } from './partials/StaffCategoriesTab'
import { StaffItemsTab } from './partials/StaffItemsTab'
import { StoreMemberView } from './partials/StoreMemberView'
import { StoreOverviewTab, type StoreStaffTab } from './partials/StoreOverviewTab'
import { StoreStockUpdateTab } from './partials/StoreStockUpdateTab'

const PAGE_TITLE = 'Virtual Store'

/**
 * Virtual Store (menu feature 117, `/virtual-store`): an information-only catalogue of the items the parish has and the quantity available, with no cart, order or payment.
 * One page for every role. A Read Only role (the Member among them) sees the card catalogue. A Read/Write role (Admin, Pastor, Staff) sees an Add Item button and the tabs
 * Virtual Store (the dashboard), Items, Category and Master Stock Update; the Store Settings (feature 118) open from the Quick Actions of the dashboard, on a page of their own.
 */
export default function VirtualStorePage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(STORE_PATHS.list)
  const settingsAccess = useFeatureAccess(STORE_PATHS.settingsRights)
  //#endregion

  //#region States
  const [tab, setTab] = useState<StoreStaffTab>('overview')
  //#endregion

  //#region Functions
  const tabs = useMemo<TabItem<StoreStaffTab>[]>(() => [
    { key: 'overview', id: 'tabStoreOverview', label: 'Virtual Store' },
    { key: 'items', id: 'tabStoreItems', label: 'Items' },
    { key: 'categories', id: 'tabStoreCategories', label: 'Category' },
    { key: 'stock', id: 'tabStoreStock', label: 'Master Stock Update' },
  ], [])
  //#endregion

  //#region Render
  if (!access.canWrite) {
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
        <Text id="txtStoreSubtitle" tone="muted">Browse items available at our Parish Store</Text>
        <StoreMemberView />
      </Stack>
    )
  }

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={<Button id="btnAddStoreItem" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-store-item') }}>Add Item</Button>} />
      <Text id="txtStoreSubtitle" tone="muted">Manage parish store items, categories, stock availability and publishing.</Text>
      <Tabs id="tabsVirtualStore" items={tabs} value={tab} onChange={setTab} />
      <TabPanel tabsId="tabsVirtualStore" tabKey={tab} tabId={tabs.find((item) => item.key === tab)?.id}>
        {tab === 'overview' ? <StoreOverviewTab pageTitle={PAGE_TITLE} canOpenSettings={settingsAccess.canRead} onSelectTab={setTab} /> : null}
        {tab === 'items' ? <StaffItemsTab pageTitle={PAGE_TITLE} canWrite /> : null}
        {tab === 'categories' ? <StaffCategoriesTab pageTitle={PAGE_TITLE} canWrite /> : null}
        {tab === 'stock' ? <StoreStockUpdateTab pageTitle={PAGE_TITLE} /> : null}
      </TabPanel>
    </Stack>
  )
  //#endregion
}

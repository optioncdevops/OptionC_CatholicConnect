import { useMemo, useState } from 'react'
import { ChartColumn, CreditCard, FileText, LayoutDashboard, Layers, Plus, RotateCcw, Settings, Tag } from '@app/components/icons/fontAwesome'
import { useLocation, useNavigate } from 'react-router-dom'
import { PageHeader, PagePanel, Show, Stack, Text } from '@app/components/layout'
import { Button, ButtonNavbar, Icon, TabPanel, type ButtonNavbarItem } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import type { StoreInventoryTab as StoreInventorySubTab, StoreMasterTab as StoreMasterSubTab, StoreStaffTab } from '../types/VirtualStore.types'
import { STORE_INVENTORY_PATHS, storeInventoryOpenFrom, storeStaffTabFrom } from '../utils/storeInventoryUtils'
import { STORE_DELIVERY_PATHS } from '../utils/storeDeliveryUtils'
import { STORE_ORDER_PATHS } from '../utils/storeOrdersUtils'
import { STORE_PAYMENT_PATHS } from '../utils/storePaymentUtils'
import { STORE_SALES_PATHS } from '../utils/storeSalesUtils'
import { STORE_PATHS } from '../utils/virtualStoreUtils'
import { StaffItemsTab } from './partials/StaffItemsTab'
import { StoreMasterTab } from './partials/StoreMasterTab'
import { StoreInventoryTab } from './partials/StoreInventoryTab'
import { StoreMemberView } from './partials/StoreMemberView'
import { StorePaymentsTab } from './partials/StorePaymentsTab'
import { StoreOverviewTab } from './partials/StoreOverviewTab'
import { StoreReportsTab } from './partials/StoreReportsTab'
import { StoreReturnsTab } from './partials/StoreReturnsTab'
import { StoreSalesTab } from './partials/StoreSalesTab'
import { StoreShopView } from './partials/StoreShopView'

const PAGE_TITLE = 'Parish Store'

/**
 * Parish Store (menu feature 117, `/virtual-store`): the parish store, one page for every role. A Read Only role (the Member among them) sees the card catalogue of the items the
 * parish has and the quantity available. A Read/Write role (Admin, Pastor, Staff) sees an Add Item button on the Items tab (the Dashboard has Add New Item in Quick Actions) and the tabs Dashboard, Items, Inventory (the stock ledger,
 * feature 119), Receipts (feature 120), Orders (feature 123), Delivery (feature 125), Payments (feature 126: payment queue and report), Returns (feature 121), Reports (feature 122) and Store Settings (feature 118, its own page since 2026-12-04: /store-settings); the Master tab (the sub-tabs Category and Unit, since 2026-12-09): a tab appears only when the role has its right. `location.state` can open a tab (`{ tab, inventoryTab, itemId }`).
 */
export default function VirtualStorePage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state } = useLocation()
  const access = useFeatureAccess(STORE_PATHS.list)
  const settingsAccess = useFeatureAccess(STORE_PATHS.settingsRights)
  const inventoryAccess = useFeatureAccess(STORE_INVENTORY_PATHS.rights)
  const salesAccess = useFeatureAccess(STORE_SALES_PATHS.rights)
  const ordersAccess = useFeatureAccess(STORE_ORDER_PATHS.ordersRights)
  const deliveryAccess = useFeatureAccess(STORE_DELIVERY_PATHS.rights)
  const paymentsAccess = useFeatureAccess(STORE_PAYMENT_PATHS.rights)
  const shopAccess = useFeatureAccess(STORE_ORDER_PATHS.shopRights)
  const returnsAccess = useFeatureAccess(STORE_SALES_PATHS.returnsRights)
  const reportsAccess = useFeatureAccess(STORE_SALES_PATHS.reportsRights)
  const canRefund = paymentsAccess.canWrite && returnsAccess.canWrite
  //#endregion

  //#region States
  // The Orders and Delivery are sections of the Receipts page: a link that asks for the orders or the delivery tab (the print pages, the payment return) opens that section.
  const requestedTab = useMemo(() => storeStaffTabFrom(state), [state])
  const [tab, setTab] = useState<StoreStaffTab>(() => (requestedTab === 'orders' || requestedTab === 'delivery' ? 'sales' : requestedTab) ?? 'overview')
  /** Counts the presses of the Add Sale button of the Receipts tab: the tab opens the New Sale dialog when the count changes. */
  const [saleRequest, setSaleRequest] = useState(0)
  const inventoryOpen = useMemo(() => storeInventoryOpenFrom(state), [state])
  const [inventorySubTab, setInventorySubTab] = useState<StoreInventorySubTab>(() => inventoryOpen.inventoryTab ?? 'balance')
  /** Counts the presses of the Stock In button of the page header: the Inventory tab opens its Stock In sub-tab when the count changes. */
  const [stockInRequest, setStockInRequest] = useState(0)
  /** The open sub-tab of the Master tab, and the count of presses of its Add button in the page header. */
  const [masterSubTab, setMasterSubTab] = useState<StoreMasterSubTab>('category')
  const [masterAddRequest, setMasterAddRequest] = useState(0)
  //#endregion

  //#region Handlers
  const changeTab = (next: StoreStaffTab) => {
    setTab(next)
    setInventorySubTab(inventoryOpen.inventoryTab ?? 'balance')
  }

  const requestStockIn = () => {
    setInventorySubTab('stockIn')
    setStockInRequest((current) => current + 1)
  }
  //#endregion

  //#region Functions
  const tabs = useMemo<ButtonNavbarItem<StoreStaffTab>[]>(() => [
    { key: 'overview', id: 'tabStoreOverview', label: 'Dashboard', icon: <Icon as={LayoutDashboard} /> },
    { key: 'items', id: 'tabStoreItems', label: 'Items', icon: <Icon as={Tag} /> },
    { key: 'master', id: 'tabStoreMaster', label: 'Master', icon: <Icon as={Settings} /> },
    ...(inventoryAccess.canRead ? [{ key: 'inventory' as const, id: 'tabStoreInventory', label: 'Inventory', icon: <Icon as={Layers} /> }] : []),
    ...(ordersAccess.canRead ? [{ key: 'sales' as const, id: 'tabStoreReceipts', label: 'Receipts', icon: <Icon as={FileText} /> }] : []),
    ...(paymentsAccess.canRead ? [{ key: 'payments' as const, id: 'tabStorePayments', label: 'Payments', icon: <Icon as={CreditCard} /> }] : []),
    ...(returnsAccess.canRead ? [{ key: 'returns' as const, id: 'tabStoreReturns', label: 'Returns', icon: <Icon as={RotateCcw} /> }] : []),
    ...(reportsAccess.canRead ? [{ key: 'reports' as const, id: 'tabStoreReports', label: 'Reports', icon: <Icon as={ChartColumn} /> }] : []),
  ], [inventoryAccess.canRead, ordersAccess.canRead, paymentsAccess.canRead, returnsAccess.canRead, reportsAccess.canRead])
  const activeTab = tabs.some((item) => item.key === tab) ? tab : 'overview'
  const tabLabel = tabs.find((item) => item.key === activeTab)?.label
  // Each tab names itself in the header of its card (Receipts, Orders ...); the Dashboard, the landing tab, keeps the name of the page, and a settings section keeps its own name.
  const headerTitle = typeof tabLabel === 'string' ? tabLabel : PAGE_TITLE
  //#endregion

  //#region Render
  if (!access.canWrite) {
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
        <Text id="txtStoreSubtitle" tone="muted">Browse items available at our Parish Store</Text>
        {shopAccess.canRead ? <StoreShopView pageTitle={PAGE_TITLE} /> : <StoreMemberView />}
      </Stack>
    )
  }

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={headerTitle}
        actions={(
          <>
            <Show when={activeTab === 'items'}>
              <Button id="btnAddStoreItem" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-store-item') }}>Add Item</Button>
            </Show>
            <Show when={activeTab === 'master'}>
              <Button id={masterSubTab === 'category' ? 'btnAddStoreCategory' : 'btnAddStoreUnit'} startIcon={<Icon as={Plus} />} onClick={() => { setMasterAddRequest((current) => current + 1) }}>{masterSubTab === 'category' ? 'Add Category' : 'Add Unit'}</Button>
            </Show>
            <Show when={activeTab === 'sales' && salesAccess.canWrite}>
              <Button id="btnAddStoreSale" startIcon={<Icon as={Plus} />} onClick={() => { setSaleRequest((current) => current + 1) }}>Add Sale</Button>
            </Show>
            <Show when={activeTab === 'inventory' && inventoryAccess.canWrite && inventorySubTab === 'balance'}>
              <Button id="btnStockBalanceStockIn" startIcon={<Icon as={Plus} />} onClick={requestStockIn}>Stock In</Button>
            </Show>
          </>
        )}
      />
      <PagePanel>
        <ButtonNavbar id="navVirtualStore" ariaLabel="Choose Section" items={tabs} value={activeTab} onChange={changeTab} />
      </PagePanel>
      <TabPanel tabsId="tabsVirtualStore" tabKey={activeTab} tabId={tabs.find((item) => item.key === activeTab)?.id}>
        {activeTab === 'overview' ? <StoreOverviewTab pageTitle={PAGE_TITLE} canOpenSettings={settingsAccess.canRead} canOpenInventory={inventoryAccess.canRead} onSelectTab={changeTab} /> : null}
        {activeTab === 'items' ? <StaffItemsTab pageTitle={PAGE_TITLE} canWrite /> : null}
        {activeTab === 'master' ? <StoreMasterTab pageTitle={PAGE_TITLE} subTab={masterSubTab} addRequest={masterAddRequest} onSubTabChange={setMasterSubTab} /> : null}
        {activeTab === 'inventory' ? <StoreInventoryTab pageTitle={PAGE_TITLE} canWrite={inventoryAccess.canWrite} initialTab={inventoryOpen.inventoryTab} stockInRequest={stockInRequest} onSubTabChange={setInventorySubTab} /> : null}
        {activeTab === 'sales' ? <StoreSalesTab pageTitle={PAGE_TITLE} canWriteOrders={ordersAccess.canWrite} canOpenDelivery={deliveryAccess.canRead} canWriteDelivery={deliveryAccess.canWrite} saleRequest={saleRequest} /> : null}
        {activeTab === 'payments' ? <StorePaymentsTab pageTitle={PAGE_TITLE} canRefund={canRefund} /> : null}
        {activeTab === 'returns' ? <StoreReturnsTab pageTitle={PAGE_TITLE} canWrite={returnsAccess.canWrite} /> : null}
        {activeTab === 'reports' ? <StoreReportsTab pageTitle={PAGE_TITLE} /> : null}
      </TabPanel>
    </Stack>
  )
  //#endregion
}

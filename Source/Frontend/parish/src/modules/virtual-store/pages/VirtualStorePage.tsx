import { useMemo, useState } from 'react'
import { ChartColumn, ClipboardList, CreditCard, FileText, LayoutDashboard, Layers, MapPin, Plus, RotateCcw, Settings, Tag, Tags } from '@app/components/icons/fontAwesome'
import { useLocation, useNavigate } from 'react-router-dom'
import { PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Button, ButtonNavbar, Icon, TabPanel, type ButtonNavbarItem } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import type { StoreDeliverySubTab } from '../types/StoreDelivery.types'
import type { StoreInventoryTab as StoreInventorySubTab, StoreStaffTab } from '../types/VirtualStore.types'
import { STORE_INVENTORY_PATHS, storeInventoryOpenFrom, storeStaffTabFrom } from '../utils/storeInventoryUtils'
import { STORE_DELIVERY_PATHS } from '../utils/storeDeliveryUtils'
import { STORE_ORDER_PATHS } from '../utils/storeOrdersUtils'
import { STORE_PAYMENT_PATHS } from '../utils/storePaymentUtils'
import { STORE_SALES_PATHS } from '../utils/storeSalesUtils'
import { STORE_PATHS } from '../utils/virtualStoreUtils'
import { StaffCategoriesTab } from './partials/StaffCategoriesTab'
import { StaffItemsTab } from './partials/StaffItemsTab'
import { StoreDeliveryTab } from './partials/StoreDeliveryTab'
import { StoreInventoryTab } from './partials/StoreInventoryTab'
import { StoreMemberView } from './partials/StoreMemberView'
import { StoreOrdersTab } from './partials/StoreOrdersTab'
import { StorePaymentsTab } from './partials/StorePaymentsTab'
import { StoreOverviewTab } from './partials/StoreOverviewTab'
import { StoreReportsTab } from './partials/StoreReportsTab'
import { StoreReturnsTab } from './partials/StoreReturnsTab'
import { StoreSalesTab } from './partials/StoreSalesTab'
import { StoreShopView } from './partials/StoreShopView'
import { StoreSettingsSectionsTab } from './partials/StoreSettingsSectionsTab'

const PAGE_TITLE = 'Virtual Store'

/**
 * Virtual Store (menu feature 117, `/virtual-store`): the parish store, one page for every role. A Read Only role (the Member among them) sees the card catalogue of the items the
 * parish has and the quantity available. A Read/Write role (Admin, Pastor, Staff) sees an Add Item button on the Items tab (the Dashboard has Add New Item in Quick Actions) and the tabs Dashboard, Items, Categories, Inventory (the stock ledger,
 * feature 119), Receipts (feature 120), Orders (feature 123), Delivery (feature 125), Payments (feature 126: payment queue and report), Returns (feature 121), Reports (feature 122) and Store Settings (feature 118, with the order, sales and online payment settings as sections; the payment section needs feature 126): a tab appears only when the role has its right. `location.state` can open a tab (`{ tab, inventoryTab, itemId }`).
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
  const [tab, setTab] = useState<StoreStaffTab>(() => storeStaffTabFrom(state) ?? 'overview')
  const [deliverySubTab, setDeliverySubTab] = useState<StoreDeliverySubTab>('queue')
  const [settingsSection, setSettingsSection] = useState<string>()
  /** Counts the presses of the Add Category and Add Zone buttons of the page header: the tab that owns the dialog opens it when the count changes. */
  const [addRequest, setAddRequest] = useState(0)
  const inventoryOpen = useMemo(() => storeInventoryOpenFrom(state), [state])
  const [inventorySubTab, setInventorySubTab] = useState<StoreInventorySubTab>(() => inventoryOpen.inventoryTab ?? 'balance')
  /** Counts the presses of the Stock In button of the page header: the Inventory tab opens its Stock In sub-tab when the count changes. */
  const [stockInRequest, setStockInRequest] = useState(0)
  //#endregion

  //#region Handlers
  const changeTab = (next: StoreStaffTab) => {
    setTab(next)
    setDeliverySubTab('queue')
    setInventorySubTab(inventoryOpen.inventoryTab ?? 'balance')
  }

  const requestAdd = () => { setAddRequest((current) => current + 1) }

  const requestStockIn = () => {
    setInventorySubTab('stockIn')
    setStockInRequest((current) => current + 1)
  }
  //#endregion

  //#region Functions
  const tabs = useMemo<ButtonNavbarItem<StoreStaffTab>[]>(() => [
    { key: 'overview', id: 'tabStoreOverview', label: 'Dashboard', icon: <Icon as={LayoutDashboard} /> },
    { key: 'items', id: 'tabStoreItems', label: 'Items', icon: <Icon as={Tag} /> },
    { key: 'categories', id: 'tabStoreCategories', label: 'Categories', icon: <Icon as={Tags} /> },
    ...(inventoryAccess.canRead ? [{ key: 'inventory' as const, id: 'tabStoreInventory', label: 'Inventory', icon: <Icon as={Layers} /> }] : []),
    ...(salesAccess.canRead ? [{ key: 'sales' as const, id: 'tabStoreReceipts', label: 'Receipts', icon: <Icon as={FileText} /> }] : []),
    ...(ordersAccess.canRead ? [{ key: 'orders' as const, id: 'tabStoreOrders', label: 'Orders', icon: <Icon as={ClipboardList} /> }] : []),
    ...(deliveryAccess.canRead ? [{ key: 'delivery' as const, id: 'tabStoreDelivery', label: 'Delivery', icon: <Icon as={MapPin} /> }] : []),
    ...(paymentsAccess.canRead ? [{ key: 'payments' as const, id: 'tabStorePayments', label: 'Payments', icon: <Icon as={CreditCard} /> }] : []),
    ...(returnsAccess.canRead ? [{ key: 'returns' as const, id: 'tabStoreReturns', label: 'Returns', icon: <Icon as={RotateCcw} /> }] : []),
    ...(reportsAccess.canRead ? [{ key: 'reports' as const, id: 'tabStoreReports', label: 'Reports', icon: <Icon as={ChartColumn} /> }] : []),
    ...(settingsAccess.canRead || paymentsAccess.canRead ? [{ key: 'settings' as const, id: 'tabStoreSettings', label: 'Store Settings', icon: <Icon as={Settings} /> }] : []),
  ], [inventoryAccess.canRead, salesAccess.canRead, ordersAccess.canRead, deliveryAccess.canRead, paymentsAccess.canRead, returnsAccess.canRead, reportsAccess.canRead, settingsAccess.canRead])
  const activeTab = tabs.some((item) => item.key === tab) ? tab : 'overview'
  const tabLabel = tabs.find((item) => item.key === activeTab)?.label
  // Each tab names itself in the header of its card (Categories, Receipts, Orders ...); the Dashboard, the landing tab, keeps the name of the page, and a settings section keeps its own name.
  const headerTitle = activeTab === 'settings' && settingsSection ? settingsSection : activeTab === 'overview' ? PAGE_TITLE : (typeof tabLabel === 'string' ? tabLabel : PAGE_TITLE)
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
            <Show when={activeTab === 'categories'}>
              <Button id="btnAddStoreCategory" startIcon={<Icon as={Plus} />} onClick={requestAdd}>Add Category</Button>
            </Show>
            <Show when={activeTab === 'delivery' && deliverySubTab === 'zones' && deliveryAccess.canWrite}>
              <Button id="btnAddDeliveryZone" startIcon={<Icon as={Plus} />} onClick={requestAdd}>Add Zone</Button>
            </Show>
            <Show when={activeTab === 'inventory' && inventoryAccess.canWrite && inventorySubTab === 'balance'}>
              <Button id="btnStockBalanceStockIn" startIcon={<Icon as={Plus} />} onClick={requestStockIn}>Stock In</Button>
            </Show>
          </>
        )}
      />
      <Text id="txtStoreSubtitle" tone="muted">Manage parish store items, categories, stock and publishing.</Text>
      <ButtonNavbar id="navVirtualStore" ariaLabel="Choose Section" items={tabs} value={activeTab} onChange={changeTab} />
      <TabPanel tabsId="tabsVirtualStore" tabKey={activeTab} tabId={tabs.find((item) => item.key === activeTab)?.id}>
        {activeTab === 'overview' ? <StoreOverviewTab pageTitle={PAGE_TITLE} canOpenSettings={settingsAccess.canRead} canOpenInventory={inventoryAccess.canRead} onSelectTab={changeTab} /> : null}
        {activeTab === 'items' ? <StaffItemsTab pageTitle={PAGE_TITLE} canWrite /> : null}
        {activeTab === 'categories' ? <StaffCategoriesTab pageTitle={PAGE_TITLE} canWrite addRequest={addRequest} /> : null}
        {activeTab === 'inventory' ? <StoreInventoryTab pageTitle={PAGE_TITLE} canWrite={inventoryAccess.canWrite} initialTab={inventoryOpen.inventoryTab} initialItemId={inventoryOpen.itemId} stockInRequest={stockInRequest} onSubTabChange={setInventorySubTab} /> : null}
        {activeTab === 'sales' ? <StoreSalesTab pageTitle={PAGE_TITLE} /> : null}
        {activeTab === 'orders' ? <StoreOrdersTab pageTitle={PAGE_TITLE} canWrite={ordersAccess.canWrite} /> : null}
        {activeTab === 'delivery' ? <StoreDeliveryTab pageTitle={PAGE_TITLE} canWrite={deliveryAccess.canWrite} addRequest={addRequest} onSubTabChange={setDeliverySubTab} /> : null}
        {activeTab === 'payments' ? <StorePaymentsTab pageTitle={PAGE_TITLE} canRefund={canRefund} /> : null}
        {activeTab === 'returns' ? <StoreReturnsTab pageTitle={PAGE_TITLE} canWrite={returnsAccess.canWrite} /> : null}
        {activeTab === 'reports' ? <StoreReportsTab pageTitle={PAGE_TITLE} /> : null}
        {activeTab === 'settings' ? <StoreSettingsSectionsTab pageTitle={PAGE_TITLE} onSectionChange={setSettingsSection} canReadStore={settingsAccess.canRead} canWriteStore={settingsAccess.canWrite} canReadPayments={paymentsAccess.canRead} canWritePayments={paymentsAccess.canWrite} /> : null}
      </TabPanel>
    </Stack>
  )
  //#endregion
}

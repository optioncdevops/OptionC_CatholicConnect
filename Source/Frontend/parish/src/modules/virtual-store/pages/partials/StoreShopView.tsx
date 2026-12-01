import { useMemo, useState } from 'react'
import { useLocation } from 'react-router-dom'
import { Stack } from '@app/components/layout'
import { ClipboardList, FileText, RotateCcw, Store, Wallet, type AppIconComponent } from '@app/components/icons/fontAwesome'
import { ButtonNavbar, Icon, TabPanel, type ButtonNavbarItem } from '@app/components/ui'
import { useShopOptions } from '../../hooks/useStoreOrders'
import type { StoreShopTab } from '../../types/StoreOrders.types'
import { STORE_SHOP_TABS, storeShopTabFrom } from '../../utils/storeOrdersUtils'
import { MyCartTab } from './MyCartTab'
import { MyOrdersTab } from './MyOrdersTab'
import { MyReceiptsTab } from './MyReceiptsTab'
import { MyReturnsTab } from './MyReturnsTab'
import { StoreMemberView } from './StoreMemberView'

/** The icon of each tab. */
const TAB_ICONS: Record<StoreShopTab, AppIconComponent> = { shop: Store, cart: Wallet, orders: ClipboardList, receipts: FileText, returns: RotateCcw }

export interface StoreShopViewProps {
  pageTitle: string
}

/**
 * The member page of the Virtual Store when the role holds the Store Shopping right (feature 124): Shop (the catalogue, with Add To Cart while ordering is on), My Cart, My Orders, My Receipts
 * and My Returns. My Cart is shown only while the parish takes orders and the signed-in user is a member; the other tabs only read the member's own rows. `location.state` can open a tab (`{ tab }`).
 */
export function StoreShopView({ pageTitle }: StoreShopViewProps) {
  //#region Hooks
  const { state } = useLocation()
  const options = useShopOptions()
  //#endregion

  //#region States
  const [tab, setTab] = useState<StoreShopTab>(() => storeShopTabFrom(state) ?? 'shop')
  //#endregion

  //#region Functions
  const showCart = options.data?.orderingEnabled === true && options.data.onlinePaymentAvailable
  const tabs = useMemo<ButtonNavbarItem<StoreShopTab>[]>(() => STORE_SHOP_TABS.filter((item) => item.key !== 'cart' || showCart).map((item) => ({ key: item.key, id: item.id, label: item.label, icon: <Icon as={TAB_ICONS[item.key]} /> })), [showCart])
  const activeTab = tabs.some((item) => item.key === tab) ? tab : 'shop'
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <ButtonNavbar id="navStoreShop" ariaLabel="Choose Section" items={tabs} value={activeTab} onChange={setTab} />
      <TabPanel tabsId="tabsStoreShop" tabKey={activeTab} tabId={tabs.find((item) => item.key === activeTab)?.id}>
        {activeTab === 'shop' ? <StoreMemberView /> : null}
        {activeTab === 'cart' ? <MyCartTab pageTitle={pageTitle} onPlaced={() => { setTab('orders') }} /> : null}
        {activeTab === 'orders' ? <MyOrdersTab pageTitle={pageTitle} /> : null}
        {activeTab === 'receipts' ? <MyReceiptsTab pageTitle={pageTitle} /> : null}
        {activeTab === 'returns' ? <MyReturnsTab pageTitle={pageTitle} /> : null}
      </TabPanel>
    </Stack>
  )
  //#endregion
}

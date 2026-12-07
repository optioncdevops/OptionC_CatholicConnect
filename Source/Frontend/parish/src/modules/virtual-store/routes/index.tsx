import type { RouteObject } from 'react-router-dom'
import { STORE_PAYMENT_PATHS } from '../utils/storePaymentUtils'

const formPage = async () => ({ Component: (await import('../pages/StoreItemFormPage')).default })

/**
 * The Virtual Store screens (menu feature 117): the page (`/virtual-store`: the catalogue for a Read Only role, the tabs Dashboard, Items, Categories, Inventory and Store Settings for
 * Read/Write; Phase B adds Sales, Returns and Reports), the item form (`/add-store-item`, `/edit-store-item`), the item details of a member (`/store-item`), the print page of the Items
 * list (`/store-item-print`), the print page of the stock lists (`/store-inventory-print`) the print page of a receipt (`/store-receipt-print`) and the page the hosted payment page returns to (`/virtual-store/payment-return`, the Return URL of the Parish API); the id in `location.state`.
 */
export const virtualStoreRoutes: RouteObject[] = [
  { path: 'virtual-store', lazy: async () => ({ Component: (await import('../pages/VirtualStorePage')).default }) },
  { path: 'store-settings', lazy: async () => ({ Component: (await import('../pages/StoreSettingsPage')).default }) },
  { path: 'add-store-item', lazy: formPage },
  { path: 'edit-store-item', lazy: formPage },
  { path: 'store-item-details', lazy: async () => ({ Component: (await import('../pages/StoreItemStaffDetailsPage')).default }) },
  { path: 'store-item', lazy: async () => ({ Component: (await import('../pages/StoreItemDetailsPage')).default }) },
  { path: 'store-item-print', lazy: async () => ({ Component: (await import('../pages/StoreItemPrintPage')).default }) },
  { path: 'store-inventory-print', lazy: async () => ({ Component: (await import('../pages/StoreInventoryPrintPage')).default }) },
  { path: STORE_PAYMENT_PATHS.returnRoute, lazy: async () => ({ Component: (await import('../pages/StorePaymentReturnPage')).default }) },
  { path: 'store-packing-slip-print', lazy: async () => ({ Component: (await import('../pages/StorePackingSlipPrintPage')).default }) },
  { path: 'store-receipt-print', lazy: async () => ({ Component: (await import('../pages/StoreReceiptPrintPage')).default }) },
]

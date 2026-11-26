import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/StoreItemFormPage')).default })

/**
 * The Virtual Store screens (menu feature 117): the page (`/virtual-store`: the catalogue for a Read Only role, the tabs for Read/Write), the Store Settings (`/store-settings`, the
 * right of feature 118, opened from the Quick Actions), the item form (`/add-store-item`, `/edit-store-item`), the item details of a member (`/store-item`) and the print page of
 * the Items list (`/store-item-print`); the id in `location.state`.
 */
export const virtualStoreRoutes: RouteObject[] = [
  { path: 'virtual-store', lazy: async () => ({ Component: (await import('../pages/VirtualStorePage')).default }) },
  { path: 'store-settings', lazy: async () => ({ Component: (await import('../pages/StoreSettingsPage')).default }) },
  { path: 'add-store-item', lazy: formPage },
  { path: 'edit-store-item', lazy: formPage },
  { path: 'store-item', lazy: async () => ({ Component: (await import('../pages/StoreItemDetailsPage')).default }) },
  { path: 'store-item-print', lazy: async () => ({ Component: (await import('../pages/StoreItemPrintPage')).default }) },
]

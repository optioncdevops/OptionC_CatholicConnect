import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/DiscountFormPage')).default })

/**
 * The Discounts screens (feature 7, menu path `/discounts`): the list of one event with the price preview (`/discounts?eventId=12`, or the event
 * picker), the add (`/add-discount`) and the edit or view (`/edit-discount`); the event and the discount id travel in the router state (rule F-22).
 */
export const discountRoutes: RouteObject[] = [
  { path: 'discounts', lazy: async () => ({ Component: (await import('../pages/DiscountListPage')).default }) },
  { path: 'add-discount', lazy: formPage },
  { path: 'edit-discount', lazy: formPage },
]

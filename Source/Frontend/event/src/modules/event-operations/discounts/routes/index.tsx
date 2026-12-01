import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/DiscountFormPage')).default })

/**
 * The Discounts screens (feature 7, menu path `/discounts`): the add (`/add-discount`) and the edit or view (`/edit-discount`); the event and the discount id travel in the router
 * state (rule F-22). The list of the discounts is the Discounts section of the Registration Setup page (`/discounts` is a route of the Registration Form module, `DiscountsPanel`).
 */
export const discountRoutes: RouteObject[] = [
  { path: 'add-discount', lazy: formPage },
  { path: 'edit-discount', lazy: formPage },
]

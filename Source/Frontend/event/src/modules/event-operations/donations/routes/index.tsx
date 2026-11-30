import type { RouteObject } from 'react-router-dom'

const moneyPage = async () => ({ Component: (await import('../pages/MoneyPage')).default })

/**
 * The Money screen (feature 13, menu path `/donations`): the budgets, the donations (with the totals and pledges) and the in-kind items of one event on one page
 * (`/donations?eventId=12`, or the event picker; `/budgets` and `/in-kind-gifts` open the same page, so each role reaches it through the menu entry it holds); the add and edit
 * dialogs open on the page, so there is no separate form route.
 */
export const donationRoutes: RouteObject[] = [
  { path: 'budgets', lazy: moneyPage },
  { path: 'donations', lazy: moneyPage },
  { path: 'in-kind-gifts', lazy: moneyPage },
]

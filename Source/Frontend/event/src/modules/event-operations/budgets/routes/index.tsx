import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/BudgetFormPage')).default })

/**
 * The Budgets screens (feature 12, menu path `/budgets`): the add (`/add-budget`) and the edit or view with the expenses (`/edit-budget`); the event and the budget id travel in
 * the router state (rule F-22). The list of the budgets is the Budgets section of the Money page (`/budgets` is a route of the Donations module, `BudgetsPanel`).
 */
export const budgetRoutes: RouteObject[] = [
  { path: 'add-budget', lazy: formPage },
  { path: 'edit-budget', lazy: formPage },
]

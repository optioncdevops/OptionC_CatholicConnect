import type { RouteObject } from 'react-router-dom'

const formPage = async () => ({ Component: (await import('../pages/BudgetFormPage')).default })

/**
 * The Budgets screens (feature 12, menu path `/budgets`): the list of one event with the summary cards (`/budgets?eventId=12`, or the event picker),
 * the add (`/add-budget`) and the edit or view with the expenses (`/edit-budget`); the event and the budget id travel in the router state (rule F-22).
 */
export const budgetRoutes: RouteObject[] = [
  { path: 'budgets', lazy: async () => ({ Component: (await import('../pages/BudgetListPage')).default }) },
  { path: 'add-budget', lazy: formPage },
  { path: 'edit-budget', lazy: formPage },
]

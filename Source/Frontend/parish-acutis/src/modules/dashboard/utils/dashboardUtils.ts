import type { DashboardCount } from '../types/Dashboard.types'

/** The cards of one kind of record besides its total: the Customers Types in the order of the categories, each with the field of the count that holds its figure. */
export const DASHBOARD_CUSTOMERS_TYPES = Object.freeze([
  { key: 'activeCustomers', label: 'Active Customers', tone: 'primary' },
  { key: 'nonCustomers', label: 'Non-Customers', tone: 'info' },
  { key: 'formerCustomers', label: 'Former Customers', tone: 'info' },
  { key: 'temporarilyClosed', label: 'Temporarily Closed', tone: 'warning' },
] as const satisfies readonly { key: keyof DashboardCount; label: string; tone: 'primary' | 'info' | 'warning' }[])

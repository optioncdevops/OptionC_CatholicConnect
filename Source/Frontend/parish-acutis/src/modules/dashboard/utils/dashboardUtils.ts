import type { DashboardCount } from '../types/Dashboard.types'

/**
 * The cards of one kind of record besides its total: the categories (Customers Types) in their order, each with the field of the count that holds its figure.
 * `prefix` is put before the noun of the section ("Active Diocese", "Non - Active Parish"); a category without one keeps its own label.
 */
export const DASHBOARD_CUSTOMERS_TYPES = Object.freeze([
  { key: 'activeCustomers', prefix: 'Active', label: '', tone: 'primary' },
  { key: 'nonCustomers', prefix: 'Non - Active', label: '', tone: 'info' },
  { key: 'formerCustomers', prefix: 'Former', label: '', tone: 'info' },
  { key: 'temporarilyClosed', prefix: '', label: 'Temporarily Closed', tone: 'warning' },
] as const satisfies readonly { key: keyof DashboardCount; prefix: string; label: string; tone: 'primary' | 'info' | 'warning' }[])

/** The label of a category card for a section noun ("Diocese", "Parish"): "Active Diocese", "Non - Active Parish", "Temporarily Closed". */
export const dashboardTypeLabel = (type: (typeof DASHBOARD_CUSTOMERS_TYPES)[number], noun: string): string => (type.prefix ? `${type.prefix} ${noun}` : type.label)

/** The route of the Institutions page (menu "Institutions", feature 18): its right decides whether the dashboard shows the institution figures, and the cards link to it. */
export const INSTITUTIONS_PATH = '/institutions'

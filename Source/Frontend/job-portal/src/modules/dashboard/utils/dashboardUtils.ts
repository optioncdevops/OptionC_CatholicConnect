import type { DashboardAccount, DashboardFact } from '../types/Dashboard.types'

/** The place of the account as facts of the account card: Diocese, Deanery (the vicariate), Parish, Organization (a fact without a value is left out by the card). */
export const accountFacts = (account: DashboardAccount | undefined): DashboardFact[] => [
  { label: 'Diocese', value: account?.dioceseName ?? null },
  { label: 'Deanery', value: account?.vicariateName ?? null },
  { label: 'Parish', value: account?.parishName ?? null },
  { label: 'Organization', value: account?.organizationName ?? null },
]

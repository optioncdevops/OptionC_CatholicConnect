import type { DashboardFact, InstitutionSessionUser } from '../types/Dashboard.types'

/** The facts of the institution card: its type, its diocese and the signed-in user's role. */
export const institutionFacts = (user: InstitutionSessionUser): DashboardFact[] => [
  { label: 'Type', value: user.institutionTypeName },
  { label: 'Diocese', value: user.institutionDioceseName },
  { label: 'Your Role', value: user.roleName },
]

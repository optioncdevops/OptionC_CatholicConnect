/** The account of the signed-in person as the dashboard reads it (the place fields of `AccountResult`, `Authentication/GetSession`). */
export interface DashboardAccount {
  accountId: number
  dioceseName: string | null
  vicariateName: string | null
  parishName: string | null
  organizationName: string | null
}

/** One fact of the account card (Diocese, Deanery, Parish, Organization). */
export interface DashboardFact {
  label: string
  value: string | null
}

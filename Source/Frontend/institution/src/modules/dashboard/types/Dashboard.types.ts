/** The signed-in user of `Authentication/GetSession` as the dashboard reads it: the institution of the token and the role in it (1 Institution Admin, 2 Staff). */
export interface InstitutionSessionUser {
  userId: number
  firstName: string
  lastName: string
  email: string
  roleId: number
  roleName: string
  institutionId: number
  institutionName: string
  institutionTypeId: number
  institutionTypeName: string
  institutionDioceseName: string
}

/** The answer of `Authentication/GetSession` (the menu and roles are kept by the session store from the sign-in; the dashboard reads the user only). */
export interface InstitutionSession {
  user: InstitutionSessionUser
}

/** The counts of the dashboard (`Dashboard/GetDashboard`, IN3-7). */
export interface DashboardCounts {
  currentStaff: number
  signInStaff: number
  documents: number
  documentsExpiring: number
  jobRoles: number
}

/** The compliance counts of the Compliance Renewals card (`ComplianceRenewal/GetComplianceSummary`, IN5-8; only the figures the card shows). */
export interface DashboardComplianceCounts {
  overdue: number
  dueIn90: number
}

/** One fact of the institution card (label and value). */
export interface DashboardFact {
  label: string
  value: string
}

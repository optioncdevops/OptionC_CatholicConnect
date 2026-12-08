import type { AppIconComponent } from '@app/components/icons/fontAwesome'

/**
 * The counts of `Dashboard/GetDashboard` (README 10.2) within the token's scope (the congregation, its province, and for a Local Superior the own house):
 * the dioceses where the congregation is present, the live houses and members, the members in formation, away now and overdue, and the portal proposals still
 * pending with the diocese.
 */
export interface PortalDashboard {
  dioceseCount: number
  houseCount: number
  memberCount: number
  inFormationCount: number
  awayNowCount: number
  overdueCount: number
  pendingApprovalCount: number
}

/** One count card of the page. */
export interface DashboardTile {
  key: keyof PortalDashboard
  label: string
  icon: AppIconComponent
  tone: 'primary' | 'info' | 'warning' | 'danger'
}

/** One type of the Institutions tiles (`InstitutionReportTypeCountResult`): one of the types with the most institutions, or "Other" (`institutionTypeId` null). */
export interface PortalInstitutionType {
  institutionTypeId: number | null
  institutionTypeName: string
  institutionCount: number
}

/** The Institutions tiles (`InstitutionReport/GetInstitutionReportSummary`, Institutions phase IN4): the institutions the congregation owns in the token's scope, active and closed, by type. */
export interface PortalInstitutions {
  total: number
  active: number
  closed: number
  types: PortalInstitutionType[]
}

/** One Institutions tile. */
export interface PortalInstitutionTile {
  key: string
  label: string
  value: number
}

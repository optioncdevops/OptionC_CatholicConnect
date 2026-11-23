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

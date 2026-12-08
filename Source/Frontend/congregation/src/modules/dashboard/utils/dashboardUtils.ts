import { BookOpen, CalendarClock, ClipboardCheck, Globe, House, Landmark, Users } from '@app/components/icons/fontAwesome'
import type { DashboardTile, PortalInstitutionTile, PortalInstitutions } from '../types/Dashboard.types'

/** The count cards in order; a Local Superior sees the counts of the own house (the API scopes them). */
export const DASHBOARD_TILES: readonly DashboardTile[] = Object.freeze([
  { key: 'dioceseCount', label: 'Dioceses', icon: Landmark, tone: 'primary' },
  { key: 'houseCount', label: 'Houses', icon: House, tone: 'primary' },
  { key: 'memberCount', label: 'Members', icon: Users, tone: 'info' },
  { key: 'inFormationCount', label: 'In Formation', icon: BookOpen, tone: 'info' },
  { key: 'awayNowCount', label: 'Away Now', icon: Globe, tone: 'warning' },
  { key: 'overdueCount', label: 'Overdue Returns', icon: CalendarClock, tone: 'danger' },
  { key: 'pendingApprovalCount', label: 'Pending Approvals', icon: ClipboardCheck, tone: 'warning' },
] as const)

/** The route of the Institutions menu entry (feature 8): its right shows the Institutions tiles. */
export const INSTITUTIONS_PATH = '/institutions'

/** The route of the Institution Report the Institutions tiles open. */
export const INSTITUTION_REPORT_PATH = '/institution-report'

/** The Institutions tiles: the total, active and closed, then the types with the most institutions and "Other" (figures of the API only). */
export const toInstitutionTiles = (data: PortalInstitutions): PortalInstitutionTile[] => [
  { key: 'total', label: 'Institutions', value: data.total },
  { key: 'active', label: 'Active Institutions', value: data.active },
  { key: 'closed', label: 'Closed Institutions', value: data.closed },
  ...data.types.map((type) => ({ key: type.institutionTypeId === null ? 'other' : `type${String(type.institutionTypeId)}`, label: type.institutionTypeName, value: type.institutionCount })),
]

import { BookOpen, CalendarClock, ClipboardCheck, Globe, House, Landmark, Users } from '@app/components/icons/fontAwesome'
import type { DashboardTile } from '../types/Dashboard.types'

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

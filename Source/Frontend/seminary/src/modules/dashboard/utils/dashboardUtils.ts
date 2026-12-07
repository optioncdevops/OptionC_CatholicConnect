import type { Datum } from '@app/components/charts'
import { monthName } from '@app/utilities/dateFormat'
import type { DashboardActivity, DashboardAdmissionMonth, DashboardStage, DashboardTaskKind } from '../types/Dashboard.types'

/** The menu routes behind each section: a section is shown only when the person's menu holds its route. */
export const DASHBOARD_PATHS = {
  admissions: '/admissions',
  seminarians: '/user-details',
  formation: '/formation',
  evaluations: '/evaluations',
  internships: '/internships',
  milestones: '/milestones',
  staff: '/staff-rights',
  auditLog: '/audit-log',
} as const

/** A task kind: its title and the page it opens. */
export interface TaskKindInfo {
  kind: DashboardTaskKind
  title: string
  to: string
}

/** The task kinds in the order of My Tasks. */
export const TASK_KINDS: readonly TaskKindInfo[] = [
  { kind: 1, title: 'Applications Ready For Decision', to: DASHBOARD_PATHS.admissions },
  { kind: 2, title: 'Applications Missing Items Over 30 Days', to: DASHBOARD_PATHS.admissions },
  { kind: 3, title: 'Evaluations Due Or Overdue', to: DASHBOARD_PATHS.evaluations },
  { kind: 4, title: 'Stage Proposals Pending', to: DASHBOARD_PATHS.formation },
  { kind: 5, title: 'Milestones In The Next 30 Days', to: DASHBOARD_PATHS.milestones },
  { kind: 6, title: 'Internships Ending In 30 Days', to: DASHBOARD_PATHS.internships },
]

const AUDIT_ACTIONS: Record<number, string> = {
  1: 'Created', 2: 'Edited', 3: 'Deleted', 4: 'Released', 5: 'Confidential View', 6: 'Refused Request', 7: 'Signed In', 8: 'Status Change', 9: 'Exported',
}

/** One line of Recent Activity: the action, the page and the record ("Edited - Milestones: Petition details and documents updated."). */
export const activityText = (row: DashboardActivity): string => {
  const head = `${AUDIT_ACTIONS[row.action] ?? 'Changed'} - ${row.page}`
  return row.recordLabel ? `${head}: ${row.recordLabel}` : head
}

/** The Active seminarians per stage, for the bar chart. */
export const stagesChart = (stages: DashboardStage[]): Datum[] => stages.map((s) => ({ name: s.stageName, value: s.total }))

/** The short month name of a month's first day ("2026-09-01" -> "Sep"). */
const monthLabel = (monthStart: string): string => monthName(Number(monthStart.slice(5, 7)), 'short')

/** Applications received per month, for the bar chart. */
export const receivedByMonth = (months: DashboardAdmissionMonth[]): Datum[] => months.map((m) => ({ name: monthLabel(m.monthStart), value: m.received }))

/** Accepted and returned applications of the year, for the donut. */
export const decisionsOfYear = (months: DashboardAdmissionMonth[]): Datum[] => [
  { name: 'Accepted', value: months.reduce((sum, m) => sum + m.accepted, 0) },
  { name: 'Returned', value: months.reduce((sum, m) => sum + m.returned, 0) },
]

/** The figures of the Dashboard. */
export interface DashboardFigures {
  activeSeminarians: number
  onLeaveSeminarians: number
  applicationsNew: number
  applicationsMissingItems: number
  applicationsReady: number
  activeStaff: number
}

/** The Active seminarians of one stage. */
export interface DashboardStage {
  stageId: number
  stageName: string
  total: number
}

/** The applications of one month (received by application date, accepted and returned by decision date). */
export interface DashboardAdmissionMonth {
  monthStart: string
  received: number
  accepted: number
  returned: number
}

/** One active staff member. */
export interface DashboardStaff {
  id: number
  staffName: string
  email: string
  roles: string
  permissionGroups: string
  startDate: string
}

/** 1 Applications Ready, 2 Missing Items, 3 Evaluations Due, 4 Stage Proposals, 5 Milestones, 6 Internships Ending. */
export type DashboardTaskKind = 1 | 2 | 3 | 4 | 5 | 6

/** The number of open tasks of one kind. */
export interface DashboardTaskCount {
  kind: DashboardTaskKind
  total: number
}

/** One task. */
export interface DashboardTask {
  kind: DashboardTaskKind
  recordId: number
  label: string
  detail: string | null
  dueDate: string | null
}

/** One audit row. */
export interface DashboardActivity {
  id: number
  createdAt: string
  userName: string
  /** 1 Create, 2 Edit, 3 Delete, 4 Release, 5 Confidential View, 6 Refused Request, 7 Sign In, 8 Status Change, 9 Export. */
  action: number
  page: string
  recordLabel: string | null
}

/** The Dashboard of the entered seminary (`GetDashboard`). */
export interface Dashboard {
  figures: DashboardFigures
  stages: DashboardStage[]
  admissions: DashboardAdmissionMonth[]
  staff: DashboardStaff[]
  taskCounts: DashboardTaskCount[]
  tasks: DashboardTask[]
  activity: DashboardActivity[]
}

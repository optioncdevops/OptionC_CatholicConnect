/** Types of the Diocese Health Dashboard (Diocese API `HealthDashboardController`; contract in `Doc/Backend/DioceseHealthDashboard.md`, section 3). */

/** One closed date range (`yyyy-MM-dd`). */
export interface HealthDateRange {
  fromDate: string
  toDate: string
}

/** 0 no comparison, 1 the previous period of the same length, 2 the same dates one year earlier. */
export type HealthCompareMode = 0 | 1 | 2

/** The global date filter: sent with every read of the dashboard. */
export interface HealthPeriod {
  fromDate: string
  toDate: string
  compareMode: HealthCompareMode
}

/** The ranges the server worked with; every answer starts with them. */
export interface HealthPeriodEnvelope {
  period: HealthDateRange
  comparison: HealthDateRange | null
}

/** A figure that may have no source: the page then shows `missingSource` instead of a number. */
export interface HealthFigure {
  value: number | null
  available: boolean
  missingSource: string | null
}

export interface HealthKpi {
  key: string
  label: string
  group: string
  current: number | null
  previous: number | null
  available: boolean
  missingSource: string | null
}

/** A year of the growth chart; a null value means the year has no data source for that series. */
export interface HealthGrowthPoint {
  year: number
  parishes: number | null
  ministries: number | null
  institutions: number | null
  religiousInstitutes: number | null
  clergy: number | null
}

export interface HealthNameCount {
  name: string
  count: number
}

export interface HealthMonitoring {
  pendingApprovals: HealthFigure
  overdueActivities: HealthFigure
  parishesMissingInformation: HealthFigure
  expiringDocuments: HealthFigure
}

export type HealthAlertSeverity = 'info' | 'warning' | 'error'

export interface HealthAlert {
  key: string
  severity: HealthAlertSeverity
  text: string
  /** The tab key the alert points at. */
  tab: string
}

export interface HealthOverview extends HealthPeriodEnvelope {
  kpis: HealthKpi[]
  growth: HealthGrowthPoint[]
  distribution: {
    parishesByVicariate: HealthNameCount[]
    clergyByParish: HealthNameCount[]
    ministriesByLevel: HealthNameCount[]
    institutesPresence: HealthNameCount[]
  }
  monitoring: HealthMonitoring
  alerts: HealthAlert[]
  dataGaps: string[]
  canSeePeople?: boolean
  canSeeFinance?: boolean
}

//#region Leadership

export interface LeadershipCurrentHolder {
  personId: number | null
  personName: string | null
  designation: string
  startsOn: string | null
  /** False for an office holder set on Diocese Details with no appointment record yet. */
  recorded: boolean
  /** Who appointed the holder; null when it is not recorded. */
  appointmentAuthority?: string | null
  /** The photo of the person; the initials are shown while there is none. */
  photoUrl?: string | null
}

export type LeadershipStatus = 'Current' | 'Former' | 'Upcoming'

export interface LeadershipAppointment {
  id: number
  personId: number
  personName: string | null
  designation: string
  designationKind: string | null
  appointmentAuthority: string | null
  appointedOn: string
  startsOn: string
  endsOn: string | null
  decreeNote: string | null
  previousDesignation: string | null
  status: LeadershipStatus
  vision: string | null
  mission: string | null
  priorities: string | null
  achievements: string | null
  /** The photo of the person; the initials are shown while there is none. */
  photoUrl?: string | null
}

export interface HealthLeadership extends HealthPeriodEnvelope {
  current: LeadershipCurrentHolder[]
  timeline: { items: LeadershipAppointment[]; totalCount: number; pageNumber: number; pageSize: number }
  /** The designations that have at least one appointment: the choices of the role filter. */
  roles: string[]
}

export interface LeadershipQuery extends HealthPeriod {
  designation?: string
  pageNumber: number
  pageSize: number
}

export interface PastorHistoryRow {
  personName: string | null
  parishId: number
  parishName: string
  role: string
  dateFrom: string
  dateTo: string | null
  /** The photo of the person; the initials are shown while there is none. */
  photoUrl?: string | null
}

export interface PastorHistoryQuery extends HealthPeriod {
  parishId?: number
  pageNumber: number
  pageSize: number
}

//#endregion

//#region Parish analytics

export interface ParishLifecycleBlock {
  opening: number
  established: number
  reopened: number
  closed: number
  suppressed: number
  mergedAway: number
  closing: number
  missionParishes: number
}

export interface ParishYearRow {
  year: number
  closingCount: number
  established: number
  closed: number
}

export interface ParishWithoutPastor {
  parishId: number
  parishName: string
  vicariateName: string | null
}

export interface ParishCompletenessRow {
  field: string
  missingCount: number
}

export interface ParishDataQualityRow {
  parishId: number
  parishName: string
  note: string | null
}

export interface HealthParishAnalytics extends HealthPeriodEnvelope {
  lifecycle: ParishLifecycleBlock
  comparisonLifecycle?: ParishLifecycleBlock | null
  byYear: ParishYearRow[]
  byVicariate: HealthNameCount[]
  withoutPastor: ParishWithoutPastor[]
  profileCompleteness: ParishCompletenessRow[]
  dataQuality: ParishDataQualityRow[]
}

export interface ParishLifecycleEvent {
  id: number
  eventType: number
  eventTypeName: string | null
  effectiveOn: string
  relatedParishName: string | null
  decreeNote: string | null
}

export interface ParishDrilldown extends HealthPeriodEnvelope {
  profile: Record<string, string | number | boolean | null>
  lifecycleEvents: ParishLifecycleEvent[]
  pastors: PastorHistoryRow[]
  clergy: { personName: string | null; role: string | null }[]
  ministries: { name: string; kind: string | null; isActive: boolean }[]
  activities: { title: string; startsAt: string; status: string }[]
  congregations: { name: string }[]
  gaps: string[]
}

/** One row of the parish directory view (the existing `Parish/GetParishes` list, only what the dashboard shows). */
export interface HealthParishRow {
  id: number
  code: string
  name: string
  vicariateName: string | null
  establishedOn: string
  pastorName: string | null
  /** How many priests and administrators the parish has had (the pastor history rows). */
  priestCount?: number
}

/** A parish of the picker lists (the existing `Parish/GetParishes` rows, only what the dashboard needs). */
export interface HealthParishOption {
  id: number
  name: string
}

//#endregion

//#region Congregations and clergy

export interface ClergyCategory {
  key: string
  label: string
  count: number | null
  available: boolean
  missingSource: string | null
}

export interface ClergyAssignmentGap {
  parishId: number
  parishName: string
  note: string | null
}

export interface MultipleParishRow {
  personId: number | null
  personName: string | null
  parishCount: number
}

export interface InstituteRow {
  id: number
  name: string
  manageBy: string
  parishesServed: number
  communities: number
  members: number
  isActive: boolean
}

export interface HealthClergyCongregations extends HealthPeriodEnvelope {
  clergy: { byCategory: ClergyCategory[]; vacantAssignments: ClergyAssignmentGap[]; multipleParish: MultipleParishRow[] }
  institutes: { rows: InstituteRow[]; total: number; presenceByParish?: HealthNameCount[]; presenceByType?: HealthNameCount[] }
  canSeePeople?: boolean
}

export interface ClergyAssignmentRow {
  parishName: string
  role: string
  dateFrom: string
  dateTo: string | null
}

//#endregion

//#region Ministries and activities

export interface MinistryRow {
  id: number
  name: string
  kind: string
  level: string
  isActive: boolean
  establishedOn: string | null
  members: number
}

export interface HealthMonthlyPlan {
  month: string
  planned: number
  completed: number
}

export interface HealthActivitiesBlock {
  byStatus: HealthNameCount[]
  plannedVsCompleted: HealthMonthlyPlan[]
  overdue: { id: number; title: string; startsAt: string; ministryName: string | null }[]
  outcomes: { id: number; title: string; resultsAchieved: string | null }[]
  total: number
}

export interface HealthMinistriesActivities extends HealthPeriodEnvelope {
  ministries: { byLevel: HealthNameCount[]; byKind: HealthNameCount[]; rows: { items: MinistryRow[]; totalCount: number; pageNumber: number; pageSize: number } }
  activities: HealthActivitiesBlock
  budget: { available: boolean; expenses: number | null; missingSource?: string | null }
  approval: { available: boolean; missingSource: string | null }
  canSeeFinance?: boolean
}

export interface MinistriesQuery extends HealthPeriod {
  pageNumber: number
  pageSize: number
}

//#endregion

//#region Governance

export interface GovernanceBody {
  id: number
  name: string
  kind: string
  members: number
  isActive: boolean
  lastMeeting: string | null
}

export interface GovernanceOffice {
  name: string
  holders: number
}

export interface GovernanceSource {
  available: boolean
  missingSource: string | null
}

export interface GovernanceReport {
  key: string
  label: string
}

export interface HealthGovernance extends HealthPeriodEnvelope {
  bodies: GovernanceBody[]
  offices: GovernanceOffice[]
  documents: GovernanceSource
  approvals: GovernanceSource
  auditLog: GovernanceSource
  reports: GovernanceReport[]
}

export type ExportFormat = 'xlsx' | 'pdf'

//#endregion

/** A religious congregation of the list with the history icon (the basic details only). */
export interface CongregationRow {
  id: number
  name: string
  manageBy: string
  provincialSuperior: string | null
  establishedOn: string | null
  parishesServed: number
  communities: number
  isActive: boolean
}

/** One step in the history of a congregation in the diocese: a leadership term or a community in a parish. */
export interface CongregationHistoryRow {
  id: number
  /** What the step is ("Provincial Superior", "Community Opened"). */
  title: string
  /** The parish or house the step belongs to; null for a leadership term. */
  place: string | null
  personName: string | null
  photoUrl?: string | null
  dateFrom: string
  dateTo: string | null
  note: string | null
}

//#region Institutions and schools
/** One Catholic institution (a school, hospital, charity, retreat center or campus ministry) of the diocese with its basic details. */
export interface InstitutionRow {
  id: number
  name: string
  typeName: string
  parishName: string | null
  vicariateName: string | null
  /** The principal of a school or the director of another institution. */
  headName: string | null
  /** Students enrolled; null for an institution that is not a school. */
  enrolment: number | null
  establishedOn: string | null
  isActive: boolean
}

/** One step in the history of an institution: its opening, a leadership term or a building project. */
export interface InstitutionHistoryRow {
  id: number
  title: string
  personName: string | null
  photoUrl?: string | null
  dateFrom: string
  dateTo: string | null
  note: string | null
}

/** The schools of one level (elementary, high school) with their students and teachers. */
export interface SchoolLevelRow {
  level: string
  schools: number
  students: number
  teachers: number
}

/** A year of the enrolment chart. */
export interface EnrolmentPoint {
  year: number
  students: number
}

/** The Institutions & Schools tab: the key figures, the institutions by type, the schools by level and the enrolment by year. */
export interface HealthInstitutions {
  kpis: HealthKpi[]
  byType: HealthNameCount[]
  byLevel: SchoolLevelRow[]
  enrolmentByYear: EnrolmentPoint[]
}
//#endregion

//#region Seminarians, transfers and staff
/** One seminarian in formation for the diocese. */
export interface SeminarianRow {
  id: number
  name: string
  /** The year of formation ("First Theology"). */
  formationYear: string
  seminary: string
  sponsoringParish: string | null
  /** The expected ordination date; null until it is set. */
  expectedOrdination: string | null
}

export type TransferStatus = 'Completed' | 'Pending' | 'Planned'

/** One priest transfer: the move from one parish to another with its effective date. */
export interface TransferRow {
  id: number
  personId: number | null
  priestName: string | null
  fromParish: string | null
  toParish: string | null
  effectiveOn: string
  status: TransferStatus
}

/** The Seminarians, Transfers and Staff views of the Congregations & Clergy tab. */
export interface HealthClergyPeople {
  seminarians: { total: number; ordinationsThisYear: number; byYear: HealthNameCount[]; rows: SeminarianRow[] }
  transfers: { completed: number; pending: number; planned: number; rows: TransferRow[] }
  staff: { total: number; diocesanOffice: number; parish: number; byDepartment: HealthNameCount[] }
}
//#endregion

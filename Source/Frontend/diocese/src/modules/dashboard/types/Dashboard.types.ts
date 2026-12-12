/** The counts of the diocese (`DashboardCountsResult`): `families` and `members` are `null` when the Parish portal tables do not exist (the card shows "-", never zero). */
export interface DashboardCounts {
  parishes: number
  clusters: number
  vicariates: number
  pastors: number
  staff: number
  religiousMen: number
  religiousWomen: number
  seminarians: number
  institutes: number
  ministryBodies: number
  programs: number
  families: number | null
  members: number | null
  /** The religious congregations present in the diocese (RC9). */
  congregations: number
  /** The congregation members of the diocese away now (RC9). */
  religiousAwayNow: number
}

/** One upcoming birthday (the "Wishes" card): the date of the next occurrence and the age reached that day. */
export interface DashboardBirthday {
  name: string
  roleName: string
  birthDate: string
  nextBirthday: string
  turningAge: number
}

/** One ordination jubilee of a pastor this year: 25 years (Silver), 40 (Ruby) or 50 (Golden). */
export interface DashboardJubilee {
  name: string
  roleName: string
  ordinationDate: string
  anniversaryDate: string
  years: number
  jubileeName: string
}

/** The diocese's current Bishop's Message, plain text (never HTML); `postedOn` is UTC. */
export interface DashboardBishopMessage {
  message: string
  postedOn: string
}

/** One of the latest announcements the user may see; `content` is rich-text HTML (or plain text saved before the editor), `dateTo` is `null` for no end, `postTo` is the audience names joined. */
export interface DashboardAnnouncement {
  id: number
  title: string
  content: string
  dateFrom: string
  dateTo: string | null
  postTo: string
}

/** What `Dashboard/GetDashboard` answers. When `canSeePeople` is false, `birthdays` and `jubilees` are empty arrays (the role may not see people). */
export interface Dashboard {
  counts: DashboardCounts
  canSeePeople: boolean
  birthdays: DashboardBirthday[]
  jubilees: DashboardJubilee[]
  bishopMessage: DashboardBishopMessage | null
  announcements: DashboardAnnouncement[]
}

/** One card of the count grid: the label, the figure as text and the icon key. */
export interface DashboardStat {
  key: keyof DashboardCounts
  label: string
  value: string
  /** Route of the module behind the figure, when the app has one. */
  to?: string
}

/** One step of the setup card: done when the real count of its records is above zero. */
export interface DashboardSetupStep {
  key: string
  label: string
  action: string
  to: string
  done: boolean
}

/** One row of the Clergy And Religious bars: the real count and its share of the total in whole percent. */
export interface DashboardBreakdownItem {
  name: string
  value: number
  percent: number
}

/** The clergy and religious figures with their total. */
export interface DashboardBreakdown {
  total: number
  items: DashboardBreakdownItem[]
}

/** The school figures of the legacy `Dashboard/GetDetails` answer (PascalCase text; a figure with no school behind it is missing). Its clergy and parish figures are not used: the new portal counts its own (owner decision O2). */
export interface LegacyDashboardSchools {
  CatholicSchoolCount?: string
  CatholicSchoolCustomers?: string
  CatholicSchoolsSharingWithDiocese?: string
  CatholicEnrollment?: string
}

/** The Schools card of the dashboard. */
export interface DashboardSchools {
  catholicSchools: number
  usingOptionC: number
  sharingData: number
  students: number
}

/** One category of the Clergy And Religious donut: the real count and its share, already formatted for display. */
export interface DashboardClergySegment {
  key: 'pastors' | 'religiousMen' | 'religiousWomen' | 'seminarians'
  label: string
  value: number
  display: string
  percentLabel: string
  /** Route of the page behind the category, when the app has one. */
  to?: string
}

/** One metric of Community And Operations: `display` is null when the figure is unavailable (not the same as a zero). */
export interface DashboardMetric {
  key: keyof DashboardCounts
  label: string
  display: string | null
  zero: boolean
  to?: string
}

/** One row of a dated list (a birthday, a jubilee, an announcement): the tile month and day, a title, a detail line and an optional note. */
export interface DashboardDateRow {
  key: string
  month: string
  day: string
  title: string
  detail: string
  note?: string
  id?: string
}

/** One type of the Institutions card (`InstitutionReportTypeCountResult`): one of the types with the most institutions, or "Other" (`institutionTypeId` null). */
export interface DashboardInstitutionType {
  institutionTypeId: number | null
  institutionTypeName: string
  institutionCount: number
}

/** The Institutions card (`InstitutionReport/GetInstitutionReportSummary`, Institutions phase IN4): the counts of every institution of the diocese, by owner kind and by type. */
export interface DashboardInstitutions {
  total: number
  active: number
  closed: number
  dioceseOwned: number
  parishOwned: number
  congregationOwned: number
  independentOwned: number
  types: DashboardInstitutionType[]
}

/** One figure of the Institutions card. */
export interface DashboardInstitutionFigure {
  key: string
  label: string
  value: number
}

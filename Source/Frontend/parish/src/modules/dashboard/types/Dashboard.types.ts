import type { KpiTone } from '@app/components/workspace'

/** The parish header of the dashboard (`DashboardParishResult`): the letterhead, the patron, the vicariate, the dates and the pastor. */
export interface DashboardParish {
  parishName: string
  addressLine1: string
  addressLine2?: string | null
  city: string
  stateName?: string | null
  zipCode: string
  countryName?: string | null
  dioceseName: string
  pastorName?: string | null
  /** The logo as base64, or null when the parish has none. */
  logo?: string | null
  logoContentType?: string | null
  patron: string
  vicariateName?: string | null
  /** ISO date-time of the start of the parish. */
  startedOn: string
  /** ISO date-time of the establishment of the parish. */
  establishedOn: string
  mobile: string
  email: string
  pastorEmail?: string | null
  pastorMobile?: string | null
}

/** The sections the caller's role may read (`DashboardAccessResult`). */
export interface DashboardAccess {
  canReadAnnouncements: boolean
  canReadConnectCards: boolean
  canReadCouncils: boolean
  canReadAssociations: boolean
  canReadInstitutions: boolean
}

/** One figure: the menu feature it counts and the count. */
export interface DashboardTile {
  featureId: number
  total: number
}

/** One banner of the parish. */
export interface DashboardBanner {
  id: number
  originalFileName: string
  sortOrder: number
}

/** One of the latest announcements (`AnnouncementListResult`; the fields the dashboard shows). */
export interface DashboardAnnouncement {
  id: number
  title: string
  /** ISO date-time of the first day. */
  dateFrom: string
}

/** One current connect card. */
export interface DashboardConnectCard {
  id: number
  typeId: number
  name: string
  dateFrom: string
  dateTo: string
  link?: string | null
}

/** One council (kind 1) or association (kind 2) with its active members. */
export interface DashboardMinistry {
  kind: number
  id: number
  name: string
  memberCount: number
}

/** One institution of the parish. */
export interface DashboardInstitution {
  id: number
  name: string
  establishedOn: string
}

/** The answer of `Dashboard/GetDashboard`. */
export interface Dashboard {
  parish: DashboardParish
  access: DashboardAccess
  tiles: DashboardTile[]
  banners: DashboardBanner[]
  announcements: DashboardAnnouncement[]
  connectCards: DashboardConnectCard[]
  ministries: DashboardMinistry[]
  institutions: DashboardInstitution[]
}

/** How one figure is shown: its label, the page it opens and its order. */
export interface DashboardTileDefinition {
  featureId: number
  label: string
  path: string
  /** The soft colour of its card, chosen for what it counts (the Event and Donor KPI cards). */
  tone: KpiTone
}

/** One type of the Institutions card (`InstitutionReportTypeCountResult`): one of the types with the most institutions, or "Other" (`institutionTypeId` null). */
export interface DashboardInstitutionType {
  institutionTypeId: number | null
  institutionTypeName: string
  institutionCount: number
}

/**
 * The Institutions card (`InstitutionReport/GetInstitutionReportSummary`, Institutions phase IN4): the institutions the parish and its missions own, are located in or support,
 * active and closed, by owner kind, by relation and by type.
 */
export interface DashboardInstitutions {
  total: number
  active: number
  closed: number
  dioceseOwned: number
  parishOwned: number
  congregationOwned: number
  independentOwned: number
  owned: number
  locatedIn: number
  supported: number
  types: DashboardInstitutionType[]
}

/** One figure of the Institutions card. */
export interface DashboardInstitutionFigure {
  key: string
  label: string
  value: number
}


/** One upcoming event of the events grid (`ChurchEvent/GetEventList`; the fields the dashboard shows). Dates are `yyyy-MM-dd`, times `HH:mm` or null. */
export interface DashboardEvent {
  id: number
  title: string
  categoryName: string
  startDate: string
  isAllDay: boolean
  timeFrom: string | null
  venueName: string | null
  isDiocese: boolean
}

/** The events query the dashboard sends: the first page of the published, upcoming events, nearest first (`PageQuery` plus the filters of the grid). */
export interface DashboardEventQuery {
  pageNumber: number
  pageSize: number
  sortBy: string
  sortDescending: boolean
  status: number
  when: number
  source: number
}

/** One row of the news grid (`News/GetNewsList`; the fields the dashboard shows). The row carries no description. `publishAt` and `expiresAt` are UTC instants. */
export interface DashboardNewsItem {
  id: number
  title: string
  categoryName: string
  newsDate: string
  publishAt: string
  expiresAt: string | null
  isFeatured: boolean
}

/** The news query the dashboard sends: the first page of the published items, newest first (`PageQuery` plus the status and source filters). */
export interface DashboardNewsQuery {
  pageNumber: number
  pageSize: number
  sortBy: string
  sortDescending: boolean
  status: number
  source: number
}

/** The pastor message of the parish (`PastorMessage/GetPastorMessage`): the plain text and the time it was last saved (null when none). */
export interface DashboardPastorMessage {
  message: string
  changedAt: string | null
}

/** One day of the liturgy calendar (`LiturgyCalendar/GetLiturgyCalendar`, the Acutis readings): the title of the day, its readings and the special day, each null when the day has none. */
export interface DashboardLiturgyDay {
  id: number
  liturgyDate: string
  title: string
  firstReading: string | null
  psalms: string | null
  secondReading: string | null
  alleluia: string | null
  gospel: string | null
  dayOfSpecial: string | null
  notes: string | null
}

/** The days the liturgy calendar is read for (`GetLiturgyCalendar` answers at most 62 days). */
export interface DashboardLiturgyQuery {
  fromDate: string
  toDate: string
}

/** The cluster of the parish (`ClusterDashboardClusterResult`). */
export interface ClusterDashboardCluster {
  id: number
  code: string
  name: string
  mainParishId: number
  mainParishName: string
}

/** A parish of the cluster (`ClusterDashboardParishResult`): the parish filter and the parish switch. */
export interface ClusterDashboardParish {
  parishId: number
  parishName: string
  city: string | null
  isMainParish: boolean
  /** The user works in this parish now (the token's parish). */
  isCurrent: boolean
  /** The user's own parish. */
  isHome: boolean
}

/** The figures of the Cluster Dashboard (`ClusterDashboardFigureBaseResult`): register counts, sacraments and requests of the period, open requests now. */
export interface ClusterDashboardFigures {
  families: number
  members: number
  councils: number
  associations: number
  communities: number
  institutions: number
  baptisms: number
  firstCommunions: number
  confirmations: number
  marriages: number
  funerals: number
  anointings: number
  sacramentRequests: number
  pendingSacramentRequests: number
  pendingMassRequests: number
}

/** The key of one figure. */
export type ClusterFigureKey = keyof ClusterDashboardFigures

/** One tile of a group of counts (a figure, or a sum such as the parish groups): its key, its label and its count. */
export interface ClusterMetric {
  id: string
  label: string
  value: number
}

/** The figures of one selected parish (`ClusterDashboardFigureResult`). */
export interface ClusterDashboardParishFigures extends ClusterDashboardFigures {
  parishId: number
  parishName: string
}

/** An upcoming published event of a selected parish (`ClusterDashboardEventResult`). */
export interface ClusterDashboardEvent {
  eventId: number
  title: string
  /** ISO date-time of the first day. */
  startDate: string
  endDate: string
  isAllDay: boolean
  /** `HH:mm:ss`, or null for an all-day event. */
  timeFrom: string | null
  parishName: string
}

/** An open approval of a selected parish (`ClusterDashboardApprovalResult`): 1 sacrament request, 2 mass request. */
export interface ClusterDashboardApproval {
  kind: number
  id: number
  /** The sacrament of a sacrament request, or the intention of a mass request. */
  title: string
  parishName: string
  requestedByName: string
  /** ISO date-time (UTC). */
  requestedAt: string
}

/** The answer of `ClusterDashboard/GetClusterDashboard`. */
export interface ClusterDashboard {
  cluster: ClusterDashboardCluster | null
  parishes: ClusterDashboardParish[]
  figures: ClusterDashboardParishFigures[]
  totals: ClusterDashboardFigures
  events: ClusterDashboardEvent[]
  approvals: ClusterDashboardApproval[]
}

/** The query of the dashboard (`ClusterDashboardQueryDTO`): no `filterParishId` = every parish of the cluster. */
export interface ClusterDashboardQuery {
  filterParishId?: number
  dateFrom: string
  dateTo: string
}

/** The filter form: `parishId` '' = every parish of the cluster; ISO dates. */
export interface ClusterDashboardFilterValues {
  parishId: string
  fromDate: string
  toDate: string
}

/** The parish switch form. */
export interface ClusterSwitchFormValues {
  parishId: string
}

/** One figure as it is shown: its key and its Title Case label. */
export interface ClusterFigureDefinition {
  key: ClusterFigureKey
  label: string
}

/** The tabs of the page. */
export type ClusterDashboardTab = 'dashboard' | 'reports'

/** The consolidated reports. */
export type ClusterReportKey = 'statistical' | 'comparative' | 'sacramental' | 'requests' | 'approvals'

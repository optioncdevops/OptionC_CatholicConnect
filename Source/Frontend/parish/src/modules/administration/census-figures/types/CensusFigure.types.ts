/** The sections of the report that the tabs show: "All Statistics" shows every one. */
export type CensusTabKey = 'all' | 'demographics' | 'sacraments' | 'movement' | 'participation'

/** The cards of the report; each belongs to one tab (and to All Statistics). */
export type CensusSectionKey = 'overview' | 'demographics' | 'sacraments' | 'movement' | 'participation'

/** The choices of the filter, as the person made them (the select values are text). */
export interface CensusFilters {
  /** The parish, or `all` for every parish of the cluster. */
  parish: string
  /** The census year. */
  year: string
  /** The earlier year the report is compared with. */
  compareYear: string
}

/** One choice of a list. */
export interface CensusOption {
  value: string
  label: string
}

/** Who is reading the report: the parish of the signed-in user and whether it belongs to a cluster (then the other parishes of the cluster and the whole cluster can be read). */
export interface CensusScope {
  parishName: string
  inCluster: boolean
}

/** The lists the filter offers. */
export interface CensusOptions {
  parishes: CensusOption[]
  /** The census years that can be chosen, newest first. */
  years: number[]
  /** The earliest year a report can be compared with. */
  firstYear: number
}

/** The census figures of one parish (or of the cluster) in one year. */
export interface CensusFigures {
  households: number
  activeHouseholds: number
  catholicHouseholds: number
  newHouseholds: number
  householdsIn: number
  householdsOut: number
  parishioners: number
  activeParishioners: number
  catholicParishioners: number
  /** Parishioners in the five age groups (0-12, 13-17, 18-35, 36-59, 60+). */
  ageGroups: number[]
  /** The men among them, in the same five groups. */
  maleByAge: number[]
  openingPopulation: number
  newRegistrations: number
  births: number
  transfersIn: number
  transfersOut: number
  deaths: number
  /** The nine sacramental counts, in the order of `SACRAMENT_LABELS`. */
  sacraments: number[]
  /** The eight participation counts, in the order of `PARTICIPATION_LABELS`. */
  participation: number[]
}

/** One year of the trend chart. */
export interface CensusTrendPoint {
  year: number
  parishioners: number
  households: number
}

/** The whole report: the year, the year it is compared with and the years in between. */
export interface CensusReport {
  parishName: string
  year: number
  compareYear: number
  /** The day the figures stand at, `yyyy-MM-dd`. */
  asOf: string
  current: CensusFigures
  previous: CensusFigures
  trend: CensusTrendPoint[]
}

/** The colour of a figure in a table: a rise or a fall. */
export type CensusTone = 'success' | 'danger'

/** One cell of a report table. */
export interface CensusCell {
  text: string
  tone?: CensusTone
}

/** One row of a report table; `total` marks the closing row. */
export interface CensusRow {
  id: string
  label: string
  cells: CensusCell[]
  total?: boolean
}

/** How a report table is shown: `figure` one figure per line, `compare` the earlier year, the year and the change, `split` the parts of a total (men, women, total). */
export type CensusTableLayout = 'figure' | 'compare' | 'split'

/** One report table: a card with its title, headers and rows. */
export interface CensusTable {
  key: string
  title: string
  section: CensusSectionKey
  /** The header of the first column, then of each figure column. */
  headers: string[]
  rows: CensusRow[]
  /** True for a table that takes the whole width of the grid. */
  wide: boolean
  layout: CensusTableLayout
}

/** One of the four figures at the top of the report. */
export interface CensusHeadline {
  key: string
  label: string
  value: number
  /** The change since the comparison year. */
  change: number
  /** The change as a percentage of the comparison year. */
  changePercent: number
}

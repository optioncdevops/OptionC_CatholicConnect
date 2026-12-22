import { formatDate } from '@app/utilities/dateFormat'
import { formatDecimal, formatInteger, formatPercent, formatSignedInteger } from '@app/utilities/numberFormat'
import { intToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  CensusCell,
  CensusFigures,
  CensusFilters,
  CensusHeadline,
  CensusOption,
  CensusOptions,
  CensusReport,
  CensusRow,
  CensusSectionKey,
  CensusTable,
  CensusTabKey,
} from '../types/CensusFigure.types'

/** The route of the page (menu "Census Figures", Administration). */
export const CENSUS_ROUTES = Object.freeze({ page: '/census-figures' } as const)

/** The tabs of the report in order; "All Statistics" opens first. */
export const CENSUS_TABS: readonly { key: CensusTabKey; label: string }[] = [
  { key: 'all', label: 'All Statistics' },
  { key: 'demographics', label: 'Demographics' },
  { key: 'sacraments', label: 'Sacraments' },
  { key: 'movement', label: 'Population Movement' },
  { key: 'participation', label: 'Participation & Trends' },
]

export const DEFAULT_CENSUS_TAB: CensusTabKey = 'all'

/** The filter the page opens with: the first parish, the running census year and the year before it. */
export const DEFAULT_CENSUS_FILTERS: CensusFilters = { parish: 'mary', year: '2026', compareYear: '2025' }

const AGE_LABELS = ['0–12 Years', '13–17 Years', '18–35 Years', '36–59 Years', '60+ Years']
const AGE_CHART_LABELS = ['0–12 Yrs', '13–17 Yrs', '18–35 Yrs', '36–59 Yrs', '60+ Yrs']
const SACRAMENT_LABELS = ['Infant Baptisms', 'Adult Baptisms', 'First Holy Communion', 'Confirmation', 'Catholic Marriages', 'Mixed Marriages', 'Reception Into Full Communion', 'Anointing Of The Sick', 'Funerals']
const PARTICIPATION_LABELS = ['Average Weekend Mass Attendance', 'Religious Education Students', 'OCIA Candidates', 'Registered Ministries', 'Active Ministry Members', 'Parish Councils', 'Groups And Associations', 'Registered Volunteers']

/** One value of a chart. */
export interface CensusChartValue {
  name: string
  value: number
}

const sum = (values: readonly number[]): number => values.reduce((total, value) => total + value, 0)
const at = (values: readonly number[], index: number): number => values[index] ?? 0

/** The census years as select options, newest first. */
export const toYearOptions = (options: CensusOptions): CensusOption[] => options.years.map((year) => ({ value: intToText(year), label: intToText(year) }))

/** The years a report can be compared with: every year before the census year back to the first one, newest first. */
export const comparisonYearOptions = (options: CensusOptions, year: string): CensusOption[] => {
  const limit = toPositiveInt(year) ?? 0
  const years: CensusOption[] = []
  for (let value = limit - 1; value >= options.firstYear; value -= 1) years.push({ value: intToText(value), label: intToText(value) })
  return years
}

/** The filter after the census year changed: a comparison year that is no longer earlier moves to the year before. */
export const withCensusYear = (filters: CensusFilters, year: string): CensusFilters => {
  const limit = toPositiveInt(year) ?? 0
  return { ...filters, year, compareYear: (toPositiveInt(filters.compareYear) ?? 0) < limit ? filters.compareYear : intToText(limit - 1) }
}

/** True when a card of `section` shows under `tab`: All Statistics shows every card, another tab only its own. */
export const isSectionShown = (tab: CensusTabKey, section: CensusSectionKey): boolean => tab === 'all' || tab === section

/** The parts of the report in order, each with the line under its title (the headings show under All Statistics; a single tab shows its part without one). */
export const CENSUS_SECTIONS: readonly { key: CensusSectionKey; title: string; description: string }[] = [
  { key: 'overview', title: 'Overview', description: 'The year against the comparison year' },
  { key: 'demographics', title: 'Demographics', description: 'Gender, age, households and membership of the registered parishioners' },
  { key: 'sacraments', title: 'Sacraments', description: 'The sacraments of the year against the comparison year' },
  { key: 'movement', title: 'Population Movement', description: 'How the population changed during the year' },
  { key: 'participation', title: 'Participation & Trends', description: 'Parish life and the census figures of each year' },
]

/** The route of the Cluster Dashboard: its menu row exists only while the parish of the user is in a cluster, so the menu says whether the user may read the other parishes of the cluster. */
export const CLUSTER_MENU_ROUTE = '/cluster-dashboard'

/** The figure of a change, with its colour: a rise is green, a fall red, no change plain. */
const changeCell = (change: number): CensusCell => ({ text: formatSignedInteger(change), tone: change > 0 ? 'success' : change < 0 ? 'danger' : undefined })

const count = (value: number): CensusCell => ({ text: formatInteger(value) })
const row = (id: string, label: string, cells: CensusCell[], total = false): CensusRow => ({ id, label, cells, total })

/** The change as a ratio of the earlier figure; undefined when there was no earlier figure to compare with. */
const ratioOf = (current: number, previous: number): number | undefined => (previous === 0 ? undefined : (current - previous) / previous)

const percentText = (ratio: number | undefined, decimals: number): string => (ratio === undefined ? '-' : formatPercent(ratio, decimals))

/** The men and women of a report. */
export const genderOf = (figures: CensusFigures): { male: number; female: number } => {
  const male = sum(figures.maleByAge)
  return { male, female: figures.parishioners - male }
}

/** The share of men, in whole percent (the women are the rest). */
export const malePercent = (figures: CensusFigures): number => (figures.parishioners === 0 ? 0 : Math.round((genderOf(figures).male / figures.parishioners) * 100))

/** The two parts of the gender chart. */
export const genderChart = (figures: CensusFigures): CensusChartValue[] => {
  const { male, female } = genderOf(figures)
  return [{ name: 'Male', value: male }, { name: 'Female', value: female }]
}

/** The five age groups of the age chart. */
export const ageChart = (figures: CensusFigures): CensusChartValue[] => figures.ageGroups.map((value, index) => ({ name: AGE_CHART_LABELS[index] ?? '', value }))

/** The years of the trend chart: each census year up to the one reported, with its parishioners and households. */
export const trendRows = (report: CensusReport): { name: string; parishioners: number; households: number }[] =>
  report.trend.map((point) => ({ name: intToText(point.year), parishioners: point.parishioners, households: point.households }))

/** The five movements of the year as bars: new registrations, births, transfers in and out, deaths. */
export const movementChart = (figures: CensusFigures): CensusChartValue[] => [
  { name: 'New Registrations', value: figures.newRegistrations },
  { name: 'Births', value: figures.births },
  { name: 'Transfers In', value: figures.transfersIn },
  { name: 'Transfers Out', value: figures.transfersOut },
  { name: 'Deaths', value: figures.deaths },
]

/** How many of the twelve columns a table takes: the movement and participation tables sit beside their chart, a wide table has the row, the others share it. */
export const tableSpan = (table: CensusTable): '5' | '6' | '12' => (table.section === 'movement' || table.section === 'participation' ? '5' : table.wide ? '12' : '6')

/** The four figures at the top of the report with their change since the comparison year. */
export const toHeadlines = (report: CensusReport): CensusHeadline[] => {
  const { current, previous } = report
  const make = (key: string, label: string, value: number, before: number): CensusHeadline => ({ key, label, value, change: value - before, changePercent: Math.round((ratioOf(value, before) ?? 0) * 1000) / 10 })
  return [
    make('households', 'Registered Households', current.households, previous.households),
    make('parishioners', 'Registered Parishioners', current.parishioners, previous.parishioners),
    make('active', 'Active Parishioners', current.activeParishioners, previous.activeParishioners),
    make('newHouseholds', 'New Households', current.newHouseholds, previous.newHouseholds),
  ]
}

/** The line under a headline figure: "+30 vs. 2025". */
export const headlineHint = (headline: CensusHeadline, compareYear: number): string => `${formatSignedInteger(headline.change)} vs. ${intToText(compareYear)}`

/** The day the figures stand at, for the line above the figures. */
export const asOfText = (report: CensusReport): string => `As of ${formatDate(report.asOf)}`

/** The right-hand text of the report footer: the parish and the census year. */
export const footerText = (report: CensusReport): string => `${report.parishName} • Census ${intToText(report.year)}`

/** The rows of the household table. */
const householdRows = (now: CensusFigures): CensusRow[] => {
  const counts: [string, number][] = [
    ['Registered Households', now.households],
    ['Active Households', now.activeHouseholds],
    ['Inactive Households', now.households - now.activeHouseholds],
    ['Catholic Households', now.catholicHouseholds],
    ['Mixed-Faith Households', now.households - now.catholicHouseholds],
    ['New Households Registered', now.newHouseholds],
    ['Households Transferred In', now.householdsIn],
    ['Households Transferred Out', now.householdsOut],
  ]
  return [
    ...counts.map(([label, value], index) => row(`household${String(index)}`, label, [count(value)])),
    row('householdSize', 'Average Household Size', [{ text: formatDecimal(now.households === 0 ? 0 : now.parishioners / now.households, 2, 2) }]),
  ]
}

/** The report as its tables, in the order of the page. */
export const toCensusTables = (report: CensusReport): CensusTable[] => {
  const { current: now, previous: before, year, compareYear } = report
  const y = intToText(year)
  const c = intToText(compareYear)
  const pair = (current: number, previous: number): CensusCell[] => [count(previous), count(current), changeCell(current - previous), { text: percentText(ratioOf(current, previous), 1) }]
  const comparison: [string, number, number][] = [
    ['Registered Households', now.households, before.households],
    ['Registered Parishioners', now.parishioners, before.parishioners],
    ['Active Parishioners', now.activeParishioners, before.activeParishioners],
    ['Baptisms', at(now.sacraments, 0) + at(now.sacraments, 1), at(before.sacraments, 0) + at(before.sacraments, 1)],
    ['First Holy Communion', at(now.sacraments, 2), at(before.sacraments, 2)],
    ['Confirmations', at(now.sacraments, 3), at(before.sacraments, 3)],
    ['Marriages', at(now.sacraments, 4) + at(now.sacraments, 5), at(before.sacraments, 4) + at(before.sacraments, 5)],
    ['Funerals', at(now.sacraments, 8), at(before.sacraments, 8)],
  ]
  const { male, female } = genderOf(now)
  const men = now.maleByAge
  const ageRows = now.ageGroups.map((total, index) => row(`age${String(index)}`, AGE_LABELS[index] ?? '', [count(at(men, index)), count(total - at(men, index)), count(total)]))
  const closing = now.parishioners
  return [
    { key: 'comparison', layout: 'compare', title: 'Annual Census Comparison', section: 'overview', headers: ['Particulars', c, y, 'Change', 'Change %'], wide: true, rows: comparison.map(([label, current, previous], index) => row(`comparison${String(index)}`, label, pair(current, previous))) },
    {
      key: 'households', layout: 'figure', title: 'Household Statistics', section: 'demographics', headers: ['Particulars', 'Total'], wide: false,
      rows: householdRows(now),
    },
    {
      key: 'membership', layout: 'figure', title: 'Membership Statistics', section: 'demographics', headers: ['Particulars', 'Total'], wide: false,
      rows: [
        row('member0', 'Registered Parishioners', [count(now.parishioners)]),
        row('member1', 'Active Parishioners', [count(now.activeParishioners)]),
        row('member2', 'Inactive Parishioners', [count(now.parishioners - now.activeParishioners)]),
        row('member3', 'Catholic Parishioners', [count(now.catholicParishioners)]),
        row('member4', 'Non-Catholic Household Members', [count(now.parishioners - now.catholicParishioners)]),
      ],
    },
    { key: 'demographics', layout: 'split', title: 'Parishioner Demographics', section: 'demographics', headers: ['Age Group', 'Male', 'Female', 'Total'], wide: true, rows: [...ageRows, row('ageTotal', 'Total', [count(male), count(female), count(now.parishioners)], true)] },
    { key: 'sacraments', layout: 'compare', title: 'Sacramental Statistics', section: 'sacraments', headers: ['Sacrament', c, y, 'Change'], wide: true, rows: SACRAMENT_LABELS.map((label, index) => row(`sacrament${String(index)}`, label, [count(at(before.sacraments, index)), count(at(now.sacraments, index)), changeCell(at(now.sacraments, index) - at(before.sacraments, index))])) },
    {
      key: 'movement', layout: 'figure', title: 'Annual Population Movement', section: 'movement', headers: ['Particulars', 'Count'], wide: false,
      rows: [
        row('move0', 'Opening Population', [count(now.openingPopulation)]),
        row('move1', 'New Registrations', [{ text: formatSignedInteger(now.newRegistrations) }]),
        row('move2', 'Births', [{ text: formatSignedInteger(now.births) }]),
        row('move3', 'Transfers In', [{ text: formatSignedInteger(now.transfersIn) }]),
        row('move4', 'Transfers Out', [{ text: formatSignedInteger(-now.transfersOut) }]),
        row('move5', 'Deaths', [{ text: formatSignedInteger(-now.deaths) }]),
        row('move6', 'Closing Population', [count(closing)]),
        row('move7', 'Net Population Growth', [changeCell(closing - now.openingPopulation)]),
        row('move8', 'Growth Rate', [{ text: percentText(ratioOf(closing, now.openingPopulation), 2) }]),
      ],
    },
    { key: 'participation', layout: 'figure', title: 'Parish Participation', section: 'participation', headers: ['Particulars', 'Total'], wide: false, rows: PARTICIPATION_LABELS.map((label, index) => row(`participation${String(index)}`, label, [count(at(now.participation, index))])) },
  ]
}


/** Quotes a CSV cell. */
const csvCell = (text: string): string => `"${text.replaceAll('"', '""')}"`

/** The report as CSV text (with the byte order mark Excel needs): the title, each table under its own title, then the years of the trend. */
export const toCensusCsv = (report: CensusReport): string => {
  const lines: string[][] = [
    ['Parish Census Figures'],
    [report.parishName, intToText(report.year), 'Comparison', intToText(report.compareYear)],
    ['Illustrative sample data'],
    [],
  ]
  for (const table of toCensusTables(report)) {
    lines.push([table.title], table.headers, ...table.rows.map((item) => [item.label, ...item.cells.map((cell) => cell.text)]), [])
  }
  lines.push(['Year-Wise Census Trends'], ['Year', 'Parishioners', 'Households'], ...report.trend.map((point) => [intToText(point.year), intToText(point.parishioners), intToText(point.households)]))
  return `\uFEFF${lines.map((line) => line.map(csvCell).join(',')).join('\r\n')}`
}

/** The file name of the CSV of a report. */
export const censusCsvFileName = (report: CensusReport): string => `Parish_Census_${intToText(report.year)}`

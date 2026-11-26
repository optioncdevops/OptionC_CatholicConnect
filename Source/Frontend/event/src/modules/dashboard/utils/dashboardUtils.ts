import type { ChartRow, ProgressRow } from '@app/components/charts'
import type { Option } from '@app/components/form'
import { formatLongDate, monthName, shiftIsoDate, todayIsoDate } from '@app/utilities/dateFormat'
import { formatAmount, formatMoney, formatMoneyWhole } from '@app/utilities/format'
import { liturgicalSeasonOf } from '@app/utilities/liturgicalCalendar'
import { intToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type { DashboardCard, DashboardData, DashboardFilter, DashboardFinanceRow, DashboardIncome, DashboardPeriod, DashboardRevenue, DashboardTask } from '../types/Dashboard.types'

/** The months of a year, the number of years the year select lists before and after this year, the length of the year in an ISO date and the start of the month in it. */
const MONTHS_IN_YEAR = 12
const YEARS_BEFORE = 5
const YEARS_AFTER = 2
const YEAR_TEXT_LENGTH = 4
const MONTH_TEXT_START = 5
const MONTH_TEXT_END = 7

/** The most events the schedule shows (the API sends up to five ongoing and five upcoming). */
export const SCHEDULE_LIMIT = 6

/** A share of a whole as a percentage, 0 when the whole is zero. */
const PERCENT = 100
const percentOf = (part: number, whole: number): number => (whole <= 0 ? 0 : (part / whole) * PERCENT)

/** The phase texts of a card, as the API sends them. */
export const CARD_PHASES = Object.freeze({ ongoing: 'Ongoing', upcoming: 'Upcoming' } as const)

/** The cards of one phase, in the API's order (earliest start first). */
export const cardsOfPhase = (cards: readonly DashboardCard[], phase: string): DashboardCard[] => cards.filter((card) => card.phase === phase)

/** The ongoing events first, then the upcoming ones, as one list for the schedule. */
export const scheduleCards = (cards: readonly DashboardCard[]): DashboardCard[] =>
  [...cardsOfPhase(cards, CARD_PHASES.ongoing), ...cardsOfPhase(cards, CARD_PHASES.upcoming)].slice(0, SCHEDULE_LIMIT)

/** The checklist of a card as text: `4 Of 9 Done`, or `No Checklist` when the event has no task. */
export const checklistText = (card: DashboardCard): string => (card.checklistTotal === 0 ? 'No Checklist' : `${intToText(card.checklistDone)} Of ${intToText(card.checklistTotal)} Done`)

/** The period choices of the header filter; the API filters by one month, so every preset is a month. */
export const PERIOD = Object.freeze({ allTime: 'all', thisMonth: 'this', lastMonth: 'last', nextMonth: 'next', custom: 'custom' } as const)

/** The options of the period select. */
export const PERIOD_OPTIONS: Option[] = [
  { value: PERIOD.allTime, label: 'All Time' },
  { value: PERIOD.thisMonth, label: 'This Month' },
  { value: PERIOD.lastMonth, label: 'Last Month' },
  { value: PERIOD.nextMonth, label: 'Next Month' },
  { value: PERIOD.custom, label: 'Pick A Month' },
]

/** The months of the custom picker (the month number as text, the English month name). */
export const MONTH_OPTIONS: Option[] = Array.from({ length: MONTHS_IN_YEAR }, (_, index) => ({ value: intToText(index + 1), label: monthName(index + 1) }))

/** The years of the custom picker: the five years before this year, this year and the two after it, latest first. */
export const yearOptions = (): Option[] => {
  const thisYear = toPositiveInt(todayIsoDate().slice(0, YEAR_TEXT_LENGTH)) ?? 0
  return Array.from({ length: YEARS_BEFORE + YEARS_AFTER + 1 }, (_, index) => thisYear + YEARS_AFTER - index).map((year) => ({ value: intToText(year), label: intToText(year) }))
}

/** Months from this month for each preset. */
const PRESET_OFFSET: Record<string, number> = { [PERIOD.thisMonth]: 0, [PERIOD.lastMonth]: -1, [PERIOD.nextMonth]: 1 }

/** The period of the address (`?period=&year=&month=`): an unknown preset is All Time. */
export const toDashboardPeriod = (period: string | null, year: string | null, month: string | null): DashboardPeriod => ({
  period: PERIOD_OPTIONS.some((option) => option.value === period) ? (period ?? PERIOD.allTime) : PERIOD.allTime,
  year: year ?? '',
  month: month ?? '',
})

/** The filter the API takes: a preset gives its month, Pick A Month needs both selects, All Time gives no filter. */
export const toDashboardFilter = ({ period, year, month }: DashboardPeriod): DashboardFilter => {
  const offset = PRESET_OFFSET[period]
  if (offset !== undefined) {
    const iso = shiftIsoDate(todayIsoDate(), offset)
    const presetYear = toPositiveInt(iso.slice(0, YEAR_TEXT_LENGTH))
    const presetMonth = toPositiveInt(iso.slice(MONTH_TEXT_START, MONTH_TEXT_END))
    return presetYear !== undefined && presetMonth !== undefined ? { year: presetYear, month: presetMonth } : {}
  }
  const yearNumber = toPositiveInt(year)
  const monthNumber = toPositiveInt(month)
  return period === PERIOD.custom && yearNumber !== undefined && monthNumber !== undefined ? { year: yearNumber, month: monthNumber } : {}
}

/** What the figures cover: `Nov 2026`, or `All Time`. */
export const dashboardPeriodText = (period: DashboardPeriod): string => {
  const filter = toDashboardFilter(period)
  return filter.year !== undefined && filter.month !== undefined ? `${monthName(filter.month, 'short')} ${intToText(filter.year)}` : 'All Time'
}

/** The line next to the page title: today's date and the liturgical season. */
export const dashboardDateLine = (): string => {
  const now = new Date()
  return joinFilled([formatLongDate(now), liturgicalSeasonOf(now).name], ' · ')
}

/** Bookings, donations and sponsorships merged into one row per currency, with the total. */
export const financeRows = (revenue: readonly DashboardRevenue[], income: readonly DashboardIncome[]): DashboardFinanceRow[] => {
  const rows = new Map<string, DashboardFinanceRow>()
  const rowOf = (code: string): DashboardFinanceRow => {
    const existing = rows.get(code) ?? { currencyCode: code, bookings: 0, donations: 0, sponsorships: 0, total: 0 }
    rows.set(code, existing)
    return existing
  }
  revenue.forEach((item) => { rowOf(item.currencyCode).bookings += item.amount })
  income.forEach((item) => {
    const target = rowOf(item.currencyCode)
    target.donations += item.donationAmount
    target.sponsorships += item.sponsorAmount
  })
  return [...rows.values()].map((item) => ({ ...item, total: item.bookings + item.donations + item.sponsorships }))
}

/** The Total Finance figure: the total of the first currency (the largest) with its currency; with more than one currency the others are named in the hint, so amounts of different currencies are never added. */
export const financeKpi = (rows: readonly DashboardFinanceRow[]): { value: string; hint: string } => {
  const [first, ...others] = [...rows].sort((a, b) => b.total - a.total)
  if (!first) return { value: formatAmount(0), hint: 'No income yet' }
  return { value: formatMoneyWhole(first.total, first.currencyCode), hint: others.length === 0 ? 'Bookings, donations, sponsors' : `And ${intToText(others.length)} more ${others.length === 1 ? 'currency' : 'currencies'}` }
}

/**
 * The event status slices of the donut: ongoing, upcoming and past are exclusive by the API's own definition (started and not ended, not started, ended); an event that is in none of them
 * (for example one with no dates) is `Other`, so the centre total always equals the Total Events figure. `Other` is left out when it is zero.
 */
export const statusSlices = (data: Pick<DashboardData, 'totalEvents' | 'ongoingEvents' | 'upcomingEvents' | 'pastEvents'>): { name: string; value: number }[] => {
  const counted = data.ongoingEvents + data.upcomingEvents + data.pastEvents
  const other = Math.max(0, data.totalEvents - counted)
  return [
    { name: 'Ongoing', value: data.ongoingEvents },
    { name: 'Upcoming', value: data.upcomingEvents },
    { name: 'Past', value: data.pastEvents },
    ...(other > 0 ? [{ name: 'Other', value: other }] : []),
  ]
}

/** The total of one currency as money (`$86,400.00`). */
export const financeTotalText = (row: DashboardFinanceRow): string => formatMoney(row.total, row.currencyCode)

/** The bars of the collection breakdown of one currency: bookings, donations and sponsorships, every one kept even when it is zero. */
export const financeBars = (row: DashboardFinanceRow): ChartRow[] => [
  { name: 'Bookings', value: row.bookings, display: formatMoney(row.bookings, row.currencyCode) },
  { name: 'Donations', value: row.donations, display: formatMoney(row.donations, row.currencyCode) },
  { name: 'Sponsorships', value: row.sponsorships, display: formatMoney(row.sponsorships, row.currencyCode) },
]

/**
 * The readiness rows: the events of the schedule with their checklist completion. An event with no checklist says `No Checklist` instead of 0%; an event that has an overdue task
 * (the API's own flag on the pending tasks) is marked for attention.
 */
export const readinessRows = (cards: readonly DashboardCard[], tasks: readonly DashboardTask[]): ProgressRow[] => {
  const withOverdue = new Set(tasks.filter((task) => task.isOverdue).map((task) => task.eventId))
  return scheduleCards(cards).map((card) => {
    if (card.checklistTotal === 0) return { name: card.name, percent: 0, label: 'No checklist', state: 'muted' as const }
    const percent = Math.round(percentOf(card.checklistDone, card.checklistTotal))
    return { name: card.name, percent, label: `${intToText(card.checklistDone)} of ${intToText(card.checklistTotal)} · ${intToText(percent)}%`, state: withOverdue.has(card.id) ? ('attention' as const) : ('normal' as const) }
  })
}

/** The fundraising events with a target: the bar is the share raised (never past 100%), the label says the real percentage, so an event past its target is not misread. */
export const campaignRows = (cards: readonly DashboardCard[]): ProgressRow[] =>
  cards.filter((card) => card.isFundRaising).map((card) => {
    const raised = formatMoney(card.collectedAmount, card.currencyCode)
    const target = card.targetAmount ?? 0
    if (target <= 0) return { name: card.name, percent: 0, label: `${raised} raised · No target`, state: 'muted' as const }
    const real = Math.round(percentOf(card.collectedAmount, target))
    return { name: card.name, percent: Math.min(PERCENT, real), label: `${intToText(real)}% · ${raised} of ${formatMoney(target, card.currencyCode)}`, state: 'normal' as const }
  })

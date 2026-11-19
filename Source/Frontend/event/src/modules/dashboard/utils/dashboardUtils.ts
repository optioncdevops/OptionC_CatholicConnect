import type { Option } from '@app/components/form'
import { formatLongDate, monthName, shiftIsoDate, todayIsoDate } from '@app/utilities/dateFormat'
import { formatAmount } from '@app/utilities/format'
import { liturgicalSeasonOf } from '@app/utilities/liturgicalCalendar'
import { intToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type { DashboardCard, DashboardCardSponsor, DashboardFilter, DashboardFinanceRow, DashboardIncome, DashboardPeriod, DashboardRevenue } from '../types/Dashboard.types'

/** The months of a year, the number of years the year select lists before and after this year, the length of the year in an ISO date and the start of the month in it. */
const MONTHS_IN_YEAR = 12
const YEARS_BEFORE = 5
const YEARS_AFTER = 2
const YEAR_TEXT_LENGTH = 4
const MONTH_TEXT_START = 5
const MONTH_TEXT_END = 7

/** The hours at which morning and afternoon end. */
const NOON = 12
const EVENING = 18

/** The phase texts of a card, as the API sends them. */
export const CARD_PHASES = Object.freeze({ ongoing: 'Ongoing', upcoming: 'Upcoming' } as const)

/** The most cards one column shows; a column with more events than this shows View All (the API returns up to five per phase). */
export const CARDS_PER_COLUMN = 3

/** The type of sponsorship Title Sponsor (the other one is Associate Sponsor). */
const TITLE_SPONSOR = 1

/** The cards of one phase, in the API's order (earliest start first). */
export const cardsOfPhase = (cards: readonly DashboardCard[], phase: string): DashboardCard[] => cards.filter((card) => card.phase === phase)

/** The title sponsors of a card. */
export const titleSponsors = (card: DashboardCard): DashboardCardSponsor[] => card.sponsors.filter((sponsor) => sponsor.sponsorshipType === TITLE_SPONSOR)

/** The associate sponsors of a card. */
export const associateSponsors = (card: DashboardCard): DashboardCardSponsor[] => card.sponsors.filter((sponsor) => sponsor.sponsorshipType !== TITLE_SPONSOR)

/** The share of the checklist tasks that are done, 0 to 100 (0 when the event has no task). */
export const checklistPercent = (card: DashboardCard): number => (card.checklistTotal === 0 ? 0 : (card.checklistDone / card.checklistTotal) * 100)

/** The text of a money amount with the currency of the event (`1,250.00 USD`). */
export const moneyText = (amount: number, currencyCode: string): string => `${formatAmount(amount)} ${currencyCode}`.trim()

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

/** The line under the page title: greeting with the first name, today's date and the liturgical season. */
export const dashboardHeaderLine = (name: string | undefined): string => {
  const now = new Date()
  const hour = now.getHours()
  const greeting = hour < NOON ? 'Good Morning' : hour < EVENING ? 'Good Afternoon' : 'Good Evening'
  const first = name?.split(' ')[0]
  return joinFilled([first ? `${greeting}, ${first}` : greeting, formatLongDate(now), liturgicalSeasonOf(now).name], ' · ')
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

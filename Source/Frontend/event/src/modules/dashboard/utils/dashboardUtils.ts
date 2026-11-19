import type { Option } from '@app/components/form'
import { monthName, todayIsoDate } from '@app/utilities/dateFormat'
import { formatAmount } from '@app/utilities/format'
import { intToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { DashboardCard, DashboardCardSponsor, DashboardFilter } from '../types/Dashboard.types'

/** The months of a year, the number of years the year select lists before and after this year, and the length of the year in an ISO date. */
const MONTHS_IN_YEAR = 12
const YEARS_BEFORE = 5
const YEARS_AFTER = 2
const YEAR_TEXT_LENGTH = 4

/** The phase texts of a card, as the API sends them. */
export const CARD_PHASES = Object.freeze({ ongoing: 'Ongoing', upcoming: 'Upcoming' } as const)

/** The most cards one column shows; a column with more events than this shows View More (the API returns at most this many per phase). */
export const CARDS_PER_COLUMN = 5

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

/** The months of the filter select (the month number as text, the English month name). */
export const MONTH_OPTIONS: Option[] = Array.from({ length: MONTHS_IN_YEAR }, (_, index) => ({ value: intToText(index + 1), label: monthName(index + 1) }))

/** The years of the filter select: the five years before this year, this year and the two after it, latest first. */
export const yearOptions = (): Option[] => {
  const thisYear = toPositiveInt(todayIsoDate().slice(0, YEAR_TEXT_LENGTH)) ?? 0
  return Array.from({ length: YEARS_BEFORE + YEARS_AFTER + 1 }, (_, index) => thisYear + YEARS_AFTER - index).map((year) => ({ value: intToText(year), label: intToText(year) }))
}

/** The filter the API takes from the two selects (each is the number as text, or empty): both set gives the month, otherwise no filter. */
export const toDashboardFilter = (year: string, month: string): DashboardFilter => {
  const yearNumber = toPositiveInt(year)
  const monthNumber = toPositiveInt(month)
  return yearNumber !== undefined && monthNumber !== undefined ? { year: yearNumber, month: monthNumber } : {}
}

/** What the figures cover, for the line beside the filter: the chosen month and year, or `All Time` when no complete filter is set. */
export const dashboardPeriodText = (year: string, month: string): string => {
  const filter = toDashboardFilter(year, month)
  return filter.year !== undefined && filter.month !== undefined ? `${monthName(filter.month)} ${intToText(filter.year)}` : 'All Time'
}

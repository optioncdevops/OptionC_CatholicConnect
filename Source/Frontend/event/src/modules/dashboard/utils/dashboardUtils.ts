import { formatAmount } from '@app/utilities/format'
import type { DashboardCard, DashboardCardSponsor } from '../types/Dashboard.types'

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

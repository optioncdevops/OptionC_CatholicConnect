import type { HealthPeriod } from '../types/HealthDashboard.types'

/** The texts of the form rules: sentence-case sentences that name the field. */
export const HEALTH_MESSAGES = Object.freeze({
  periodOrder: 'The end date cannot be before the start date.',
} as const)

/** An error text for the global period (an end before the start), or `undefined` when it is acceptable. */
export const periodError = (period: Pick<HealthPeriod, 'fromDate' | 'toDate'>): string | undefined =>
  period.fromDate !== '' && period.toDate !== '' && period.toDate < period.fromDate ? HEALTH_MESSAGES.periodOrder : undefined

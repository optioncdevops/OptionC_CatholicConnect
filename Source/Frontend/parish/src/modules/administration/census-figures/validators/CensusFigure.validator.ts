import type { CensusFilters } from '../types/CensusFigure.types'

/*
 * Rules of the Parish Census Figures filter: a preview of what the API will check (the API validator is authoritative).
 */

/** The texts of the preview rules: Title Case sentences that name the field. */
export const CENSUS_FILTER_MESSAGES = Object.freeze({
  parishRequired: 'Parish Is Required.',
  yearRequired: 'Census Year Is Required.',
  compareYearRequired: 'Comparison Year Is Required.',
  compareYearOrder: 'Comparison Year Must Be Earlier Than The Census Year.',
} as const)

/** The first problem of the filter, or `undefined` when the report may be read: every choice made, and the comparison year earlier than the census year. */
export const validateCensusFilters = (filters: CensusFilters): string | undefined => {
  if (filters.parish === '') return CENSUS_FILTER_MESSAGES.parishRequired
  if (filters.year === '') return CENSUS_FILTER_MESSAGES.yearRequired
  if (filters.compareYear === '') return CENSUS_FILTER_MESSAGES.compareYearRequired
  return filters.compareYear < filters.year ? undefined : CENSUS_FILTER_MESSAGES.compareYearOrder
}

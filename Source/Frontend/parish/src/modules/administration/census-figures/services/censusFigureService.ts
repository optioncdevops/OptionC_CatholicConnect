import type { ApiResult } from '@app/api/unwrapEnvelope'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { toPositiveInt } from '@app/utilities/valueConvert'
import type { CensusFilters, CensusOptions, CensusReport, CensusScope } from '../types/CensusFigure.types'
import { SAMPLE_FIRST_YEAR, SAMPLE_YEARS, sampleFigures, sampleParishes, sampleTrend } from './censusFigureSampleData'

/** The status of a successful call (the API will send it, with its own message). */
const OK = 200

/** The year the sample treats as the running one: its figures stand at today, every other year at 31 December. */
const CURRENT_YEAR = 2026

const answer = <T>(data: T): Promise<ApiResult<T>> => Promise.resolve({ data, statusCode: OK, statusMessage: '' })

/**
 * Parish Census Figures. PROTOTYPE: answers from `censusFigureSampleData` (no API call yet). Each method keeps the shape of the real call, an `ApiResult`
 * (rule F-11), so the hook and the page do not change when `httpClient` replaces the sample data.
 */
export const censusFigureService = {
  /** The lists of the filter: the parishes the user may read (the own parish; with a cluster, its other parishes and the whole cluster) and the census years. */
  getOptions: (scope: CensusScope): Promise<ApiResult<CensusOptions>> => answer({ parishes: sampleParishes(scope), years: SAMPLE_YEARS, firstYear: SAMPLE_FIRST_YEAR }),

  /** The report of the filter: the figures of the year and of the comparison year, and the trend of the years between. */
  getReport: (filters: CensusFilters, scope: CensusScope): Promise<ApiResult<CensusReport>> => {
    const year = toPositiveInt(filters.year) ?? CURRENT_YEAR
    const compareYear = toPositiveInt(filters.compareYear) ?? year - 1
    return answer({
      parishName: sampleParishes(scope).find((parish) => parish.value === filters.parish)?.label ?? '',
      year,
      compareYear,
      asOf: year === CURRENT_YEAR ? todayIsoDate() : `${filters.year}-12-31`,
      current: sampleFigures(year, filters.parish),
      previous: sampleFigures(compareYear, filters.parish),
      trend: sampleTrend(year, filters.parish),
    })
  },
}

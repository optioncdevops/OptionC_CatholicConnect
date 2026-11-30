import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { circularService } from '../services/circularService'
import type { CircularAcknowledgmentQuery } from '../types/Circular.types'
import { circularKeys } from './useCircular'

/** The query key of the report; under `circularKeys.all`, so a change of a circular refreshes it too. */
const reportKey = (query: CircularAcknowledgmentQuery) => [...circularKeys.all, 'acknowledgments', query] as const

/** The acknowledgment report of one circular (Diocese portal, manager only): the summary and one page of target parishes; the previous rows stay while the next page loads. */
export const useCircularAcknowledgmentReport = (query: CircularAcknowledgmentQuery) =>
  useQuery({ queryKey: reportKey(query), queryFn: () => circularService.acknowledgmentReport(query), select: (result) => result.data, placeholderData: keepPreviousData })

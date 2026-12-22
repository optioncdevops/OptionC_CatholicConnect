import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { censusFigureService } from '../services/censusFigureService'
import type { CensusFilters, CensusScope } from '../types/CensusFigure.types'

/** Query keys of the census figures module: the whole filter is in the report key. */
export const censusFigureKeys = {
  all: ['census-figures'] as const,
  options: (scope: CensusScope) => ['census-figures', 'options', scope] as const,
  report: (filters: CensusFilters, scope: CensusScope) => ['census-figures', 'report', filters, scope] as const,
}

export const useCensusOptions = (scope: CensusScope) =>
  useQuery({ queryKey: censusFigureKeys.options(scope), queryFn: () => censusFigureService.getOptions(scope), select: (result) => result.data })

/** The report of the applied filter; the previous report stays on screen while the next one is read. */
export const useCensusReport = (filters: CensusFilters, scope: CensusScope) =>
  useQuery({ queryKey: censusFigureKeys.report(filters, scope), queryFn: () => censusFigureService.getReport(filters, scope), select: (result) => result.data, placeholderData: keepPreviousData })

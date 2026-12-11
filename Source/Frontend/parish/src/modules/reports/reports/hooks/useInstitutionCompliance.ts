import { useCallback } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { fetchAllPages } from '@app/api/fetchAllPages'
import { institutionComplianceService } from '../services/institutionComplianceService'
import type { InstitutionComplianceQuery } from '../types/InstitutionCompliance.types'

/** Query keys of the Safe Environment Compliance report; the page key holds the whole query. */
export const institutionComplianceKeys = {
  page: (query: InstitutionComplianceQuery) => ['institution-compliance', query] as const,
  summary: ['institution-compliance', 'summary'] as const,
}

/**
 * The Safe Environment Compliance report (Institutions phase IN5): `list` is the page of the current query (the previous rows stay on screen while the next page loads, rule F-14)
 * and `loadAll` reads every page of the same filtered list (page size 100) for the export of the whole list.
 */
export const useInstitutionCompliance = (query: InstitutionComplianceQuery) => {
  const list = useQuery({ queryKey: institutionComplianceKeys.page(query), queryFn: () => institutionComplianceService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })
  const loadAll = useCallback(
    () => fetchAllPages(async (pageNumber, pageSize) => (await institutionComplianceService.list({ ...query, pageNumber, pageSize })).data),
    [query],
  )
  return { list, loadAll }
}

/** The totals of the whole scope, above the report. */
export const useInstitutionComplianceSummary = () =>
  useQuery({ queryKey: institutionComplianceKeys.summary, queryFn: () => institutionComplianceService.summary(), select: (result) => result.data })

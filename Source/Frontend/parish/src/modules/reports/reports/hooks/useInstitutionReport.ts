import { useCallback } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { fetchAllPages } from '@app/api/fetchAllPages'
import { institutionReportService } from '../services/institutionReportService'
import type { InstitutionReportQuery } from '../types/InstitutionReport.types'

/** Query keys of the Institution Report: one place; the page key holds the whole query. */
export const institutionReportKeys = {
  page: (query: InstitutionReportQuery) => ['reports', 'institutions', query] as const,
  options: ['reports', 'institution-options'] as const,
}

/**
 * The Institution Report (Institutions phase IN4): `list` is the page of the current query (the previous rows stay on screen while the next page loads, rule F-14) and `loadAll`
 * reads every page of the same filtered list (page size 100) for the export of the whole list.
 */
export const useInstitutionReport = (query: InstitutionReportQuery) => {
  const list = useQuery({ queryKey: institutionReportKeys.page(query), queryFn: () => institutionReportService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })
  const loadAll = useCallback(
    () => fetchAllPages(async (pageNumber, pageSize) => (await institutionReportService.list({ ...query, pageNumber, pageSize })).data),
    [query],
  )
  return { list, loadAll }
}

/** The Type and Located In Parish filter lists of the Institution Report. */
export const useInstitutionReportOptions = () =>
  useQuery({ queryKey: institutionReportKeys.options, queryFn: () => institutionReportService.options(), select: (result) => result.data })

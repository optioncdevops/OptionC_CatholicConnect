import { useCallback } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { fetchAllPages } from '@app/api/fetchAllPages'
import type { ApiResult, PageQuery, PagedResult } from '@app/api/unwrapEnvelope'
import { reportService } from '../services/reportService'
import type { InstituteMemberQuery, PastorTransferReportQuery } from '../types/Report.types'
import { INSTITUTE_OPTIONS_QUERY } from '../utils/reportUtils'

/** Query keys of the general reports: one place. Every list key carries the report name and the whole query. */
export const reportKeys = {
  all: ['reports'] as const,
  page: (report: string, query: unknown) => ['reports', report, query] as const,
  instituteOptions: ['reports', 'institute-options'] as const,
  parishOptions: ['reports', 'parish-options'] as const,
}

/**
 * One report list: `list` is the page of the current query (the previous rows stay on screen while the next page loads, rule F-14) and `loadAll` reads every page of the same list
 * (page size 100) with the current search, sort and filters, for the `exportAll` of the table. A list bigger than the export limit is refused with the text of `fetchAllPages`.
 */
function useReport<Q extends PageQuery, T>(report: string, query: Q, fetchPage: (query: Q) => Promise<ApiResult<PagedResult<T>>>) {
  const list = useQuery({ queryKey: reportKeys.page(report, query), queryFn: () => fetchPage(query), select: (result) => result.data, placeholderData: keepPreviousData })
  const loadAll = useCallback(
    () => fetchAllPages<T>(async (pageNumber, pageSize) => (await fetchPage({ ...query, pageNumber, pageSize })).data),
    [fetchPage, query],
  )
  return { list, loadAll }
}

export const useDirectoryParishes = (query: PageQuery) => useReport('directory-parishes', query, reportService.directoryParishes)
export const useDirectoryMissionParishes = (query: PageQuery) => useReport('directory-mission-parishes', query, reportService.directoryMissionParishes)
export const useDirectoryAssociations = (query: PageQuery) => useReport('directory-associations', query, reportService.directoryAssociations)
export const useDirectoryCommunities = (query: PageQuery) => useReport('directory-communities', query, reportService.directoryCommunities)

export const useInstituteReport = (query: PageQuery) => useReport('institutes', query, reportService.institutes)
export const useInstituteMemberReport = (query: InstituteMemberQuery) => useReport('institute-members', query, reportService.instituteMembers)
export const useInstitutionReport = (query: PageQuery) => useReport('institutions', query, reportService.institutions)

export const usePastorTransferReport = (query: PastorTransferReportQuery) => useReport('pastor-transfers', query, reportService.pastorTransfers)

/** The options of the Institute filter of the Members tab: the first page (100) of the institutes by name, a bounded list. */
export const useInstituteOptions = () =>
  useQuery({ queryKey: reportKeys.instituteOptions, queryFn: () => reportService.institutes(INSTITUTE_OPTIONS_QUERY), select: (result) => result.data.items })

/** The options of the Parish filter of the Pastor Transfer report: the diocese's main parishes. */
export const useReportParishOptions = () =>
  useQuery({ queryKey: reportKeys.parishOptions, queryFn: () => reportService.pastorTransferParishes(), select: (result) => result.data })

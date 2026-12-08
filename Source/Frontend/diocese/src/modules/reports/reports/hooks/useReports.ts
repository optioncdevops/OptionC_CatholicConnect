import { useCallback } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { fetchAllPages } from '@app/api/fetchAllPages'
import type { ApiResult, PageQuery, PagedResult } from '@app/api/unwrapEnvelope'
import { congregationReportService } from '../services/congregationReportService'
import { institutionReportService } from '../services/institutionReportService'
import { reportService } from '../services/reportService'
import type { CongregationAssignmentEndingQuery, CongregationAwayQuery, CongregationPlaceQuery, CongregationSummaryQuery } from '../types/CongregationReport.types'
import type { InstitutionReportQuery } from '../types/InstitutionReport.types'
import type { PastorTransferReportQuery } from '../types/Report.types'

/** Query keys of the general reports: one place. Every list key carries the report name and the whole query. */
export const reportKeys = {
  all: ['reports'] as const,
  page: (report: string, query: unknown) => ['reports', report, query] as const,
  parishOptions: ['reports', 'parish-options'] as const,
  institutionOptions: ['reports', 'institution-options'] as const,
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

export const usePastorTransferReport = (query: PastorTransferReportQuery) => useReport('pastor-transfers', query, reportService.pastorTransfers)

export const useCongregationSummaryReport = (query: CongregationSummaryQuery) => useReport('congregation-summary', query, congregationReportService.summary)
export const useCongregationAwayReport = (query: CongregationAwayQuery) => useReport('congregation-away', query, congregationReportService.awayMembers)
export const useCongregationAssignmentsEndingReport = (query: CongregationAssignmentEndingQuery) => useReport('congregation-assignments-ending', query, congregationReportService.assignmentsEnding)
export const useCongregationHouseReport = (query: CongregationPlaceQuery) => useReport('congregation-houses', query, congregationReportService.houses)
export const useCongregationWorkReport = (query: CongregationPlaceQuery) => useReport('congregation-works', query, congregationReportService.works)

/** The options of the Parish filter of the Pastor Transfer report: the diocese's main parishes. */
export const useReportParishOptions = () =>
  useQuery({ queryKey: reportKeys.parishOptions, queryFn: () => reportService.pastorTransferParishes(), select: (result) => result.data })

/** The Institution Report (Institutions phase IN4): the page and the whole filtered list for the export and the print. */
export const useInstitutionReport = (query: InstitutionReportQuery) => useReport('institutions', query, institutionReportService.list)

/** The Type and Located In Parish filter lists of the Institution Report. */
export const useInstitutionReportOptions = () =>
  useQuery({ queryKey: reportKeys.institutionOptions, queryFn: () => institutionReportService.options(), select: (result) => result.data })

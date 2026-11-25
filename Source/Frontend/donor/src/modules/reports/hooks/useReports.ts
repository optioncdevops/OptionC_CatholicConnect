import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { PageQuery } from '@app/api/unwrapEnvelope'
import { donationReportService, type DonationReportAction } from '../services/donationReportService'
import { donorReportService } from '../services/donorReportService'
import { failedDonationReportService } from '../services/failedDonationReportService'
import { groupReportService } from '../services/groupReportService'
import { reportPickerService } from '../services/reportPickerService'
import type { DonorReportFilter, DonorReportQuery, FailedReportFilter, GroupReportFilter, ReportSortQuery } from '../types/Report.types'

/** Query keys of the report module: one place; every key of a list holds its whole query (rule F-14). */
export const reportKeys = {
  all: ['reports'] as const,
  states: ['reports', 'states'] as const,
  events: ['reports', 'events'] as const,
  categories: ['reports', 'categories'] as const,
  formData: ['reports', 'form-data'] as const,
  donorBounds: ['reports', 'donor-bounds'] as const,
  groupPicker: ['reports', 'group-picker'] as const,
  donorList: (query: DonorReportQuery) => ['reports', 'donor-list', query] as const,
  topDonors: (query: DonorReportQuery) => ['reports', 'top-donors', query] as const,
  donation: (report: DonationReportAction, query: PageQuery & object) => ['reports', 'donation', report, query] as const,
  failed: (query: PageQuery & FailedReportFilter) => ['reports', 'failed', query] as const,
  groups: (query: PageQuery & GroupReportFilter) => ['reports', 'groups', query] as const,
}

/** The report lists Run Report reads again (not the pickers). */
const RUN_REPORT_LISTS: readonly unknown[] = ['donor-list', 'donation', 'failed', 'groups']

/**
 * Run Report always asks the server again: the cached rows of the report lists are marked stale, so the list reads them even when the
 * filters did not change (the same filters gave the same query key, so the click sent no request).
 */
export const useRerunReport = () => {
  const queryClient = useQueryClient()
  return () => { void queryClient.invalidateQueries({ predicate: (query) => query.queryKey[0] === reportKeys.all[0] && RUN_REPORT_LISTS.includes(query.queryKey[1]) }) }
}

//#region Pickers

export const useReportStates = () =>
  useQuery({ queryKey: reportKeys.states, queryFn: () => reportPickerService.states(), select: (result) => result.data })

export const useReportEvents = () =>
  useQuery({ queryKey: reportKeys.events, queryFn: () => reportPickerService.events(), select: (result) => result.data })

export const useReportCategories = () =>
  useQuery({ queryKey: reportKeys.categories, queryFn: () => reportPickerService.categories(), select: (result) => result.data })

export const useReportFormData = () =>
  useQuery({ queryKey: reportKeys.formData, queryFn: () => reportPickerService.formData(), select: (result) => result.data })

export const useGroupReportPicker = () =>
  useQuery({ queryKey: reportKeys.groupPicker, queryFn: () => groupReportService.groups(), select: (result) => result.data })

//#endregion

//#region Donor List and Top Donor List

export const useDonorReportBounds = () =>
  useQuery({ queryKey: reportKeys.donorBounds, queryFn: () => donorReportService.filters(), select: (result) => result.data })

export const useDonorReport = (query: DonorReportQuery) =>
  useQuery({ queryKey: reportKeys.donorList(query), queryFn: () => donorReportService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useExportDonorReport = () => useMutation({ mutationFn: (filter: DonorReportFilter & ReportSortQuery) => donorReportService.export(filter) })

export const useTopDonors = (query: DonorReportQuery) =>
  useQuery({ queryKey: reportKeys.topDonors(query), queryFn: () => donorReportService.topDonors(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useExportTopDonors = () => useMutation({ mutationFn: (query: ReportSortQuery) => donorReportService.exportTopDonors(query) })

//#endregion

//#region Donation reports

/** One page of a donation report; `enabled` false keeps it idle (no family group or donor chosen yet). */
export const useDonationReport = (report: DonationReportAction, query: PageQuery & object, enabled = true) =>
  useQuery({
    queryKey: reportKeys.donation(report, query),
    queryFn: () => donationReportService.list(report, query),
    select: (result) => result.data,
    placeholderData: keepPreviousData,
    enabled,
  })

export const useExportDonationReport = () =>
  useMutation({ mutationFn: ({ report, filter }: { report: DonationReportAction; filter: ReportSortQuery & object }) => donationReportService.export(report, filter) })

//#endregion

//#region Failed Donations and Donor Groups

export const useFailedDonationReport = (query: PageQuery & FailedReportFilter) =>
  useQuery({ queryKey: reportKeys.failed(query), queryFn: () => failedDonationReportService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useExportFailedDonationReport = () =>
  useMutation({ mutationFn: (filter: FailedReportFilter & ReportSortQuery) => failedDonationReportService.export(filter) })

export const useGroupReport = (query: PageQuery & GroupReportFilter) =>
  useQuery({ queryKey: reportKeys.groups(query), queryFn: () => groupReportService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useExportGroupReport = () => useMutation({ mutationFn: (filter: GroupReportFilter & ReportSortQuery) => groupReportService.export(filter) })

//#endregion

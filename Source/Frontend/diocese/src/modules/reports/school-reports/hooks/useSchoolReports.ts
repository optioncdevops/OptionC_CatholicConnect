import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { schoolReportService } from '../services/schoolReportService'
import type { LegacyExcelFile, ReportFileSource, ResolvedReportFilters, SchoolDaysApprovalInput, SchoolReportDefinition } from '../types/SchoolReport.types'
import { toReportCatalogue, toReportFilterOptions, toReportResult, toSchoolDaysPage, toSchoolFilterOptions, toStaffOptions } from '../utils/schoolReportUtils'

/** Query keys of the School Reports pages: one place, so every page reads the same cache. */
export const schoolReportKeys = {
  all: ['school-reports'] as const,
  catalogue: (categoryId: number) => ['school-reports', 'catalogue', categoryId] as const,
  filterOptions: () => ['school-reports', 'filter-options'] as const,
  schoolFilters: (schoolId: number) => ['school-reports', 'school-filters', schoolId] as const,
  staff: (schoolId: number) => ['school-reports', 'staff', schoolId] as const,
  result: (report: string, filters: ResolvedReportFilters | undefined, run: number) => ['school-reports', 'result', report, filters, run] as const,
  schoolDays: () => ['school-reports', 'school-days'] as const,
  adHocPage: (reportId: number, typeId: number) => ['school-reports', 'ad-hoc-page', reportId, typeId] as const,
  adHocResults: (typeId: number, query: Record<string, string> | undefined, run: number) => ['school-reports', 'ad-hoc-results', typeId, query, run] as const,
}

/** The catalogue of one category (`-1` every category): the reports the portal offers and the ad hoc reports the caller may see; a category change keeps the previous rows while loading. */
export const useReportCatalogue = (categoryId: number) =>
  useQuery({ queryKey: schoolReportKeys.catalogue(categoryId), queryFn: () => schoolReportService.catalogue(categoryId), select: (result) => toReportCatalogue(result.data), placeholderData: keepPreviousData })

/** The shared filter lists (schools, schools and groups, grade levels, years); asked for only by a report that shows a filter. */
export const useReportFilterOptions = (enabled: boolean) =>
  useQuery({ queryKey: schoolReportKeys.filterOptions(), queryFn: () => schoolReportService.filterOptions(), select: (result) => toReportFilterOptions(result.data), enabled })

/** The terms and grade levels of the chosen school; nothing is asked until a school is chosen. */
export const useSchoolFilterOptions = (schoolId: number | undefined, enabled: boolean) =>
  useQuery({ queryKey: schoolReportKeys.schoolFilters(schoolId ?? 0), queryFn: () => schoolReportService.schoolFilters(schoolId ?? 0), select: (result) => toSchoolFilterOptions(result.data), enabled: enabled && schoolId !== undefined })

/** The staff of the chosen school; nothing is asked until a school is chosen. */
export const useStaffOptions = (schoolId: number | undefined, enabled: boolean) =>
  useQuery({ queryKey: schoolReportKeys.staff(schoolId ?? 0), queryFn: () => schoolReportService.staffList(schoolId ?? 0), select: (result) => toStaffOptions(result.data), enabled: enabled && schoolId !== undefined })

/**
 * The tables, figures and charts of a report run: every data call of the report, with the filters of the run. Nothing is asked until the
 * report is run (`filters` undefined); `run` counts the runs, so running again with the same filters asks the legacy API again. The
 * legacy API cannot page: each call answers its whole list.
 */
export const useReportResult = (definition: SchoolReportDefinition, filters: ResolvedReportFilters | undefined, run: number) =>
  useQuery({
    queryKey: schoolReportKeys.result(definition.key, filters, run),
    queryFn: () => Promise.all(definition.sources.map((source) => schoolReportService.reportData(source.action, filters ? source.params(filters) : {}))),
    select: (results) => toReportResult(definition, results.map((result) => result.data)),
    enabled: filters !== undefined && definition.sources.length > 0,
    retry: false,
  })

/** The Excel file of a report; answers the `ApiResult` with the base64 file for the page's download and toast. */
export const useDownloadReport = () =>
  useMutation({
    mutationFn: ({ file, filters }: { file: ReportFileSource; filters: ResolvedReportFilters }): Promise<ApiResult<LegacyExcelFile | null>> => schoolReportService.reportFile(file.action, file.params(filters)),
  })

/** The School Days page: the schools and the approval statuses. */
export const useSchoolDays = () =>
  useQuery({ queryKey: schoolReportKeys.schoolDays(), queryFn: () => schoolReportService.schoolDays(), select: (result) => toSchoolDaysPage(result.data) })

/** Saves a school's approval; answers the `ApiResult` for the page's toast. */
export function useUpdateSchoolDaysApproval() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: SchoolDaysApprovalInput) => schoolReportService.updateSchoolDaysApproval(input),
    onSuccess: () => client.invalidateQueries({ queryKey: schoolReportKeys.schoolDays() }),
  })
}

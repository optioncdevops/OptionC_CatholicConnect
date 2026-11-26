import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { customReportService } from '../services/customReportService'
import type { CustomReportInput, CustomReportPreviewQuery, CustomReportQuery, CustomReportRunQuery, CustomReportType, CustomReportUpdateInput } from '../types/CustomReport.types'

/** Query keys of the custom reports; every key holds the whole query, so a page, a sort or a column change reads again. */
export const customReportKeys = {
  all: ['custom-reports'] as const,
  columns: (reportType: CustomReportType) => ['custom-reports', 'columns', reportType] as const,
  list: (query: CustomReportQuery) => ['custom-reports', 'list', query] as const,
  detail: (id: number) => ['custom-reports', 'detail', id] as const,
  preview: (query: CustomReportPreviewQuery) => ['custom-reports', 'preview', query] as const,
  run: (query: CustomReportRunQuery) => ['custom-reports', 'run', query] as const,
  print: (id: number) => ['custom-reports', 'print', id] as const,
}

/** The query of a preview or a run not asked yet (the query is disabled then, so it is never sent). */
const NO_PREVIEW: CustomReportPreviewQuery = { reportType: 1, columnIds: [], pageNumber: 1, pageSize: 10 }
const NO_RUN: CustomReportRunQuery = { id: 0, pageNumber: 1, pageSize: 10 }

/** The catalogue columns of a type; not read before the type is known. */
export const useCustomReportColumns = (reportType: CustomReportType | undefined) =>
  useQuery({ queryKey: customReportKeys.columns(reportType ?? 1), queryFn: () => customReportService.columns(reportType ?? 1), select: (result) => result.data, enabled: reportType !== undefined })

/** One page of the list; the previous rows stay on screen while the next page loads. */
export const useCustomReports = (query: CustomReportQuery) =>
  useQuery({ queryKey: customReportKeys.list(query), queryFn: () => customReportService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** A saved report with its columns, read from the API every time a page opens it. */
export const useCustomReport = (id: number | undefined) =>
  useQuery({ queryKey: customReportKeys.detail(id ?? 0), queryFn: () => customReportService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** One page of the preview of the builder; not read before Refresh Data. */
export const useCustomReportPreview = (query: CustomReportPreviewQuery | undefined) =>
  useQuery({ queryKey: customReportKeys.preview(query ?? NO_PREVIEW), queryFn: () => customReportService.preview(query ?? NO_PREVIEW), select: (result) => result.data, enabled: query !== undefined, placeholderData: keepPreviousData })

/** One page of a saved report; not read without a report. */
export const useCustomReportRun = (query: CustomReportRunQuery | undefined) =>
  useQuery({ queryKey: customReportKeys.run(query ?? NO_RUN), queryFn: () => customReportService.run(query ?? NO_RUN), select: (result) => result.data, enabled: query !== undefined, placeholderData: keepPreviousData })

/** The print of a saved report (every row, at most 2,000, with the letterhead); a refusal (too many rows) is the query's error. */
export const useCustomReportPrint = (id: number | undefined) =>
  useQuery({ queryKey: customReportKeys.print(id ?? 0), queryFn: () => customReportService.print(id ?? 0), select: (result) => result.data, enabled: id !== undefined, retry: false, gcTime: 0 })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists refetch. */
export function useCreateCustomReport() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: CustomReportInput): Promise<ApiResult<number>> => customReportService.create(input),
    onSuccess: () => client.invalidateQueries({ queryKey: customReportKeys.all }),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useUpdateCustomReport() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: CustomReportUpdateInput): Promise<ApiResult<null>> => customReportService.update(input),
    onSuccess: () => client.invalidateQueries({ queryKey: customReportKeys.all }),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the lists refetch also after a refusal (the report may be gone already). */
export function useDeleteCustomReport() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => customReportService.remove(id),
    onSettled: () => client.invalidateQueries({ queryKey: customReportKeys.all }),
  })
}

/** The Excel file of a saved report (at most 20,000 rows); the page saves it under the report's name. */
export const useExportCustomReport = () => useMutation({ mutationFn: (id: number): Promise<Blob> => customReportService.export(id) })

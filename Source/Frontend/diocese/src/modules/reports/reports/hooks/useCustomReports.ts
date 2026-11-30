import { useCallback } from 'react'
import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { fetchAllPages } from '@app/api/fetchAllPages'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { customReportService } from '../services/customReportService'
import type { CustomReportInput, CustomReportRunQuery } from '../types/CustomReport.types'

/** Query keys of the custom reports: one place, so a mutation invalidates exactly what it changed. */
export const customReportKeys = {
  all: ['custom-reports'] as const,
  list: (query: PageQuery) => ['custom-reports', 'list', query] as const,
  detail: (id: number) => ['custom-reports', 'detail', id] as const,
  columns: (typeId: number) => ['custom-reports', 'columns', typeId] as const,
  run: (query: CustomReportRunQuery) => ['custom-reports', 'run', query] as const,
}

export const useCustomReportList = (query: PageQuery) =>
  useQuery({ queryKey: customReportKeys.list(query), queryFn: () => customReportService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useCustomReport = (id: number | undefined) =>
  useQuery({ queryKey: customReportKeys.detail(id ?? 0), queryFn: () => customReportService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

/** The grouped column catalogue of a report type, read when a type is chosen (a bounded list, returned whole). */
export const useCustomReportColumns = (typeId: number | undefined) =>
  useQuery({ queryKey: customReportKeys.columns(typeId ?? 0), queryFn: () => customReportService.columns(typeId ?? 0), select: (result) => result.data, enabled: Boolean(typeId) })

/**
 * One page of a run (a saved report or the builder preview): `run` is the page of the current query (the previous rows stay on screen while the next page loads, rule F-14), and it
 * waits while the query is `undefined` (no preview asked for yet). `loadAll` reads every page of the same run (page size 100) for the export of the whole report.
 */
export function useCustomReportRun(query: CustomReportRunQuery | undefined) {
  const run = useQuery({
    queryKey: customReportKeys.run(query ?? { pageNumber: 0, pageSize: 0 }),
    queryFn: () => customReportService.run(query ?? { pageNumber: 1, pageSize: 1 }),
    select: (result) => result.data,
    placeholderData: keepPreviousData,
    enabled: query !== undefined,
  })
  const loadAll = useCallback(
    () => fetchAllPages(async (pageNumber, pageSize) => {
      const page = (await customReportService.run({ ...(query ?? { pageNumber, pageSize }), pageNumber, pageSize })).data
      return { items: page.rows, totalCount: page.totalCount }
    }),
    [query],
  )
  return { run, loadAll }
}

/** An add or update answers with the `ApiResult` (and, for an add, the new id) for the page's toast. */
export function useSaveCustomReport(id?: number) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: CustomReportInput): Promise<ApiResult<number | null>> => (id ? customReportService.update(id, input) : customReportService.create(input)),
    onSuccess: () => client.invalidateQueries({ queryKey: customReportKeys.all }),
  })
}

export function useDeleteCustomReport() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => customReportService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: customReportKeys.all }),
  })
}

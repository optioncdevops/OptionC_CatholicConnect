import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { fetchAllPages } from '@app/api/fetchAllPages'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { liturgyReadingService } from '../services/liturgyReadingService'
import type { LiturgyImportCommitResult, LiturgyImportResult, LiturgyReadingInput, LiturgyReadingQuery, LiturgyReadingSummary } from '../types/LiturgyReading.types'

/** Query keys of the liturgy module: one place, so a mutation invalidates exactly what it changed. */
export const liturgyKeys = {
  all: ['liturgy-readings'] as const,
  list: (query: LiturgyReadingQuery) => ['liturgy-readings', 'list', query] as const,
  calendar: (from: string, to: string) => ['liturgy-readings', 'calendar', from, to] as const,
  detail: (id: number) => ['liturgy-readings', 'detail', id] as const,
}

/** The grid page; the previous rows stay while the next page, sort or search loads. */
export const useLiturgyReadingList = (query: LiturgyReadingQuery) =>
  useQuery({ queryKey: liturgyKeys.list(query), queryFn: () => liturgyReadingService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The readings of the visible date range of the month grid, keyed by the range. */
export const useLiturgyCalendar = (from: string, to: string) =>
  useQuery({ queryKey: liturgyKeys.calendar(from, to), queryFn: () => liturgyReadingService.calendar(from, to), select: (result) => result.data, placeholderData: keepPreviousData })

/** One reading in full (the popup and the edit form); it is fetched only for a chosen id. */
export const useLiturgyReading = (id: number | undefined) =>
  useQuery({ queryKey: liturgyKeys.detail(id ?? 0), queryFn: () => liturgyReadingService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id), retry: false })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the calendar, the grid and the details refetch. */
export function useCreateLiturgyReading() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: LiturgyReadingInput): Promise<ApiResult<number>> => liturgyReadingService.create(input),
    onSuccess: () => client.invalidateQueries({ queryKey: liturgyKeys.all }),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the calendar, the grid and the details refetch. */
export function useUpdateLiturgyReading(id: number | undefined) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: LiturgyReadingInput): Promise<ApiResult<null>> => liturgyReadingService.update(id ?? 0, input),
    onSuccess: () => client.invalidateQueries({ queryKey: liturgyKeys.all }),
  })
}

export function useDeleteLiturgyReading() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => liturgyReadingService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: liturgyKeys.all }),
  })
}

/** Downloads the import template; the page saves the returned file. */
export const useDownloadLiturgyTemplate = () =>
  useMutation({ mutationFn: (): Promise<Blob> => liturgyReadingService.template() })

/** Checks the chosen workbook on the server; nothing is saved. */
export const useValidateLiturgyImport = () =>
  useMutation({ mutationFn: (file: File): Promise<ApiResult<LiturgyImportResult>> => liturgyReadingService.importValidate(file) })

/** Saves the workbook (all rows or none); the calendar, the grid and the details refetch. */
export function useCommitLiturgyImport() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (file: File): Promise<ApiResult<LiturgyImportCommitResult>> => liturgyReadingService.importCommit(file),
    onSuccess: () => client.invalidateQueries({ queryKey: liturgyKeys.all }),
  })
}

/** Every reading that matches the current search, sort and date range, for the export of the whole filtered grid (all pages, 100 rows at a time). */
export const loadAllLiturgyReadings = (query: LiturgyReadingQuery): Promise<LiturgyReadingSummary[]> =>
  fetchAllPages(async (pageNumber, pageSize) => (await liturgyReadingService.list({ ...query, pageNumber, pageSize })).data)

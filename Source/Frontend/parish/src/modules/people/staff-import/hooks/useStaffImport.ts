import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { staffImportService } from '../services/staffImportService'
import type { ImportRowQuery, StaffImportCommit, StaffImportSummary } from '../types/StaffImport.types'

/** Query keys of the staff import. */
export const staffImportKeys = {
  all: ['staff-import'] as const,
  summary: () => ['staff-import', 'summary'] as const,
  rows: (query: ImportRowQuery) => ['staff-import', 'rows', query] as const,
}

/** The pending upload of the parish (null when nothing is pending). */
export const useStaffImportSummary = () =>
  useQuery({ queryKey: staffImportKeys.summary(), queryFn: staffImportService.summary, select: (result) => result.data })

/** One page of the pending rows; only while an upload is pending; the previous page stays while the next one loads. */
export const useStaffImportRows = (query: ImportRowQuery, enabled: boolean) =>
  useQuery({ queryKey: staffImportKeys.rows(query), queryFn: () => staffImportService.rows(query), select: (result) => result.data, enabled, placeholderData: keepPreviousData })

/** Fetches the template; the page saves it. */
export const useStaffTemplate = () => useMutation({ mutationFn: staffImportService.template })

/** An upload answers with the `ApiResult` for the toast; the summary and the rows refetch. */
export function useUploadStaffFile() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (file: File): Promise<ApiResult<StaffImportSummary>> => staffImportService.upload(file),
    onSuccess: () => { void client.invalidateQueries({ queryKey: staffImportKeys.all }) },
  })
}

/** A confirm answers with the counts; the import and the staff lists refetch. */
export function useConfirmStaffImport() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (batchId: number): Promise<ApiResult<StaffImportCommit>> => staffImportService.confirm(batchId),
    onSettled: () => {
      void client.invalidateQueries({ queryKey: staffImportKeys.all })
      void client.invalidateQueries({ queryKey: ['staff'] })
    },
  })
}

/** A discard answers with the `ApiResult` for the toast; the import refetches. */
export function useDiscardStaffImport() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (): Promise<ApiResult<null>> => staffImportService.discard(),
    onSettled: () => { void client.invalidateQueries({ queryKey: staffImportKeys.all }) },
  })
}

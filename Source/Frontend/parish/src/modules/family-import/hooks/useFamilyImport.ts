import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { familyImportService } from '../services/familyImportService'
import type { FamilyImportCommit, FamilyImportSummary, ImportRowQuery } from '../types/FamilyImport.types'

/** Query keys of the families and members import. */
export const familyImportKeys = {
  all: ['family-import'] as const,
  summary: () => ['family-import', 'summary'] as const,
  families: (query: ImportRowQuery) => ['family-import', 'families', query] as const,
  members: (query: ImportRowQuery) => ['family-import', 'members', query] as const,
}

/** The pending upload of the parish (null when nothing is pending). */
export const useFamilyImportSummary = () =>
  useQuery({ queryKey: familyImportKeys.summary(), queryFn: familyImportService.summary, select: (result) => result.data })

/** One page of the pending family rows; only while its grid is shown; the previous page stays while the next one loads. */
export const useFamilyImportRows = (query: ImportRowQuery, enabled: boolean) =>
  useQuery({ queryKey: familyImportKeys.families(query), queryFn: () => familyImportService.familyRows(query), select: (result) => result.data, enabled, placeholderData: keepPreviousData })

/** One page of the pending member rows; only while its grid is shown. */
export const useMemberImportRows = (query: ImportRowQuery, enabled: boolean) =>
  useQuery({ queryKey: familyImportKeys.members(query), queryFn: () => familyImportService.memberRows(query), select: (result) => result.data, enabled, placeholderData: keepPreviousData })

/** Fetches the template; the page saves it. */
export const useFamilyTemplate = () => useMutation({ mutationFn: familyImportService.template })

/** An upload answers with the `ApiResult` for the toast; the summary and the rows refetch. */
export function useUploadFamilyFile() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (file: File): Promise<ApiResult<FamilyImportSummary>> => familyImportService.upload(file),
    onSuccess: () => { void client.invalidateQueries({ queryKey: familyImportKeys.all }) },
  })
}

/** A confirm answers with the counts; the import, the family and the member lists refetch. */
export function useConfirmFamilyImport() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (batchId: number): Promise<ApiResult<FamilyImportCommit>> => familyImportService.confirm(batchId),
    onSettled: () => {
      void client.invalidateQueries({ queryKey: familyImportKeys.all })
      void client.invalidateQueries({ queryKey: ['families'] })
      void client.invalidateQueries({ queryKey: ['members'] })
    },
  })
}

/** A discard answers with the `ApiResult` for the toast; the import refetches. */
export function useDiscardFamilyImport() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (): Promise<ApiResult<null>> => familyImportService.discard(),
    onSettled: () => { void client.invalidateQueries({ queryKey: familyImportKeys.all }) },
  })
}

import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { sacramentImportService } from '../services/sacramentImportService'
import type { ImportRowQuery, SacramentImportCommit, SacramentImportRegister, SacramentImportSummary, SacramentRegister } from '../types/SacramentImport.types'

/** Query keys of the register imports, one family per register. */
export const sacramentImportKeys = {
  all: (register: SacramentRegister) => ['sacrament-import', register] as const,
  summary: (register: SacramentRegister) => ['sacrament-import', register, 'summary'] as const,
  rows: (register: SacramentRegister, query: ImportRowQuery) => ['sacrament-import', register, 'rows', query] as const,
}

/** The query key family of the register list a confirm refreshes (the keys of the register modules start with these names). */
const REGISTER_LIST_KEYS: Readonly<Record<SacramentRegister, string>> = Object.freeze({ baptism: 'baptisms', eucharist: 'eucharists', confirmation: 'confirmations', matrimony: 'matrimonies' })

/** The pending upload of the register (null when nothing is pending). */
export const useSacramentImportSummary = (register: SacramentImportRegister) =>
  useQuery({ queryKey: sacramentImportKeys.summary(register.key), queryFn: () => sacramentImportService.summary(register), select: (result) => result.data })

/** One page of the pending rows; only while an upload is pending; the previous page stays while the next one loads. */
export const useSacramentImportRows = (register: SacramentImportRegister, query: ImportRowQuery, enabled: boolean) =>
  useQuery({ queryKey: sacramentImportKeys.rows(register.key, query), queryFn: () => sacramentImportService.rows(register, query), select: (result) => result.data, enabled, placeholderData: keepPreviousData })

/** Fetches the template; the page saves it. */
export const useSacramentTemplate = (register: SacramentImportRegister) => useMutation({ mutationFn: () => sacramentImportService.template(register) })

/** An upload answers with the `ApiResult` for the toast; the summary and the rows refetch. */
export function useUploadSacramentFile(register: SacramentImportRegister) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (file: File): Promise<ApiResult<SacramentImportSummary>> => sacramentImportService.upload(register, file),
    onSuccess: () => { void client.invalidateQueries({ queryKey: sacramentImportKeys.all(register.key) }) },
  })
}

/** A confirm answers with the counts; the import and the register list refetch. */
export function useConfirmSacramentImport(register: SacramentImportRegister) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (batchId: number): Promise<ApiResult<SacramentImportCommit>> => sacramentImportService.confirm(register, batchId),
    onSettled: () => {
      void client.invalidateQueries({ queryKey: sacramentImportKeys.all(register.key) })
      void client.invalidateQueries({ queryKey: [REGISTER_LIST_KEYS[register.key]] })
    },
  })
}

/** A discard answers with the `ApiResult` for the toast; the import refetches. */
export function useDiscardSacramentImport(register: SacramentImportRegister) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (): Promise<ApiResult<null>> => sacramentImportService.discard(register),
    onSettled: () => { void client.invalidateQueries({ queryKey: sacramentImportKeys.all(register.key) }) },
  })
}

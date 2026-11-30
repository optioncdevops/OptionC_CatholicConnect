import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { vicariateService } from '../services/vicariateService'
import type { VicariateImportCommitResult, VicariateImportResult, VicariateInput, VicariateParishInput, VicariateParishQuery } from '../types/Vicariate.types'

/** Query keys of the vicariate module: one place, so a mutation invalidates exactly what it changed. */
export const vicariateKeys = {
  all: ['vicariates'] as const,
  list: (query: PageQuery) => ['vicariates', 'list', query] as const,
  detail: (id: number) => ['vicariates', 'detail', id] as const,
  options: ['vicariates', 'options'] as const,
  parishes: (query: VicariateParishQuery) => ['vicariates', 'parishes', query] as const,
  parishOptions: (id: number) => ['vicariates', 'parishOptions', id] as const,
}

export const useVicariateList = (query: PageQuery) =>
  useQuery({ queryKey: vicariateKeys.list(query), queryFn: () => vicariateService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useVicariate = (id: number | undefined) =>
  useQuery({ queryKey: vicariateKeys.detail(id ?? 0), queryFn: () => vicariateService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

export const useVicariateOptions = () => useQuery({ queryKey: vicariateKeys.options, queryFn: () => vicariateService.options(), select: (result) => result.data })

/** The parishes of one vicariate (paged on the server); `enabled` is false when the user may not read parishes. */
export const useVicariateParishes = (query: VicariateParishQuery, enabled: boolean) =>
  useQuery({ queryKey: vicariateKeys.parishes(query), queryFn: () => vicariateService.parishes(query), select: (result) => result.data, placeholderData: keepPreviousData, enabled })

/** The parishes that can be added to one vicariate; `enabled` is false while the dialog is closed. */
export const useVicariateParishOptions = (id: number, enabled: boolean) =>
  useQuery({ queryKey: vicariateKeys.parishOptions(id), queryFn: () => vicariateService.parishOptions(id), select: (result) => result.data, enabled })

/** Moves parishes into a vicariate; the parish grid and the picker refetch. */
export function useAddParishesToVicariate() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: VicariateParishInput): Promise<ApiResult<null>> => vicariateService.addParishes(input),
    onSuccess: () => client.invalidateQueries({ queryKey: vicariateKeys.all }),
  })
}

/** An add or update answers with the `ApiResult` (and, for an add, the new id) for the page's toast. */
export function useSaveVicariate(id?: number) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: VicariateInput): Promise<ApiResult<number | null>> => (id ? vicariateService.update(id, input) : vicariateService.create(input)),
    onSuccess: () => client.invalidateQueries({ queryKey: vicariateKeys.all }),
  })
}

export function useDeleteVicariate() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => vicariateService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: vicariateKeys.all }),
  })
}

/** Downloads the import template; the page saves the returned file. */
export const useDownloadVicariateTemplate = () =>
  useMutation({ mutationFn: (): Promise<Blob> => vicariateService.importTemplate() })

/** Checks the workbook on the server without saving anything. */
export const useValidateVicariateImport = () =>
  useMutation({ mutationFn: (file: File): Promise<ApiResult<VicariateImportResult>> => vicariateService.importValidate(file) })

/** Saves the workbook (all rows or none); the vicariate lists refetch. */
export function useCommitVicariateImport() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (file: File): Promise<ApiResult<VicariateImportCommitResult>> => vicariateService.importCommit(file),
    onSuccess: () => client.invalidateQueries({ queryKey: vicariateKeys.all }),
  })
}
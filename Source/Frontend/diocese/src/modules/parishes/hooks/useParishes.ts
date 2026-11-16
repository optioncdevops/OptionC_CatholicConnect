import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { parishService } from '../services/parishService'
import type { ParishImportCommitResult, ParishImportResult, ParishInput, ParishQuery } from '../types/Parish.types'

/** Query keys of the parish module: one place, so a mutation invalidates exactly what it changed. */
export const parishKeys = {
  all: ['parishes'] as const,
  list: (query: ParishQuery) => ['parishes', 'list', query] as const,
  detail: (id: number) => ['parishes', 'detail', id] as const,
  options: ['parishes', 'options'] as const,
}

/** The query key prefixes of the modules that show parishes: a save also refreshes the mission parishes (their list and form show the parish name) and the parish grid of the vicariate form. */
const DEPENDENT_KEY_ROOTS = [['missionParishes'], ['vicariates', 'parishes']] as const

export const useParishList = (query: ParishQuery) =>
  useQuery({ queryKey: parishKeys.list(query), queryFn: () => parishService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useParish = (id: number | undefined) =>
  useQuery({ queryKey: parishKeys.detail(id ?? 0), queryFn: () => parishService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

export const useParishOptions = () => useQuery({ queryKey: parishKeys.options, queryFn: () => parishService.options(), select: (result) => result.data })

/** An add or update answers with the `ApiResult` (and, for an add, the new id) for the page's toast. */
export function useSaveParish(id?: number) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: ParishInput): Promise<ApiResult<number | null>> => (id ? parishService.update(id, input) : parishService.create(input)),
    onSuccess: async () => {
      await Promise.all([client.invalidateQueries({ queryKey: parishKeys.all }), ...DEPENDENT_KEY_ROOTS.map((root) => client.invalidateQueries({ queryKey: [...root] }))])
    },
  })
}

export function useDeleteParish() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => parishService.remove(id),
    onSuccess: async () => {
      await Promise.all([client.invalidateQueries({ queryKey: parishKeys.all }), ...DEPENDENT_KEY_ROOTS.map((root) => client.invalidateQueries({ queryKey: [...root] }))])
    },
  })
}

/** Downloads the import template; the page saves the returned file. */
export const useDownloadParishTemplate = () =>
  useMutation({ mutationFn: (): Promise<Blob> => parishService.importTemplate() })

/** Checks the workbook on the server without saving anything. */
export const useValidateParishImport = () =>
  useMutation({ mutationFn: (file: File): Promise<ApiResult<ParishImportResult>> => parishService.importValidate(file) })

/** Saves the workbook (all rows or none); the parish lists and the modules that show parishes refetch. */
export function useCommitParishImport() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (file: File): Promise<ApiResult<ParishImportCommitResult>> => parishService.importCommit(file),
    onSuccess: async () => {
      await Promise.all([client.invalidateQueries({ queryKey: parishKeys.all }), ...DEPENDENT_KEY_ROOTS.map((root) => client.invalidateQueries({ queryKey: [...root] }))])
    },
  })
}

import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { institutionService } from '../services/institutionService'
import type { InstitutionInput, InstitutionQuery } from '../types/Institution.types'

/** Query keys of the institution module: one place, so a mutation invalidates exactly what it changed. */
export const institutionKeys = {
  all: ['institutions'] as const,
  list: (query: InstitutionQuery) => ['institutions', 'list', query] as const,
  detail: (id: number) => ['institutions', 'detail', id] as const,
  options: ['institutions', 'options'] as const,
  similar: (name: string, id: number | undefined, presenceId: number | undefined) => ['institutions', 'similar', name, id ?? 0, presenceId ?? 0] as const,
  administrators: (id: number) => ['institutions', 'administrators', id] as const,
  parishes: (id: number) => ['institutions', 'parishes', id] as const,
}

export const useInstitutionList = (query: InstitutionQuery) =>
  useQuery({ queryKey: institutionKeys.list(query), queryFn: () => institutionService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One institution; nothing is read without an id. */
export const useInstitution = (id: number | undefined) =>
  useQuery({ queryKey: institutionKeys.detail(id ?? 0), queryFn: () => institutionService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

/** The types, parishes (with their diocese), job role categories, document types and owners (the congregation's active presences) of the forms and filters. */
export const useInstitutionOptions = () =>
  useQuery({ queryKey: institutionKeys.options, queryFn: () => institutionService.options(), select: (result) => result.data })

/** The live institutions of the chosen presence's diocese with the same or a similar name; asked only for a name of `minLength` characters or more and a chosen presence (the name is debounced by the page). */
export const useSimilarInstitutions = (name: string, id: number | undefined, presenceId: number | undefined, minLength: number) =>
  useQuery({ queryKey: institutionKeys.similar(name, id, presenceId), queryFn: () => institutionService.similar(name, id, presenceId), select: (result) => result.data ?? [], enabled: name.trim().length >= minLength && presenceId !== undefined, placeholderData: keepPreviousData })

export const useInstitutionAdministrators = (id: number) =>
  useQuery({ queryKey: institutionKeys.administrators(id), queryFn: () => institutionService.administrators(id), select: (result) => result.data ?? [] })

export const useSupportingParishes = (id: number) =>
  useQuery({ queryKey: institutionKeys.parishes(id), queryFn: () => institutionService.supportingParishes(id), select: (result) => result.data ?? [] })

/** Adds (`id` undefined, owner fields and first Admin) or updates an institution (owner fields only; the API ignores the Admin fields); the answer carries the API message. */
export function useSaveInstitution(id: number | undefined) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: InstitutionInput): Promise<ApiResult<number | null>> =>
      id === undefined ? institutionService.create(input) : institutionService.update(id, input),
    onSuccess: () => client.invalidateQueries({ queryKey: institutionKeys.all }),
  })
}

export function useCloseInstitution() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, closedOn, closedReason }: { id: number; closedOn: string; closedReason: string | null }) => institutionService.close(id, closedOn, closedReason),
    onSuccess: () => client.invalidateQueries({ queryKey: institutionKeys.all }),
  })
}

export function useReopenInstitution() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => institutionService.reopen(id),
    onSuccess: () => client.invalidateQueries({ queryKey: institutionKeys.all }),
  })
}

export function useDeleteInstitution() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => institutionService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: institutionKeys.all }),
  })
}

export function useAddSupportingParish(institutionId: number) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ parishId, startedOn, notes }: { parishId: number; startedOn: string; notes: string | null }) => institutionService.addSupportingParish(institutionId, parishId, startedOn, notes),
    onSuccess: () => client.invalidateQueries({ queryKey: institutionKeys.all }),
  })
}

export function useEndSupportingParish() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, endedOn }: { id: number; endedOn: string }) => institutionService.endSupportingParish(id, endedOn),
    onSuccess: () => client.invalidateQueries({ queryKey: institutionKeys.all }),
  })
}

export function useDeleteSupportingParish() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => institutionService.removeSupportingParish(id),
    onSuccess: () => client.invalidateQueries({ queryKey: institutionKeys.all }),
  })
}

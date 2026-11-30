import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { associationProcessService, ministryOverviewService, ministryService } from '../services/ministryService'
import type { AssociationProcessInput, MinistryInput, MinistryOverviewQuery } from '../types/Ministry.types'
import type { MinistryKindConfig } from '../utils/ministryUtils'

/** Query keys of the ministry module: one place, so a mutation invalidates exactly what it changed. Every key starts with the kind, so the four bodies never share a cache entry. */
export const ministryKeys = {
  all: (kind: MinistryKindConfig) => ['ministries', kind.key] as const,
  list: (kind: MinistryKindConfig, query: PageQuery) => ['ministries', kind.key, 'list', query] as const,
  detail: (kind: MinistryKindConfig, id: number) => ['ministries', kind.key, 'detail', id] as const,
  options: (kind: MinistryKindConfig, search: string) => ['ministries', kind.key, 'options', search] as const,
  processes: (associationId: number) => ['ministries', 'association', 'processes', associationId] as const,
}

export const useMinistryList = (kind: MinistryKindConfig, query: PageQuery) =>
  useQuery({ queryKey: ministryKeys.list(kind, query), queryFn: () => ministryService.list(kind, query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useMinistry = (kind: MinistryKindConfig, id: number | undefined) =>
  useQuery({ queryKey: ministryKeys.detail(kind, id ?? 0), queryFn: () => ministryService.get(kind, id ?? 0), select: (result) => result.data, enabled: Boolean(id) })

/** The roles and the people matching `search` for the member dialog (the previous list stays while a new search loads, rule F-14). */
export const useMinistryOptions = (kind: MinistryKindConfig, search: string) =>
  useQuery({ queryKey: ministryKeys.options(kind, search), queryFn: () => ministryService.options(kind, search), select: (result) => result.data, placeholderData: keepPreviousData })

/** An add or update answers with the `ApiResult` (and, for an add, the new id) for the page's toast. */
export function useSaveMinistry(kind: MinistryKindConfig, id?: number) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: MinistryInput): Promise<ApiResult<number | null>> => (id ? ministryService.update(kind, id, input) : ministryService.create(kind, input)),
    onSuccess: () => client.invalidateQueries({ queryKey: ministryKeys.all(kind) }),
  })
}

export function useDeleteMinistry(kind: MinistryKindConfig) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number) => ministryService.remove(kind, id),
    onSuccess: () => client.invalidateQueries({ queryKey: ministryKeys.all(kind) }),
  })
}

export const useAssociationProcesses = (associationId: number | undefined) =>
  useQuery({ queryKey: ministryKeys.processes(associationId ?? 0), queryFn: () => associationProcessService.list(associationId ?? 0), select: (result) => result.data, enabled: Boolean(associationId) })

/** Add or edit a process of an association (`id` set = edit). */
export function useSaveAssociationProcess(associationId: number) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, input }: { id?: number; input: AssociationProcessInput }): Promise<ApiResult<number | null>> =>
      (id ? associationProcessService.update(associationId, id, input) : associationProcessService.create(associationId, input)),
    onSuccess: () => client.invalidateQueries({ queryKey: ministryKeys.processes(associationId) }),
  })
}

/** Switch a process on or off, or delete it. */
export function useChangeAssociationProcess(associationId: number) {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, action }: { id: number; action: 'activate' | 'deactivate' | 'remove' }): Promise<ApiResult<null>> => associationProcessService[action](associationId, id),
    onSuccess: () => client.invalidateQueries({ queryKey: ministryKeys.processes(associationId) }),
  })
}

/** One page of every body of the diocese for the "Ministries" page (the previous page stays while the next loads, rule F-14). */
export const useMinistryOverview = (query: MinistryOverviewQuery) =>
  useQuery({ queryKey: ['ministries', 'overview', query] as const, queryFn: () => ministryOverviewService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

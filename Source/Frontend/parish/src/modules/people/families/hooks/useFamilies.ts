import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { familyService } from '../services/familyService'
import { familyTransferService } from '../services/familyTransferService'
import type { FamilyBulkUpdateInput, FamilyInput, FamilyQuery, FamilyTransferInput, FamilyUpdateInput } from '../types/Family.types'

/** Query keys of the Families module: one place, so a mutation invalidates the lists, the rows and the histories. The list key holds the whole query. */
export const familyKeys = {
  all: ['families'] as const,
  list: (query: FamilyQuery) => ['families', 'list', query] as const,
  detail: (id: number) => ['families', 'detail', id] as const,
  options: ['families', 'options'] as const,
  transferTargets: ['families', 'transfer-targets'] as const,
  history: (familyId: number) => ['families', 'history', familyId] as const,
}

const FIVE_MINUTES_MS = 5 * 60_000

/** One page of the grid; the previous rows stay on screen while the next page loads. */
export const useFamilyList = (query: FamilyQuery) =>
  useQuery({ queryKey: familyKeys.list(query), queryFn: () => familyService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The family of the edit form with its members, read from the API every time the form opens (never from a cache, so the form always shows what is stored). */
export const useFamily = (id: number | undefined) =>
  useQuery({ queryKey: familyKeys.detail(id ?? 0), queryFn: () => familyService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The lists of the family form and the Add Member dialog: read when a form opens and kept. */
export const useFamilyOptions = () =>
  useQuery({ queryKey: familyKeys.options, queryFn: () => familyService.options(), select: (result) => result.data, staleTime: FIVE_MINUTES_MS })

/** The parishes of the diocese a family can move to (the dialog lists the main parishes): read when the Transfer Family dialog opens and kept. */
export const useTransferTargets = (enabled: boolean) =>
  useQuery({ queryKey: familyKeys.transferTargets, queryFn: () => familyTransferService.targets(), select: (result) => result.data, enabled, staleTime: FIVE_MINUTES_MS })

/** The transfers of a family, latest first (the Family History page). */
export const useFamilyHistory = (familyId: number | undefined) =>
  useQuery({ queryKey: familyKeys.history(familyId ?? 0), queryFn: () => familyTransferService.history(familyId ?? 0), select: (result) => result.data, enabled: familyId !== undefined })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists refetch. */
export function useCreateFamily() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: FamilyInput): Promise<ApiResult<number>> => familyService.create(input),
    onSuccess: () => client.invalidateQueries({ queryKey: familyKeys.all }),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useUpdateFamily() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: FamilyUpdateInput): Promise<ApiResult<null>> => familyService.update(input),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: familyKeys.all })
      void client.invalidateQueries({ queryKey: ['members'] })
    },
  })
}

/** A bulk update answers with the `ApiResult` (and the number of families changed) for the page's toast; the lists refetch. */
export function useBulkUpdateFamilies() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: FamilyBulkUpdateInput): Promise<ApiResult<number>> => familyService.bulkUpdate(input),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: familyKeys.all })
      void client.invalidateQueries({ queryKey: ['members'] })
    },
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useDeleteFamily() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => familyService.remove(id),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: familyKeys.all })
      void client.invalidateQueries({ queryKey: ['members'] })
      void client.invalidateQueries({ queryKey: ['archived-members'] })
    },
  })
}

/** A transfer answers with the `ApiResult` for the page's toast; the lists and the histories refetch (the family left the parish). */
export function useTransferFamily() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: FamilyTransferInput): Promise<ApiResult<null>> => familyTransferService.transfer(input),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: familyKeys.all })
      void client.invalidateQueries({ queryKey: ['members'] })
      void client.invalidateQueries({ queryKey: ['archived-members'] })
    },
  })
}

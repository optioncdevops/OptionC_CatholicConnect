import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult, PageQuery } from '@app/api/unwrapEnvelope'
import { familyHeadService } from '../services/familyHeadService'
import { familyService } from '../services/familyService'
import { familyFormationHistoryService } from '../services/familyFormationHistoryService'
import { familyTransferService } from '../services/familyTransferService'
import { familyTransferKeys } from './useFamilyTransfers'
import type { FamilyBulkUpdateInput, FamilyHeadChangeInput, FamilyHeadIssueQuery, FamilyInput, FamilyQuery, FamilyTransferInput, FamilyUpdateInput } from '../types/Family.types'

/** Query keys of the Families module: one place, so a mutation invalidates the lists, the rows and the histories. The list key holds the whole query. */
export const familyKeys = {
  all: ['families'] as const,
  list: (query: FamilyQuery) => ['families', 'list', query] as const,
  detail: (id: number) => ['families', 'detail', id] as const,
  options: ['families', 'options'] as const,
  households: (query: PageQuery) => ['families', 'households', query] as const,
  transferDestinations: (query: PageQuery) => ['families', 'transfer-destinations', query] as const,
  history: (familyId: number) => ['families', 'history', familyId] as const,
  formationHistory: (familyId: number) => ['families', 'formation-history', familyId] as const,
  headCandidates: (familyId: number) => ['families', 'head-candidates', familyId] as const,
  headHistory: (familyId: number) => ['families', 'head-history', familyId] as const,
  headIssues: (query: FamilyHeadIssueQuery) => ['families', 'head-issues', query] as const,
}

/** The members who may become the head of a family: read every time the Change Head Of Family dialog opens (eligibility depends on today's date and the members). */
export const useFamilyHeadCandidates = (familyId: number | undefined) =>
  useQuery({ queryKey: familyKeys.headCandidates(familyId ?? 0), queryFn: () => familyHeadService.candidates(familyId ?? 0), select: (result) => result.data, enabled: familyId !== undefined, gcTime: 0 })

/** The head changes of a family, latest first (the Family History page). */
export const useFamilyHeadHistory = (familyId: number | undefined) =>
  useQuery({ queryKey: familyKeys.headHistory(familyId ?? 0), queryFn: () => familyHeadService.history(familyId ?? 0), select: (result) => result.data, enabled: familyId !== undefined })

/** One page of the Head Of Family Report; the previous rows stay on screen while the next page loads. */
export const useFamilyHeadIssues = (query: FamilyHeadIssueQuery) =>
  useQuery({ queryKey: familyKeys.headIssues(query), queryFn: () => familyHeadService.issues(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** A head change answers with the `ApiResult` for the page's toast; the family, the lists, the histories and the report refetch. */
export function useChangeFamilyHead() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: FamilyHeadChangeInput): Promise<ApiResult<null>> => familyHeadService.change(input),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: familyKeys.all })
      void client.invalidateQueries({ queryKey: ['members'] })
    },
  })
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

/** One page of the household picker of the Add Family form (active households of the parish, searched on the server); read only while the picker is shown. */
export const useFamilyHouseholds = (query: PageQuery, enabled: boolean) =>
  useQuery({ queryKey: familyKeys.households(query), queryFn: () => familyService.households(query), select: (result) => result.data, enabled, placeholderData: keepPreviousData })

/** One page of the destination search of the Request Transfer dialog (live main parishes of any diocese, searched on the server). */
export const useTransferDestinations = (query: PageQuery) =>
  useQuery({ queryKey: familyKeys.transferDestinations(query), queryFn: () => familyTransferService.destinations(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The transfer requests and the direct transfers of a family, latest first (the Family History page). */
export const useFamilyHistory = (familyId: number | undefined) =>
  useQuery({ queryKey: familyKeys.history(familyId ?? 0), queryFn: () => familyTransferService.history(familyId ?? 0), select: (result) => result.data, enabled: familyId !== undefined })

/** The family formations a family was a previous family or the new family of, latest first (the Family History page). */
export const useFamilyFormationHistory = (familyId: number | undefined) =>
  useQuery({ queryKey: familyKeys.formationHistory(familyId ?? 0), queryFn: () => familyFormationHistoryService.history(familyId ?? 0), select: (result) => result.data, enabled: familyId !== undefined })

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

/** A transfer request answers with the `ApiResult` for the page's toast; the histories and the Family Transfers list refetch (the family stays until accepted). */
export function useRequestFamilyTransfer() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: FamilyTransferInput): Promise<ApiResult<number | null>> => familyTransferService.request(input),
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: ['families', 'history'] })
      void client.invalidateQueries({ queryKey: familyTransferKeys.all })
    },
  })
}

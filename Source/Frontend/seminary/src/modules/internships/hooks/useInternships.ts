import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { useSession } from '@app/stores/sessionStore'
import { internshipsService } from '../services/internshipsService'
import type { PlacementInput, PlacementQuery, SiteInput, SupervisorEvaluationInput } from '../types/Internships.types'

/** The person and the seminary are part of each key: a Formator sees only his own seminarians' placements. */
export const internshipsKeys = {
  all: ['internships'] as const,
  list: (userId: string, seminaryId: number, query: PlacementQuery) => ['internships', 'list', userId, seminaryId, query] as const,
  detail: (userId: string, seminaryId: number, id: number) => ['internships', 'detail', userId, seminaryId, id] as const,
  lookups: (userId: string, seminaryId: number) => ['internships', 'lookups', userId, seminaryId] as const,
}

const useScope = () => ({ userId: useSession((state) => state.user?.id) ?? '', seminaryId: useSession((state) => state.user?.dioceseId) ?? 0 })

export function usePlacements(query: PlacementQuery) {
  const { userId, seminaryId } = useScope()
  return useQuery({ queryKey: internshipsKeys.list(userId, seminaryId, query), queryFn: () => internshipsService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })
}

export function usePlacement(id: number | undefined) {
  const { userId, seminaryId } = useScope()
  return useQuery({ queryKey: internshipsKeys.detail(userId, seminaryId, id ?? 0), queryFn: () => internshipsService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })
}

export function usePlacementLookups() {
  const { userId, seminaryId } = useScope()
  return useQuery({ queryKey: internshipsKeys.lookups(userId, seminaryId), queryFn: () => internshipsService.lookups(), select: (result) => result.data })
}

/** Every change of a placement refreshes the list, the open placement and the lookups (a new site). */
function useInternshipsChange<TInput, TData>(call: (input: TInput) => Promise<ApiResult<TData>>) {
  const client = useQueryClient()
  return useMutation({ mutationFn: call, onSuccess: async () => { await client.invalidateQueries({ queryKey: internshipsKeys.all }) } })
}

export const useAddSite = () => useInternshipsChange((input: SiteInput) => internshipsService.addSite(input))
export const useSavePlacement = () => useInternshipsChange(({ id, input }: { id: number | null; input: PlacementInput }) => internshipsService.save(id, input))
export const useRecordSiteApproval = () => useInternshipsChange(({ id, approvedBy, approvedOn }: { id: number; approvedBy: string; approvedOn: string }) => internshipsService.recordSiteApproval(id, approvedBy, approvedOn))
export const useStartPlacement = () => useInternshipsChange((id: number) => internshipsService.start(id))
export const useConfirmWeek = () => useInternshipsChange(({ id, logId }: { id: number; logId: number }) => internshipsService.confirmWeek(id, logId))
export const useRecordSupervisorEvaluation = () => useInternshipsChange(({ id, input }: { id: number; input: SupervisorEvaluationInput }) => internshipsService.recordSupervisorEvaluation(id, input))
export const useMarkReviewed = () => useInternshipsChange(({ id, comment, attach }: { id: number; comment: string; attach: boolean }) => internshipsService.review(id, comment, attach))

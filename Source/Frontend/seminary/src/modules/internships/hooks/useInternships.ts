import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { useSession } from '@app/stores/sessionStore'
import { internshipsService } from '../services/internshipsService'
import type { NewSiteInput, PlacementInput, SupervisorEvaluation } from '../types/Internships.types'

/** The person and the seminary are part of each key: a Formator sees only his own seminarians' placements. */
export const internshipsKeys = {
  all: ['internships'] as const,
  list: (userId: string, seminaryId: number) => ['internships', 'list', userId, seminaryId] as const,
  detail: (userId: string, seminaryId: number, id: number) => ['internships', 'detail', userId, seminaryId, id] as const,
  lookups: (seminaryId: number) => ['internships', 'lookups', seminaryId] as const,
}

const useScope = () => ({ userId: useSession((state) => state.user?.id) ?? '', seminaryId: useSession((state) => state.user?.dioceseId) ?? 0 })

export function usePlacements() {
  const { userId, seminaryId } = useScope()
  return useQuery({ queryKey: internshipsKeys.list(userId, seminaryId), queryFn: () => internshipsService.list(), select: (result) => result.data })
}

export function usePlacement(id: number | undefined) {
  const { userId, seminaryId } = useScope()
  return useQuery({ queryKey: internshipsKeys.detail(userId, seminaryId, id ?? 0), queryFn: () => internshipsService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })
}

export function usePlacementLookups() {
  const { seminaryId } = useScope()
  return useQuery({ queryKey: internshipsKeys.lookups(seminaryId), queryFn: () => internshipsService.lookups(), select: (result) => result.data })
}

/** Every change of a placement refreshes the list, the open placement and the lookups (a new site). */
function useInternshipsChange<TInput, TData>(call: (input: TInput) => Promise<ApiResult<TData>>) {
  const client = useQueryClient()
  return useMutation({ mutationFn: call, onSuccess: async () => { await client.invalidateQueries({ queryKey: internshipsKeys.all }) } })
}

type Kind = SupervisorEvaluation['kind']

export const useAddSite = () => useInternshipsChange((input: NewSiteInput) => internshipsService.addSite(input))
export const useSavePlacement = () => useInternshipsChange(({ id, input }: { id: number | null; input: PlacementInput }) => internshipsService.save(id, input))
export const useSimulateSponsorApproved = () => useInternshipsChange((id: number) => internshipsService.simulateSponsorApproved(id))
export const useStartPlacement = () => useInternshipsChange((id: number) => internshipsService.start(id))
export const useSimulateLogConfirmed = () => useInternshipsChange(({ id, logId }: { id: number; logId: number }) => internshipsService.simulateLogConfirmed(id, logId))
export const useResendLink = () => useInternshipsChange(({ id, kind }: { id: number; kind: Kind }) => internshipsService.resendLink(id, kind))
export const useAttachExternal = () => useInternshipsChange(({ id, kind, attachment }: { id: number; kind: Kind; attachment: string }) => internshipsService.attachExternal(id, kind, attachment))
export const useSimulateSupervisorSubmitted = () => useInternshipsChange(({ id, kind }: { id: number; kind: Kind }) => internshipsService.simulateSupervisorSubmitted(id, kind))
export const useMarkReviewed = () => useInternshipsChange(({ id, comment, attach }: { id: number; comment: string; attach: boolean }) => internshipsService.markReviewed(id, comment, attach))

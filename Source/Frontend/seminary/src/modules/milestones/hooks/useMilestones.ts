import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { useSession } from '@app/stores/sessionStore'
import { milestonesService } from '../services/milestonesService'
import type { CeremonyInput, DecisionInput, MilestoneVote } from '../types/Milestones.types'

/** The person and the seminary are in each key: "View As" shows the votes and buttons of the new person. */
export const milestonesKeys = {
  all: ['milestones'] as const,
  list: (userId: string, seminaryId: number) => ['milestones', 'list', userId, seminaryId] as const,
  detail: (userId: string, seminaryId: number, id: number) => ['milestones', 'detail', userId, seminaryId, id] as const,
}

const useScope = () => ({ userId: useSession((state) => state.user?.id) ?? '', seminaryId: useSession((state) => state.user?.dioceseId) ?? 0 })

export function usePetitions() {
  const { userId, seminaryId } = useScope()
  return useQuery({ queryKey: milestonesKeys.list(userId, seminaryId), queryFn: () => milestonesService.list(), select: (result) => result.data })
}

export function usePetition(id: number | undefined) {
  const { userId, seminaryId } = useScope()
  return useQuery({ queryKey: milestonesKeys.detail(userId, seminaryId, id ?? 0), queryFn: () => milestonesService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id) })
}

/** Every change of a petition refreshes the list and the open petition. */
function useMilestoneChange<TInput, TData>(call: (input: TInput) => Promise<ApiResult<TData>>) {
  const client = useQueryClient()
  return useMutation({ mutationFn: call, onSuccess: async () => { await client.invalidateQueries({ queryKey: milestonesKeys.all }) } })
}

export const useSetDocument = () => useMilestoneChange(({ id, key, received }: { id: number; key: string; received: boolean }) => milestonesService.setDocument(id, key, received))
export const useSetVoting = () => useMilestoneChange(({ id, open }: { id: number; open: boolean }) => milestonesService.setVoting(id, open))
export const useVote = () => useMilestoneChange(({ id, vote, comment }: { id: number; vote: MilestoneVote; comment: string }) => milestonesService.vote(id, vote, comment))
export const useSendToSponsor = () => useMilestoneChange(({ id, recommendation }: { id: number; recommendation: string }) => milestonesService.sendToSponsor(id, recommendation))
export const useRecordDecision = () => useMilestoneChange(({ id, input }: { id: number; input: DecisionInput }) => milestonesService.recordDecision(id, input))
export const useRecordCeremony = () => useMilestoneChange(({ id, input }: { id: number; input: CeremonyInput }) => milestonesService.recordCeremony(id, input))

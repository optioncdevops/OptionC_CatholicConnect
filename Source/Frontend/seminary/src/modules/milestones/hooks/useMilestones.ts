import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { useSession } from '@app/stores/sessionStore'
import { milestonesService } from '../services/milestonesService'
import type { CeremonyInput, DecisionInput, PetitionFactsInput, PetitionQuery, SendToSponsorInput, VoteInput } from '../types/Milestones.types'

/** The person and the seminary are in each key: another sign-in shows its own votes and buttons. */
export const milestonesKeys = {
  all: ['milestones'] as const,
  list: (userId: string, seminaryId: number, query: PetitionQuery) => ['milestones', 'list', userId, seminaryId, query] as const,
  detail: (userId: string, seminaryId: number, id: number) => ['milestones', 'detail', userId, seminaryId, id] as const,
}

const useScope = () => ({ userId: useSession((state) => state.user?.id) ?? '', seminaryId: useSession((state) => state.user?.dioceseId) ?? 0 })

export function usePetitions(query: PetitionQuery) {
  const { userId, seminaryId } = useScope()
  return useQuery({ queryKey: milestonesKeys.list(userId, seminaryId, query), queryFn: () => milestonesService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })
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

export const useSavePetitionFacts = () => useMilestoneChange((input: PetitionFactsInput) => milestonesService.saveFacts(input))
export const useOpenVoting = () => useMilestoneChange((id: number) => milestonesService.openVoting(id))
export const useVote = () => useMilestoneChange((input: VoteInput) => milestonesService.vote(input))
export const useSendToSponsor = () => useMilestoneChange((input: SendToSponsorInput) => milestonesService.sendToSponsor(input))
export const useRecordDecision = () => useMilestoneChange((input: DecisionInput) => milestonesService.recordDecision(input))
export const useRecordCeremony = () => useMilestoneChange((input: CeremonyInput) => milestonesService.recordCeremony(input))

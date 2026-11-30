import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { commitmentService } from '../services/commitmentService'
import type { CommitmentDeleteTarget, CommitmentListQuery, PledgeInput, PledgeSaved } from '../types/Commitment.types'

/** Query keys of the commitment module: one place, so a mutation invalidates exactly what it changed. */
export const commitmentKeys = {
  all: ['commitments'] as const,
  mine: (query: CommitmentListQuery) => ['commitments', 'mine', query] as const,
  events: ['commitments', 'events'] as const,
  pledgeForm: (eventId: number) => ['commitments', 'pledge-form', eventId] as const,
}

/** My Commitments (paged and sorted on the server); the previous page stays while the next loads. */
export const useMyCommitments = (query: CommitmentListQuery) =>
  useQuery({ queryKey: commitmentKeys.mine(query), queryFn: () => commitmentService.mine(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The events the caller can pledge to. */
export const useCommitmentEvents = () =>
  useQuery({ queryKey: commitmentKeys.events, queryFn: () => commitmentService.eventPicker(), select: (result) => result.data })

/** The pledge form of an event; idle without an event. */
export const usePledgeForm = (eventId: number | undefined) =>
  useQuery({ queryKey: commitmentKeys.pledgeForm(eventId ?? 0), queryFn: () => commitmentService.pledgeForm(eventId ?? 0), select: (result) => result.data, enabled: Boolean(eventId) })

/** Every mutation of the module refetches the commitment queries it may have changed. */
function useCommitmentMutation<TInput, TResult>(mutationFn: (input: TInput) => Promise<ApiResult<TResult>>) {
  const client = useQueryClient()
  return useMutation({ mutationFn, onSuccess: () => client.invalidateQueries({ queryKey: commitmentKeys.all }) })
}

export const useSavePledges = () => useCommitmentMutation((input: PledgeInput): Promise<ApiResult<PledgeSaved>> => commitmentService.savePledges(input))
export const useDeleteCommitment = () => useCommitmentMutation((target: CommitmentDeleteTarget) => commitmentService.remove(target))

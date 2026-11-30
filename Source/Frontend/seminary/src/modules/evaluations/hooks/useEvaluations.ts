import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { useSession } from '@app/stores/sessionStore'
import { evaluationsService } from '../services/evaluationsService'

/** The person and the seminary are part of each key: "View As" never shows another person's rows. */
export const evaluationsKeys = {
  all: ['evaluations'] as const,
  list: (userId: string, seminaryId: number) => ['evaluations', 'list', userId, seminaryId] as const,
  detail: (userId: string, seminaryId: number, id: number) => ['evaluations', 'detail', userId, seminaryId, id] as const,
  lookups: (seminaryId: number) => ['evaluations', 'lookups', seminaryId] as const,
}

const useScope = () => ({ userId: useSession((state) => state.user?.id) ?? '', seminaryId: useSession((state) => state.user?.dioceseId) ?? 0 })

export function useEvaluationList() {
  const { userId, seminaryId } = useScope()
  return useQuery({ queryKey: evaluationsKeys.list(userId, seminaryId), queryFn: () => evaluationsService.list(), select: (result) => result.data })
}

export function useEvaluation(id: number | undefined) {
  const { userId, seminaryId } = useScope()
  return useQuery({ queryKey: evaluationsKeys.detail(userId, seminaryId, id ?? 0), queryFn: () => evaluationsService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id), retry: false })
}

export function useOpenCycleLookups(enabled: boolean) {
  const { seminaryId } = useScope()
  return useQuery({ queryKey: evaluationsKeys.lookups(seminaryId), queryFn: () => evaluationsService.openCycleLookups(), select: (result) => result.data, enabled })
}

/** Every change of an evaluation refreshes the list and the open evaluation (and the bell, through its own polling). */
export function useEvaluationChange<TInput, TData>(call: (input: TInput) => Promise<ApiResult<TData>>) {
  const client = useQueryClient()
  return useMutation({ mutationFn: call, onSuccess: async () => { await client.invalidateQueries({ queryKey: evaluationsKeys.all }) } })
}

/** The spiritual director's attempt on a locked row: refused and logged (no cache change). */
export const useAttemptLocked = () => useMutation({ mutationFn: (id: number) => evaluationsService.attemptLocked(id) })

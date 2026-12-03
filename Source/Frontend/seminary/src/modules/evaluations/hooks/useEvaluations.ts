import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { useSession } from '@app/stores/sessionStore'
import { evaluationsService } from '../services/evaluationsService'
import type { EvaluationQuery } from '../types/Evaluations.types'

/** The person and the seminary are part of each key: "View As" never shows another person's rows. */
export const evaluationsKeys = {
  all: ['evaluations'] as const,
  list: (userId: string, seminaryId: number, query: EvaluationQuery) => ['evaluations', 'list', userId, seminaryId, query] as const,
  detail: (userId: string, seminaryId: number, id: number) => ['evaluations', 'detail', userId, seminaryId, id] as const,
  lookups: (userId: string, seminaryId: number) => ['evaluations', 'lookups', userId, seminaryId] as const,
}

const useScope = () => ({ userId: useSession((state) => state.user?.id) ?? '', seminaryId: useSession((state) => state.user?.dioceseId) ?? 0 })

export function useEvaluationList(query: EvaluationQuery) {
  const { userId, seminaryId } = useScope()
  return useQuery({ queryKey: evaluationsKeys.list(userId, seminaryId, query), queryFn: () => evaluationsService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })
}

export function useEvaluation(id: number | undefined) {
  const { userId, seminaryId } = useScope()
  return useQuery({ queryKey: evaluationsKeys.detail(userId, seminaryId, id ?? 0), queryFn: () => evaluationsService.get(id ?? 0), select: (result) => result.data, enabled: Boolean(id), retry: false })
}

/** The lists of the pages: the caller's rights, cycles, templates, rating scale, academic years, stages, year levels and seminarians. */
export function useEvaluationLookups(enabled = true) {
  const { userId, seminaryId } = useScope()
  return useQuery({ queryKey: evaluationsKeys.lookups(userId, seminaryId), queryFn: () => evaluationsService.lookups(), select: (result) => result.data, enabled })
}

/** Every change of an evaluation refreshes the list, the lookups and the open evaluation. */
export function useEvaluationChange<TInput, TData>(call: (input: TInput) => Promise<ApiResult<TData>>) {
  const client = useQueryClient()
  return useMutation({ mutationFn: call, onSuccess: async () => { await client.invalidateQueries({ queryKey: evaluationsKeys.all }) } })
}

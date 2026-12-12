import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { novenaService } from '../services/novenaService'
import type { NovenaDayInput, NovenaJoinInput, NovenaQuery } from '../types/Novena.types'

/** Query keys of the Novenas module; the list key holds the whole query. */
export const novenaKeys = {
  all: ['novenas'] as const,
  list: (query: NovenaQuery) => ['novenas', 'list', query] as const,
}

/** One page of the novenas; the previous cards stay on screen while the next page loads. */
export const useNovenas = (query: NovenaQuery) =>
  useQuery({ queryKey: novenaKeys.list(query), queryFn: () => novenaService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

export function useJoinNovena() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: NovenaJoinInput): Promise<ApiResult<null>> => novenaService.join(input), onSuccess: () => client.invalidateQueries({ queryKey: novenaKeys.all }) })
}

export function useUpdateNovenaJoin() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: NovenaJoinInput): Promise<ApiResult<null>> => novenaService.updateJoin(input), onSuccess: () => client.invalidateQueries({ queryKey: novenaKeys.all }) })
}

export function useLeaveNovena() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => novenaService.leave(id), onSuccess: () => client.invalidateQueries({ queryKey: novenaKeys.all }) })
}

export function useCheckNovenaDay() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: NovenaDayInput): Promise<ApiResult<null>> => novenaService.checkDay(input), onSuccess: () => client.invalidateQueries({ queryKey: novenaKeys.all }) })
}

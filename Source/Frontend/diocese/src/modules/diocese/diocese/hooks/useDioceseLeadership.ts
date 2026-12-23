import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { dioceseLeadershipService } from '../services/dioceseLeadershipService'
import type { DioceseLeadershipInput } from '../types/Diocese.types'
import { dioceseKeys } from './useDiocese'

/** The leadership history, current holders first within each office (the order of the API). */
export const useDioceseLeadership = () =>
  useQuery({ queryKey: dioceseKeys.leadership, queryFn: () => dioceseLeadershipService.list(), select: (result) => result.data ?? [] })

/** Adds a past holder; the answer carries the API message. */
export function useSaveLeadershipRow() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: DioceseLeadershipInput): Promise<ApiResult<null>> => dioceseLeadershipService.save(input),
    onSuccess: () => client.invalidateQueries({ queryKey: dioceseKeys.leadership }),
  })
}

/** Updates a history row: all fields of a past holder, the start date and notes of the current one. */
export function useUpdateLeadershipRow() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: DioceseLeadershipInput): Promise<ApiResult<null>> => dioceseLeadershipService.update(input),
    onSuccess: () => client.invalidateQueries({ queryKey: dioceseKeys.leadership }),
  })
}

/** Deletes a past holder. */
export function useDeleteLeadershipRow() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => dioceseLeadershipService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: dioceseKeys.leadership }),
  })
}

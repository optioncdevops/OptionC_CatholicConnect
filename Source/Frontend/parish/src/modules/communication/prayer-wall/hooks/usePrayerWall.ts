import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { prayerWallService } from '../services/prayerWallService'
import type { MyPrayerRequestQuery, PrayerRequestInput, PrayerWallQuery } from '../types/PrayerWall.types'

/** Query keys of the Prayer Wall module; a list key holds the whole query. */
export const prayerWallKeys = {
  all: ['prayer-wall'] as const,
  wall: (query: PrayerWallQuery) => ['prayer-wall', 'wall', query] as const,
  summary: ['prayer-wall', 'summary'] as const,
  mine: (query: MyPrayerRequestQuery) => ['prayer-wall', 'mine', query] as const,
}

/** One page of the wall; the previous cards stay on screen while the next page loads. */
export const usePrayerWall = (query: PrayerWallQuery) =>
  useQuery({ queryKey: prayerWallKeys.wall(query), queryFn: () => prayerWallService.wall(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The counts above the wall and the prayer chain size. */
export const usePrayerWallSummary = () =>
  useQuery({ queryKey: prayerWallKeys.summary, queryFn: () => prayerWallService.summary(), select: (result) => result.data })

/** One page of the signed-in member's requests. */
export const useMyPrayerRequests = (query: MyPrayerRequestQuery) =>
  useQuery({ queryKey: prayerWallKeys.mine(query), queryFn: () => prayerWallService.mine(query), select: (result) => result.data, placeholderData: keepPreviousData })

export function usePrayForRequest() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => prayerWallService.pray(id), onSuccess: () => client.invalidateQueries({ queryKey: prayerWallKeys.all }) })
}

export function useCreatePrayerRequest() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: PrayerRequestInput): Promise<ApiResult<number>> => prayerWallService.create(input), onSuccess: () => client.invalidateQueries({ queryKey: prayerWallKeys.all }) })
}

export function useCloseMyPrayerRequest() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => prayerWallService.close(id), onSuccess: () => client.invalidateQueries({ queryKey: prayerWallKeys.all }) })
}

export function useDeleteMyPrayerRequest() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => prayerWallService.remove(id), onSuccess: () => client.invalidateQueries({ queryKey: prayerWallKeys.all }) })
}

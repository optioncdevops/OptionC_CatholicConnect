import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { livestreamService } from '../services/livestreamService'
import type { AdorationSignUpInput, LivestreamReminder, VideoProgressInput } from '../types/Livestream.types'

/** Query keys of the Livestream module. */
export const livestreamKeys = {
  livestream: ['livestream', 'data'] as const,
  reminder: ['livestream', 'reminder'] as const,
  adoration: ['livestream', 'adoration'] as const,
  adorationDay: (date: string | undefined) => ['livestream', 'adoration', date ?? ''] as const,
}

/** The broadcasts, homilies and videos. */
export const useLivestream = () =>
  useQuery({ queryKey: livestreamKeys.livestream, queryFn: () => livestreamService.getLivestream(), select: (result) => result.data })

/** The hours of one adoration day (the next planned day when no date is given). */
export const useAdoration = (date?: string) =>
  useQuery({ queryKey: livestreamKeys.adorationDay(date), queryFn: () => livestreamService.getAdoration(date), select: (result) => result.data })

export function useSaveVideoProgress() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: VideoProgressInput): Promise<ApiResult<null>> => livestreamService.saveVideoProgress(input), onSuccess: () => client.invalidateQueries({ queryKey: livestreamKeys.livestream }) })
}

export function useSignUpAdoration() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: AdorationSignUpInput): Promise<ApiResult<null>> => livestreamService.signUpAdoration(input), onSuccess: () => client.invalidateQueries({ queryKey: livestreamKeys.adoration }) })
}

export function useCancelAdoration() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => livestreamService.cancelAdoration(id), onSuccess: () => client.invalidateQueries({ queryKey: livestreamKeys.adoration }) })
}

/** The member's go-live reminder. */
export const useLivestreamReminder = () =>
  useQuery({ queryKey: livestreamKeys.reminder, queryFn: () => livestreamService.getReminder(), select: (result) => result.data })

export function useSaveLivestreamReminder() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: LivestreamReminder): Promise<ApiResult<LivestreamReminder>> => livestreamService.saveReminder(input), onSuccess: (result) => { client.setQueryData(livestreamKeys.reminder, result) } })
}

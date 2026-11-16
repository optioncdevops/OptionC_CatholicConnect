import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { participantSurveyService } from '../services/participantSurveyService'
import type { SurveyAnswersInput } from '../types/ParticipantSurvey.types'

/** Query keys of the participant surveys module: one place, so a mutation invalidates exactly what it changed. */
export const participantSurveyKeys = {
  lists: ['participantSurveys', 'list'] as const,
  list: (bookingId: number) => ['participantSurveys', 'list', bookingId] as const,
  details: ['participantSurveys', 'detail'] as const,
  detail: (bookingId: number, surveyId: number) => ['participantSurveys', 'detail', bookingId, surveyId] as const,
  image: (bookingId: number, surveyId: number) => ['participantSurveys', 'image', bookingId, surveyId] as const,
}

/** The surveys of a booking, read from the API every time the page opens (never from a cache). No booking (id 0), no call. */
export const useMySurveys = (bookingId: number) =>
  useQuery({ queryKey: participantSurveyKeys.list(bookingId), queryFn: () => participantSurveyService.list(bookingId), select: (result) => result.data, enabled: bookingId > 0, gcTime: 0, refetchOnWindowFocus: false, retry: false })

/** One survey with the participant's own answers, read from the API every time the page opens (never from a cache). No ids, no call. */
export const useMySurvey = (bookingId: number, surveyId: number) =>
  useQuery({
    queryKey: participantSurveyKeys.detail(bookingId, surveyId),
    queryFn: () => participantSurveyService.get(bookingId, surveyId),
    select: (result) => result.data,
    enabled: bookingId > 0 && surveyId > 0,
    gcTime: 0,
    refetchOnWindowFocus: false,
    retry: false,
  })

/** The cover image of a survey; no image, no call. */
export const useMySurveyImage = (bookingId: number, surveyId: number, hasImage: boolean) =>
  useQuery({ queryKey: participantSurveyKeys.image(bookingId, surveyId), queryFn: () => participantSurveyService.image(bookingId, surveyId), enabled: hasImage, staleTime: Infinity, retry: false })

/** A save answers with the `ApiResult` for the page's toast; the lists and the surveys refetch. */
export function useSaveMySurvey() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ bookingId, surveyId, input }: { bookingId: number; surveyId: number; input: SurveyAnswersInput }): Promise<ApiResult<null>> => participantSurveyService.save(bookingId, surveyId, input),
    onSuccess: async () => {
      await Promise.all([client.invalidateQueries({ queryKey: participantSurveyKeys.lists }), client.invalidateQueries({ queryKey: participantSurveyKeys.details })])
    },
  })
}

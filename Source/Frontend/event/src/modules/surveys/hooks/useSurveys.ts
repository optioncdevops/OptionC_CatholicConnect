import { keepPreviousData, useMutation, useQuery, useQueryClient, type QueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { surveyService } from '../services/surveyService'
import type {
  SurveyAttendeePickQuery,
  SurveyEventPickQuery,
  SurveyInput,
  SurveyQuery,
  SurveyScopeQuery,
  SurveyShareInput,
  SurveyShareResult,
  SurveyTextAnswerQuery,
} from '../types/Survey.types'

/** Query keys of the surveys module: one place, so a mutation invalidates exactly what it changed. The list keys hold the whole query. */
export const surveyKeys = {
  lists: ['surveys', 'list'] as const,
  list: (query: SurveyQuery) => ['surveys', 'list', query] as const,
  details: ['surveys', 'detail'] as const,
  detail: (id: number) => ['surveys', 'detail', id] as const,
  resultsAll: ['surveys', 'results'] as const,
  results: (id: number, eventId: number | undefined) => ['surveys', 'results', id, eventId ?? 0] as const,
  textAnswers: (query: SurveyTextAnswerQuery) => ['surveys', 'textAnswers', query] as const,
  respondents: (query: SurveyScopeQuery) => ['surveys', 'respondents', query] as const,
  pendingAll: ['surveys', 'pending'] as const,
  pending: (query: SurveyScopeQuery) => ['surveys', 'pending', query] as const,
  images: ['surveys', 'image'] as const,
  image: (id: number) => ['surveys', 'image', id] as const,
  events: (query: SurveyEventPickQuery) => ['surveys', 'events', query] as const,
  attendees: (query: SurveyAttendeePickQuery) => ['surveys', 'attendees', query] as const,
}

/** Refetches the lists, the open survey, the results and the shown images after a change (an image is cached for good until a change). */
const invalidateSurveys = async (client: QueryClient): Promise<void> => {
  await Promise.all([
    client.invalidateQueries({ queryKey: surveyKeys.lists }),
    client.invalidateQueries({ queryKey: surveyKeys.details }),
    client.invalidateQueries({ queryKey: surveyKeys.resultsAll }),
    client.invalidateQueries({ queryKey: surveyKeys.images }),
  ])
}

/** One page of the surveys of a tab; the previous rows stay on screen while the next page loads. */
export const useSurveyList = (query: SurveyQuery) =>
  useQuery({ queryKey: surveyKeys.list(query), queryFn: () => surveyService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The survey of the form (`id` 0: the blank form) with the events of the parish, read from the API every time the page opens (never from a cache). */
export const useSurveyEdit = (id: number) =>
  useQuery({ queryKey: surveyKeys.detail(id), queryFn: () => surveyService.get(id), select: (result) => result.data, gcTime: 0, refetchOnWindowFocus: false })

/** The results of a survey; no survey (id 0), no call. */
export const useSurveyReport = (id: number, eventId: number | undefined) =>
  useQuery({ queryKey: surveyKeys.results(id, eventId), queryFn: () => surveyService.results(id, eventId), select: (result) => result.data, enabled: id > 0, placeholderData: keepPreviousData })

/** One page of the text answers of a question; the previous rows stay while the next page loads. */
export const useSurveyTextAnswers = (query: SurveyTextAnswerQuery) =>
  useQuery({ queryKey: surveyKeys.textAnswers(query), queryFn: () => surveyService.textAnswers(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One page of the respondents of a survey; the previous rows stay while the next page loads. */
export const useSurveyRespondents = (query: SurveyScopeQuery) =>
  useQuery({ queryKey: surveyKeys.respondents(query), queryFn: () => surveyService.respondents(query), select: (result) => result.data, enabled: query.id > 0, placeholderData: keepPreviousData })

/** One page of the attendees who were sent a survey and have not answered it; the previous rows stay while the next page loads. */
export const useSurveyPending = (query: SurveyScopeQuery) =>
  useQuery({ queryKey: surveyKeys.pending(query), queryFn: () => surveyService.pending(query), select: (result) => result.data, enabled: query.id > 0, placeholderData: keepPreviousData })

/** The cover image of a survey; a change of a survey refetches it, no image, no call. */
export const useSurveyImage = (id: number, hasImage: boolean) =>
  useQuery({ queryKey: surveyKeys.image(id), queryFn: () => surveyService.image(id), enabled: hasImage, staleTime: Infinity, retry: false })

/** The first page of the events that match the typed text, for the event pickers. */
export const useSurveyEventPicks = (query: SurveyEventPickQuery) =>
  useQuery({ queryKey: surveyKeys.events(query), queryFn: () => surveyService.events(query), select: (result) => result.data.items, placeholderData: keepPreviousData })

/** The first page of the attendees of the event that match the typed text, for the share dialog; no event (id 0), no call. */
export const useSurveyAttendeePicks = (query: SurveyAttendeePickQuery) =>
  useQuery({
    queryKey: surveyKeys.attendees(query),
    queryFn: () => surveyService.attendees(query),
    select: (result) => result.data.items,
    enabled: query.eventId > 0,
    placeholderData: keepPreviousData,
  })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists refetch. */
export function useCreateSurvey() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: SurveyInput): Promise<ApiResult<number>> => surveyService.create(input),
    onSuccess: () => invalidateSurveys(client),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the surveys refetch. */
export function useUpdateSurvey() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, input }: { id: number; input: SurveyInput }): Promise<ApiResult<null>> => surveyService.update(id, input),
    onSuccess: () => invalidateSurveys(client),
  })
}

/** A status change answers with the `ApiResult` for the page's toast; the surveys refetch. */
export function useSetSurveyStatus() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, status }: { id: number; status: number }): Promise<ApiResult<null>> => surveyService.setStatus(id, status),
    onSuccess: () => invalidateSurveys(client),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the surveys refetch. */
export function useDeleteSurvey() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => surveyService.remove(id),
    onSuccess: () => invalidateSurveys(client),
  })
}

/** An image upload answers with the `ApiResult` for the page's toast; the surveys refetch (the list rows show the new image). */
export function useUploadSurveyImage() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, file }: { id: number; file: File }): Promise<ApiResult<null>> => surveyService.uploadImage(id, file),
    onSuccess: () => invalidateSurveys(client),
  })
}

/** The Remove button of one saved question: answers with the `ApiResult` for the page's toast; the surveys refetch. */
export function useDeleteSurveyQuestion() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, questionId }: { id: number; questionId: number }): Promise<ApiResult<null>> => surveyService.removeQuestion(id, questionId),
    onSuccess: () => invalidateSurveys(client),
  })
}

/** An image removal answers with the `ApiResult` for the page's toast; the surveys refetch. */
export function useDeleteSurveyImage() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => surveyService.removeImage(id),
    onSuccess: () => invalidateSurveys(client),
  })
}

/** A share answers with the `ApiResult` (the recorded count and status) for the page's toast; the not-answered list refetches. */
export function useShareSurvey() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ id, eventId, input }: { id: number; eventId: number; input: SurveyShareInput }): Promise<ApiResult<SurveyShareResult>> => surveyService.share(id, eventId, input),
    onSuccess: () => client.invalidateQueries({ queryKey: surveyKeys.pendingAll }),
  })
}

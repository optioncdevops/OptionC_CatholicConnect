import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { evaluationService } from '../services/evaluationService'
import type { EvaluationEventCounts, EvaluationInput, EvaluationQuery } from '../types/Evaluation.types'

/** Query keys of the evaluations module: one place, so a mutation invalidates exactly what it changed. The list key holds the whole query. */
export const evaluationKeys = {
  lists: ['evaluations', 'list'] as const,
  list: (query: EvaluationQuery) => ['evaluations', 'list', query] as const,
  forms: ['evaluations', 'form'] as const,
  form: (eventId: number) => ['evaluations', 'form', eventId] as const,
  reports: ['evaluations', 'report'] as const,
  report: (eventId: number) => ['evaluations', 'report', eventId] as const,
}

/** One page of the events with their evaluation counts; the previous rows stay on screen while the next page loads. */
export const useEvaluationList = (query: EvaluationQuery) =>
  useQuery({ queryKey: evaluationKeys.list(query), queryFn: () => evaluationService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The number of Ongoing and Upcoming events, read only when `enabled` (the list is empty): two one-row calls of the event list. */
export const useEvaluationEventCounts = (enabled: boolean): EvaluationEventCounts | undefined => {
  const ongoing = useQuery({ queryKey: ['evaluations', 'eventCount', 1], queryFn: () => evaluationService.eventCount(1), select: (result) => result.data.totalCount, enabled })
  const upcoming = useQuery({ queryKey: ['evaluations', 'eventCount', 2], queryFn: () => evaluationService.eventCount(2), select: (result) => result.data.totalCount, enabled })
  return ongoing.data === undefined || upcoming.data === undefined ? undefined : { ongoing: ongoing.data, upcoming: upcoming.data }
}

/** The results of the evaluation of an event; no event (id 0), no call. A missing form is a 404 the page shows (no retry). */
export const useEvaluationReport = (eventId: number) =>
  useQuery({ queryKey: evaluationKeys.report(eventId), queryFn: () => evaluationService.report(eventId), select: (result) => result.data, enabled: eventId > 0, retry: false })

/** The evaluation form of an event with the user's own answers, read from the API every time the page opens (never from a cache). No event, no call. */
export const useEvaluationForm = (eventId: number) =>
  useQuery({
    queryKey: evaluationKeys.form(eventId),
    queryFn: () => evaluationService.form(eventId),
    select: (result) => result.data,
    enabled: eventId > 0,
    gcTime: 0,
    refetchOnWindowFocus: false,
    retry: false,
  })

/** A save answers with the `ApiResult` for the page's toast; the list, the form and the results refetch. */
export function useSaveEvaluation() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: ({ eventId, input }: { eventId: number; input: EvaluationInput }): Promise<ApiResult<null>> => evaluationService.save(eventId, input),
    onSuccess: async () => {
      await Promise.all([
        client.invalidateQueries({ queryKey: evaluationKeys.lists }),
        client.invalidateQueries({ queryKey: evaluationKeys.forms }),
        client.invalidateQueries({ queryKey: evaluationKeys.reports }),
      ])
    },
  })
}

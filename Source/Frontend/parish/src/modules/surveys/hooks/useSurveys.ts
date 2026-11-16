import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { surveyService } from '../services/surveyService'
import type { SurveyInput, SurveyQuery, SurveyQuestionInput, SurveyQuestionUpdateInput, SurveyTextAnswerQuery, SurveyUpdateInput } from '../types/Survey.types'

/** Query keys of the Survey module; the list key holds the whole query. Every survey key starts with `surveys`, so a question change refreshes the counts too. */
export const surveyKeys = {
  all: ['surveys'] as const,
  list: (query: SurveyQuery) => ['surveys', 'list', query] as const,
  detail: (id: number) => ['surveys', 'detail', id] as const,
  questions: (surveyId: number) => ['surveys', 'questions', surveyId] as const,
  question: (id: number) => ['surveys', 'question', id] as const,
  results: (surveyId: number) => ['surveys', 'results', surveyId] as const,
  textAnswers: (query: SurveyTextAnswerQuery) => ['surveys', 'text-answers', query] as const,
}

/** One page of the grid; the previous rows stay on screen while the next page loads. */
export const useSurveys = (query: SurveyQuery) =>
  useQuery({ queryKey: surveyKeys.list(query), queryFn: () => surveyService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The survey of the edit form, read from the API every time the form opens. */
export const useSurvey = (id: number | undefined) =>
  useQuery({ queryKey: surveyKeys.detail(id ?? 0), queryFn: () => surveyService.get(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The questions of one survey (the Questions card of the edit form). */
export const useSurveyQuestions = (surveyId: number) =>
  useQuery({ queryKey: surveyKeys.questions(surveyId), queryFn: () => surveyService.questions(surveyId), select: (result) => result.data })

/** The question of the edit dialog with its options, read from the API every time the dialog opens. */
export const useSurveyQuestion = (id: number | undefined) =>
  useQuery({ queryKey: surveyKeys.question(id ?? 0), queryFn: () => surveyService.question(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The results of one survey, read from the API every time the page opens. */
export const useSurveyResults = (surveyId: number | undefined) =>
  useQuery({ queryKey: surveyKeys.results(surveyId ?? 0), queryFn: () => surveyService.results(surveyId ?? 0), select: (result) => result.data, enabled: surveyId !== undefined, gcTime: 0 })

/** One page of the text answers of a question; the previous rows stay on screen while the next page loads. */
export const useSurveyTextAnswers = (query: SurveyTextAnswerQuery) =>
  useQuery({ queryKey: surveyKeys.textAnswers(query), queryFn: () => surveyService.textAnswers(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** An add answers with the `ApiResult` (and the new id) for the page's toast; the lists refetch. */
export function useCreateSurvey() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: SurveyInput): Promise<ApiResult<number>> => surveyService.create(input),
    onSuccess: () => client.invalidateQueries({ queryKey: surveyKeys.all }),
  })
}

/** An update answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useUpdateSurvey() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: SurveyUpdateInput): Promise<ApiResult<null>> => surveyService.update(input),
    onSuccess: () => client.invalidateQueries({ queryKey: surveyKeys.all }),
  })
}

/** A delete answers with the `ApiResult` for the page's toast; the lists refetch. */
export function useDeleteSurvey() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => surveyService.remove(id),
    onSuccess: () => client.invalidateQueries({ queryKey: surveyKeys.all }),
  })
}

/** A question add answers with the `ApiResult` (and the new id); the questions and the counts refetch. */
export function useCreateSurveyQuestion() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: SurveyQuestionInput): Promise<ApiResult<number>> => surveyService.createQuestion(input),
    onSuccess: () => client.invalidateQueries({ queryKey: surveyKeys.all }),
  })
}

/** A question update answers with the `ApiResult`; the questions refetch. */
export function useUpdateSurveyQuestion() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: SurveyQuestionUpdateInput): Promise<ApiResult<null>> => surveyService.updateQuestion(input),
    onSuccess: () => client.invalidateQueries({ queryKey: surveyKeys.all }),
  })
}

/** A question delete answers with the `ApiResult`; the questions and the counts refetch. */
export function useDeleteSurveyQuestion() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (id: number): Promise<ApiResult<null>> => surveyService.removeQuestion(id),
    onSuccess: () => client.invalidateQueries({ queryKey: surveyKeys.all }),
  })
}

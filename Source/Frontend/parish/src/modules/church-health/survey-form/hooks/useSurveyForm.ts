import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { surveyFormService } from '../services/surveyFormService'
import type { OpenSurveyQuery, SurveyResponseInput } from '../types/SurveyForm.types'

/** Query keys of the Survey Form module; the list key holds the whole query. */
export const surveyFormKeys = {
  all: ['survey-form'] as const,
  list: (query: OpenSurveyQuery) => ['survey-form', 'list', query] as const,
  form: (surveyId: number) => ['survey-form', 'form', surveyId] as const,
}

/** One page of the open surveys; the previous rows stay on screen while the next page loads. */
export const useOpenSurveys = (query: OpenSurveyQuery) =>
  useQuery({ queryKey: surveyFormKeys.list(query), queryFn: () => surveyFormService.list(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The form of one open survey, read from the API every time the page opens. */
export const useSurveyFormData = (surveyId: number | undefined) =>
  useQuery({ queryKey: surveyFormKeys.form(surveyId ?? 0), queryFn: () => surveyFormService.form(surveyId ?? 0), select: (result) => result.data, enabled: surveyId !== undefined, gcTime: 0 })

/** Sending the answers answers with the `ApiResult` for the page's toast; the list refetches (the survey shows as answered). */
export function useSaveSurveyResponse() {
  const client = useQueryClient()
  return useMutation({
    mutationFn: (input: SurveyResponseInput): Promise<ApiResult<number>> => surveyFormService.save(input),
    onSuccess: () => client.invalidateQueries({ queryKey: surveyFormKeys.all }),
  })
}

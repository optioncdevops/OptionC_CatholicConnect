import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { ReportSurvey, SurveyReportFilter, SurveyReportSummary, SurveyRespondent, SurveyRespondentQuery } from '../types/Survey.types'

const route = (action: string) => apiPath('donor', 'SurveyReport', action)

/**
 * The survey report calls of the Donor API (`SurveyReportController`, Admin, phase 5 slice C): the surveys to report on, the summary
 * of one survey, its respondents (paged on the server, rule F-14) and the Excel export. The scope comes from the token (an Admin sees his
 * organisation's events only). Every method returns an `ApiResult` with the API's message (rule F-11), except `export`, which is the file itself.
 */
export const surveyReportService = {
  /** The surveys of the Survey Name select (the Admin's event surveys, his organisation's default survey, and the shared default survey when his events have answers to it). */
  surveys: async (): Promise<ApiResult<ReportSurvey[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ReportSurvey[]>>(route('GetSurveys'))),

  /** The events and the questions of a survey with the answered counts and the option percentages (404 out of scope). */
  summary: async (filter: SurveyReportFilter): Promise<ApiResult<SurveyReportSummary>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SurveyReportSummary>>(route('GetSummary'), { params: filter })),

  /** One page of the respondents with their answers (`sortBy` `name` / `event`; search a name prefix; an option only with a question). */
  respondents: async (query: SurveyRespondentQuery): Promise<ApiResult<PagedResult<SurveyRespondent>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<SurveyRespondent>>>(route('GetRespondents'), { params: query })),

  /** The report as an Excel workbook (summary sheet and answers sheet). */
  export: async (filter: SurveyReportFilter): Promise<Blob> =>
    await httpClient.get<Blob>(route('Export'), { params: filter, responseType: 'blob' }),
}

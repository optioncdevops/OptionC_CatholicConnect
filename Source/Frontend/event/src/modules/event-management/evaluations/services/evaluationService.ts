import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { EvaluationCountTab, EvaluationForm, EvaluationInput, EvaluationQuery, EvaluationReport, EvaluationRow } from '../types/Evaluation.types'

const route = (action: string) => apiPath('event', 'Evaluation', action)

/**
 * Event Evaluations (Event API, `EvaluationController`, feature 27): the post-event evaluation the staff of the parish answer on the survey
 * engine. The event travels in the query string and the answers are JSON; the parish and the user are never sent. The list is paged, sorted and
 * searched on the server (rule F-14). Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const evaluationService = {
  /** One page of the events of the parish with their evaluation counts. */
  list: async (query: EvaluationQuery): Promise<ApiResult<PagedResult<EvaluationRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<EvaluationRow>>>(route('GetEvaluations'), { params: query })),

  /** How many events the Event list holds in a tab (one row is asked for: only the total is read). */
  eventCount: async (tab: EvaluationCountTab): Promise<ApiResult<PagedResult<unknown>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<unknown>>>(apiPath('event', 'Event', 'GetEvents'), { params: { tab, pageNumber: 1, pageSize: 1 } })),

  /** The results of the event's evaluation form and the staff who answered (a 404 when no form is published). */
  report: async (eventId: number): Promise<ApiResult<EvaluationReport>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<EvaluationReport>>(route('GetEventEvaluation'), { params: { eventId } })),

  /** The evaluation form of the event with the signed-in user's own answers (a 404 when no form is published). */
  form: async (eventId: number): Promise<ApiResult<EvaluationForm>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<EvaluationForm>>(route('GetEvaluationForm'), { params: { eventId } })),

  /** Saves the answers of the signed-in user (the first save is 200 "Saved Successfully.", a later one replaces the answers). */
  save: async (eventId: number, input: EvaluationInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('SaveEvaluation'), input, { params: { eventId } })),
}

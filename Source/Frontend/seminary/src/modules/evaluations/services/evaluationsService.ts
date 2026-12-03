import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { DraftInput, EvaluationDetail, EvaluationLookups, EvaluationQuery, EvaluationRow, OpenCycleInput, SignInput, VoteInput } from '../types/Evaluations.types'

const route = (action: string) => apiPath('seminary', 'Evaluation', action)

/** Evaluations (`EvaluationController`): the list, one evaluation, the lookups, opening a cycle and every step of an evaluation. The seminary comes from the token. */
export const evaluationsService = {
  list: async (query: EvaluationQuery): Promise<ApiResult<PagedResult<EvaluationRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<EvaluationRow>>>(route('GetEvaluations'), { params: query })),
  get: async (id: number): Promise<ApiResult<EvaluationDetail>> => unwrapEnvelope(await httpClient.get<ApiResponse<EvaluationDetail>>(route('GetEvaluation'), { params: { id } })),
  lookups: async (): Promise<ApiResult<EvaluationLookups>> => unwrapEnvelope(await httpClient.get<ApiResponse<EvaluationLookups>>(route('GetEvaluationLookups'))),
  openCycle: async (input: OpenCycleInput): Promise<ApiResult<number | null>> => unwrapEnvelope(await httpClient.post<ApiResponse<number | null>>(route('OpenEvaluationCycle'), input)),
  createCorrection: async (id: number): Promise<ApiResult<number | null>> => unwrapEnvelope(await httpClient.post<ApiResponse<number | null>>(route('CreateEvaluationCorrection'), { id })),
  saveDraft: async (input: DraftInput): Promise<ApiResult<null>> => unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveEvaluationDraft'), input)),
  submit: async (input: DraftInput): Promise<ApiResult<null>> => unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SubmitEvaluation'), input)),
  waiveSelf: async (id: number, reason: string): Promise<ApiResult<null>> => unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('WaiveSelfEvaluation'), { id, reason })),
  vote: async (input: VoteInput): Promise<ApiResult<null>> => unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('VoteOnEvaluation'), input)),
  closeReview: async (id: number): Promise<ApiResult<null>> => unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('CloseEvaluationReview'), { id })),
  sendBack: async (id: number, note: string): Promise<ApiResult<null>> => unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SendEvaluationBack'), { id, note })),
  sign: async (input: SignInput): Promise<ApiResult<null>> => unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SignEvaluation'), input)),
  release: async (id: number): Promise<ApiResult<null>> => unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('ReleaseEvaluation'), { id })),
}

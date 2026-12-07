import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { PlacementDetail, PlacementInput, PlacementLookups, PlacementQuery, PlacementRow, SiteInput, SupervisorEvaluationInput } from '../types/Internships.types'

const route = (action: string) => apiPath('seminary', 'Internship', action)

/**
 * Internships (Seminary API, `InternshipController`): placements, their steps, weekly logs and supervisor evaluations. The seminary and the caller come from the
 * token; the list is paged, sorted and searched on the server. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const internshipsService = {
  lookups: async (): Promise<ApiResult<PlacementLookups>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PlacementLookups>>(route('GetInternshipLookups'))),

  list: async (query: PlacementQuery): Promise<ApiResult<PagedResult<PlacementRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<PlacementRow>>>(route('GetPlacements'), { params: query })),

  get: async (id: number): Promise<ApiResult<PlacementDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PlacementDetail>>(route('GetPlacement'), { params: { id } })),

  /** Adds a site; the answer's data is the new id. */
  addSite: async (input: SiteInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('AddSite'), input)),

  /** Adds a placement (no id; the answer's data is the new id) or changes a proposed one. */
  save: async (id: number | null, input: PlacementInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(id
      ? await httpClient.put<ApiResponse<null>>(route('UpdatePlacement'), { ...input, id })
      : await httpClient.post<ApiResponse<number>>(route('AddPlacement'), input)),

  /** Records the sponsor's approval of the site (who and when). */
  recordSiteApproval: async (id: number, sponsorApprovedBy: string, sponsorApprovedOn: string): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('RecordSiteApproval'), { id, sponsorApprovedBy, sponsorApprovedOn })),

  start: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('StartPlacement'), { id })),

  /** Confirms a week's hours for a supervisor without a login. */
  confirmWeek: async (id: number, logId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('ConfirmWeek'), { id, logId })),

  /** Records a supervisor evaluation received outside the portal. */
  recordSupervisorEvaluation: async (id: number, input: SupervisorEvaluationInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('RecordSupervisorEvaluation'), { ...input, id })),

  review: async (id: number, comment: string, attachToEvaluation: boolean): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('ReviewPlacement'), { id, comment, attachToEvaluation })),
}

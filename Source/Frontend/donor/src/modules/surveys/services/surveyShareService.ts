import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  ShareDonor, ShareGroup, SharedSurveyOpened, SharedSurveySummary, SurveyShareInput, SurveySharePickerQuery, SurveyShared, SurveyTokenInput,
} from '../types/Survey.types'

const route = (action: string) => apiPath('donor', 'SurveyShare', action)

/**
 * The survey sharing calls of the Donor API (`SurveyShareController`, phase 5 slice C): the Send Survey pickers and the share (Admin), the
 * anonymous `Resolve` of a survey link (only the survey and organisation names, one generic message for any link that is not valid) and `Open`
 * for the recipient donor. The token travels in the body. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const surveyShareService = {
  /** One page of the organisation's donors not yet sent the survey (search the name). */
  donors: async (query: SurveySharePickerQuery): Promise<ApiResult<PagedResult<ShareDonor>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ShareDonor>>>(route('GetDonors'), { params: query })),

  /** One page of the organisation's groups not yet sent the survey (search the name). */
  groups: async (query: SurveySharePickerQuery): Promise<ApiResult<PagedResult<ShareGroup>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ShareGroup>>>(route('GetGroups'), { params: query })),

  /** Sends the survey to the chosen donors and the members of the chosen groups (201 shared, 200 when nobody is new). */
  share: async (input: SurveyShareInput): Promise<ApiResult<SurveyShared>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<SurveyShared>>(route('Share'), input)),

  /** The names of a survey link, before sign-in. */
  resolve: async (input: SurveyTokenInput): Promise<ApiResult<SharedSurveySummary>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<SharedSurveySummary>>(route('Resolve'), input, { skipAuthRedirect: true })),

  /** Opens a survey link for the signed-in recipient: the survey and event to answer. */
  open: async (input: SurveyTokenInput): Promise<ApiResult<SharedSurveyOpened>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<SharedSurveyOpened>>(route('Open'), input)),
}

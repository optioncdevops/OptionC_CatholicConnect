import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  RegistrationApproveInput, RegistrationDetail, RegistrationFamilyOption, RegistrationLink, RegistrationLinkInput, RegistrationQuery, RegistrationRejectInput, RegistrationRow,
} from '../types/Registration.types'

const route = (action: string) => apiPath('parish', 'Registration', action)

/**
 * The online registrations of the parish (Parish API, `RegistrationController`, feature 3): the list, the detail, the approval (the family or the member is
 * created), the rejection, the registration link and its switch, and the family picker of a member registration. The parish and the decider are never sent: the API takes them
 * from the token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const registrationService = {
  list: async (query: RegistrationQuery): Promise<ApiResult<PagedResult<RegistrationRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<RegistrationRow>>>(route('GetRegistrations'), { params: query })),

  get: async (id: number): Promise<ApiResult<RegistrationDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<RegistrationDetail>>(route('GetRegistration'), { params: { id } })),

  link: async (): Promise<ApiResult<RegistrationLink>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<RegistrationLink>>(route('GetRegistrationLink'))),

  searchFamilies: async (query: PageQuery): Promise<ApiResult<PagedResult<RegistrationFamilyOption>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<RegistrationFamilyOption>>>(route('SearchRegistrationFamilies'), { params: query })),

  /** Answers the id of the family created or joined. */
  approve: async (input: RegistrationApproveInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number>>(route('ApproveRegistration'), input)),

  reject: async (input: RegistrationRejectInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('RejectRegistration'), input)),

  /** Turns the public registration link on or off (the key stays the same). */
  setLink: async (input: RegistrationLinkInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SetRegistrationLink'), input)),
}

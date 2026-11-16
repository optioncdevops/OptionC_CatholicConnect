import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { FamilyRegistrationInput, MemberRegistrationInput, RegistrationForm } from '../types/PublicRegistration.types'

const route = (action: string) => apiPath('parish', 'PublicRegistration', action)

/**
 * The public online registration (Parish API, `PublicRegistrationController`, no sign-in, rate limited): the page of a registration key and the family and
 * member submissions. Nothing saved is read back. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const publicRegistrationService = {
  form: async (key: string): Promise<ApiResult<RegistrationForm>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<RegistrationForm>>(route('GetRegistrationForm'), { params: { key } })),

  registerFamily: async (input: FamilyRegistrationInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('RegisterFamily'), input)),

  registerMember: async (input: MemberRegistrationInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('RegisterMember'), input)),
}

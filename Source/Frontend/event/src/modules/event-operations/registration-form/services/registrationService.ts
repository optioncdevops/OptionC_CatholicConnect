import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  RegistrationEventPick,
  RegistrationEventPickQuery,
  RegistrationForm,
  RegistrationFormInput,
  RegistrationSettings,
  RegistrationSettingsInput,
} from '../types/Registration.types'

const route = (action: string) => apiPath('event', 'Registration', action)

/**
 * Registration (Event API, `RegistrationController`): the registration settings and the registration form (custom questions) of one event of the
 * signed-in user's parish. The event and the question ids travel in the query string and a save is JSON; the parish and the user are never sent.
 * Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const registrationService = {
  settings: async (eventId: number): Promise<ApiResult<RegistrationSettings>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<RegistrationSettings>>(route('GetRegistrationSettings'), { params: { eventId } })),

  saveSettings: async (eventId: number, input: RegistrationSettingsInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveRegistrationSettings'), input, { params: { eventId } })),

  form: async (eventId: number): Promise<ApiResult<RegistrationForm>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<RegistrationForm>>(route('GetRegistrationForm'), { params: { eventId } })),

  /** Saves the whole form: the questions in their order; a question not sent is removed. */
  saveForm: async (eventId: number, input: RegistrationFormInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveRegistrationForm'), input, { params: { eventId } })),

  removeQuestion: async (eventId: number, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteRegistrationQuestion'), { params: { eventId, id } })),

  /** One page of the events of the parish for the event picker (`Event/GetEvents`). */
  events: async (query: RegistrationEventPickQuery): Promise<ApiResult<PagedResult<RegistrationEventPick>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<RegistrationEventPick>>>(apiPath('event', 'Event', 'GetEvents'), { params: query })),
}

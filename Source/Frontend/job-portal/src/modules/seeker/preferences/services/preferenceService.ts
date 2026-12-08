import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { PreferencePlace, PreferencePlaceQuery, PreferencesInput, SeekerPreferences } from '../types/Preference.types'

const route = (action: string) => apiPath('jobPortal', 'Preference', action)

/**
 * The signed-in Job Seeker's job preferences (Job Portal API, `PreferenceController`, Job Seeker accounts only; the account is the token's): the
 * preferences with their options, the place search of Places I Would Work (paged on the server) and the save of the whole set.
 */
export const preferenceService = {
  get: async (): Promise<ApiResult<SeekerPreferences>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SeekerPreferences>>(route('GetPreferences'))),

  /** One page of the live places of a kind whose name starts with the search, within a diocese when one is given. */
  places: async (query: PreferencePlaceQuery): Promise<ApiResult<PagedResult<PreferencePlace>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<PreferencePlace>>>(route('GetPreferencePlaces'), { params: query })),

  save: async (input: PreferencesInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number | null>>(route('SavePreferences'), input)),
}

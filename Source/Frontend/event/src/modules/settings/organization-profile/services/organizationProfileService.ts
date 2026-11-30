import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { OrganizationProfileDetail, OrganizationProfileInput, OrganizationProfileOptions } from '../types/OrganizationProfile.types'

const route = (action: string) => apiPath('event', 'OrganizationProfile', action)

/**
 * Organization profile (Event API, `OrganizationProfileController`): the one profile of the signed-in user's parish. The save is JSON; the country
 * travels in the query string of the options call. The parish is never sent: the API takes it from the token. Every method returns an
 * `ApiResult` with the API's message (rule F-11).
 */
export const organizationProfileService = {
  /** The stored profile, or one pre-filled from the parish when none is stored yet. */
  get: async (): Promise<ApiResult<OrganizationProfileDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<OrganizationProfileDetail>>(route('GetOrganizationProfile'))),

  /** The countries and the states of `countryId` (all states are left out when no country is given). */
  options: async (countryId?: number): Promise<ApiResult<OrganizationProfileOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<OrganizationProfileOptions>>(route('GetOrganizationProfileOptions'), { params: { countryId } })),

  /** Saves the profile (the API inserts or updates the row of the parish). */
  save: async (input: OrganizationProfileInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveOrganizationProfile'), input)),
}

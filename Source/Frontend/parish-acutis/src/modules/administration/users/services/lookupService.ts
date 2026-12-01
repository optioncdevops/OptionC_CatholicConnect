import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { Country, State } from '../types/User.types'

const route = (action: string) => apiPath('parishAcutis', 'Lookup', action)

/**
 * The country and state lists of the address fields (ParishAcutis API, `LookupController`; a signed-in user is enough). Both lists are
 * small and rarely change: the hooks cache them. A country without states answers an empty list.
 */
export const lookupService = {
  countries: async (): Promise<ApiResult<Country[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Country[]>>(route('GetCountries'))),

  states: async (countryId: number): Promise<ApiResult<State[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<State[]>>(route('GetStates'), { params: { countryId } })),
}

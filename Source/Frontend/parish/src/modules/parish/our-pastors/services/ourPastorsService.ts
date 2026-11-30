import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { PastorRow } from '../types/OurPastors.types'

/** Our Pastors (Parish API, `ParishProfileController.GetPastors`, feature 101): the current pastor and clergy of the signed-in user's parish. */
export const ourPastorsService = {
  list: async (): Promise<ApiResult<PastorRow[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PastorRow[]>>(apiPath('parish', 'ParishProfile', 'GetPastors'))),
}

import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { MyHousehold, MyHouseholdFamilies } from '../types/MyHousehold.types'

const route = (action: string) => apiPath('parish', 'MyHousehold', action)

/**
 * My Household (Parish API, `MyHouseholdController`, feature 313, script 882): the household of the signed-in member's family and, for the Head of Household,
 * its families with their members. Read only; no household or family is sent, the server finds them from the token. Every method returns an `ApiResult` with
 * the API's message (rule F-11).
 */
export const myHouseholdService = {
  /** The household of the member's family; `data` is null when the family is in no household. */
  get: async (): Promise<ApiResult<MyHousehold | null>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MyHousehold | null>>(route('GetMyHousehold'))),

  /** The families and their members; refused (403) for a member who is not the Head of Household. */
  families: async (): Promise<ApiResult<MyHouseholdFamilies>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MyHouseholdFamilies>>(route('GetMyHouseholdFamilies'))),
}

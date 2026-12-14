import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { RosaryData, RosaryGathering } from '../types/Rosary.types'

const route = (action: string) => apiPath('parish', 'Rosary', action)

/** The Rosary guide (Parish API, `RosaryController`, `RosaryGatheringController`): the mysteries of the four sets, the prayers and the parish's rosary gatherings. Every method returns an `ApiResult` with the API's message (rule F-11). */
export const rosaryService = {
  /** The mysteries and the prayers; the guide is built from them in the browser. */
  get: async (): Promise<ApiResult<RosaryData>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<RosaryData>>(route('GetRosary'))),

  /** The rosary gatherings of the parish. */
  getGatherings: async (): Promise<ApiResult<RosaryGathering[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<RosaryGathering[]>>(apiPath('parish', 'RosaryGathering', 'GetRosaryGatherings'))),
}

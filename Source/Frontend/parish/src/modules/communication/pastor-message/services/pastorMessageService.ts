import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { PastorMessage } from '../types/PastorMessage.types'

const route = (action: string) => apiPath('parish', 'PastorMessage', action)

/** Pastor message (Parish API, `PastorMessageController`, feature 91): the one current message of the parish (plain text, P56). */
export const pastorMessageService = {
  get: async (): Promise<ApiResult<PastorMessage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PastorMessage>>(route('GetPastorMessage'))),

  save: async (message: string): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('SavePastorMessage'), { message })),
}
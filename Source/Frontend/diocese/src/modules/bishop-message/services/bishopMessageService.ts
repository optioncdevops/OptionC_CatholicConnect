import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { BishopMessage, BishopMessageInput } from '../types/BishopMessage.types'

const route = (action: string) => apiPath('diocese', 'BishopMessage', action)

/**
 * The Bishop's Message of the signed-in user's diocese (Diocese API, `BishopMessageController`): one current message, plain text. The diocese and the author are never sent:
 * the API takes them from the token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const bishopMessageService = {
  /** The current message; a diocese with none yet answers an empty text (not a missing record). */
  get: async (): Promise<ApiResult<BishopMessage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<BishopMessage>>(route('GetMessage'))),

  /** Saves the message: the first one is added, later ones replace the current one. */
  save: async (input: BishopMessageInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveMessage'), input)),
}

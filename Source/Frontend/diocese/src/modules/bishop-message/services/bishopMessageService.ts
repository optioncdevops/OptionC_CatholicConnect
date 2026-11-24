import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { BishopMessage, BishopMessageHistoryQuery, BishopMessageInput, BishopMessageRestoreInput, BishopMessageVersion, BishopMessageVersionRow } from '../types/BishopMessage.types'

const route = (action: string) => apiPath('diocese', 'BishopMessage', action)

/**
 * The Bishop's Message of the signed-in user's diocese (Diocese API, `BishopMessageController`): one current message and its version history. The diocese and the author are
 * never sent: the API takes them from the token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const bishopMessageService = {
  /** The current message with its version; a diocese with none yet answers an empty text (not a missing record). */
  get: async (): Promise<ApiResult<BishopMessage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<BishopMessage>>(route('GetMessage'))),

  /** Saves the message: the first one is added, later ones replace the current one and write a version when the text changed. */
  save: async (input: BishopMessageInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveMessage'), input)),

  /** One page of the version history, newest first, filtered on the server (rule F-14). */
  history: async (query: BishopMessageHistoryQuery): Promise<ApiResult<PagedResult<BishopMessageVersionRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<BishopMessageVersionRow>>>(route('GetMessageHistory'), { params: query })),

  /** One saved version with its text. */
  version: async (versionNo: number): Promise<ApiResult<BishopMessageVersion>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<BishopMessageVersion>>(route('GetMessageVersion'), { params: { versionNo } })),

  /** Restores a version as a new version (needs Read/Write; 409 when another administrator saved a newer one). */
  restore: async (input: BishopMessageRestoreInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('RestoreMessageVersion'), input)),
}

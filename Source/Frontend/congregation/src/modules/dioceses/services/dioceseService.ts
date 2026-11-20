import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { PresenceDetail, PresenceQuery, PresenceSummary } from '../types/Diocese.types'

const route = (action: string) => apiPath('diocese', 'PortalPresence', action)

/**
 * The dioceses where the congregation is present, within the token's province (Diocese API, `PortalPresence`, README 10.2). Read only: the diocese owns the
 * presence and its agreement (RC14). Paged, sorted and searched on the server (rule F-14).
 */
export const dioceseService = {
  list: async (query: PresenceQuery): Promise<ApiResult<PagedResult<PresenceSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<PresenceSummary>>>(route('GetPresences'), { params: query })),

  /** One presence; a presence outside the token's scope is a 404. */
  get: async (id: number): Promise<ApiResult<PresenceDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PresenceDetail>>(route('GetPresence'), { params: { id } })),
}

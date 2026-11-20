import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { ParishLink, ParishOptions, ParishPresenceOption, ParishProposalInput, ParishQuery } from '../types/Parish.types'

const route = (controller: string, action: string) => apiPath('diocese', controller, action)

/** The largest page the API serves: the presences of one congregation within a province are far fewer. */
const PRESENCE_OPTION_PAGE_SIZE = 100

/**
 * The parishes the congregation serves in or is entrusted with (Diocese API, `PortalParish`, README 10.2). The diocese owns the links (RC14); the portal reads them
 * and proposes a new one, Pending until the diocese approves (RC19). Every method returns an `ApiResult` (rule F-11).
 */
export const parishService = {
  list: async (query: ParishQuery): Promise<ApiResult<PagedResult<ParishLink>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ParishLink>>>(route('PortalParish', 'GetParishes'), { params: query })),

  /** Proposes a Serves In or Entrusted link; the answer's data is the new id. */
  propose: async (input: ParishProposalInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('PortalParish', 'ProposeParish'), input)),

  /** At most 20 parishes of the presence's diocese whose name starts with `search` (the parish search of `PortalHouse/GetHouseOptions`). */
  parishOptions: async (presenceId: number, search: string | undefined): Promise<ApiResult<ParishOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ParishOptions>>(route('PortalHouse', 'GetHouseOptions'), { params: { presenceId, search } })),

  /** The dioceses of the scope for the Diocese filter and select (`PortalPresence/GetPresences`, one page of the largest size). */
  presenceOptions: async (): Promise<ApiResult<PagedResult<ParishPresenceOption>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ParishPresenceOption>>>(route('PortalPresence', 'GetPresences'), { params: { pageNumber: 1, pageSize: PRESENCE_OPTION_PAGE_SIZE, sortBy: 'diocese' } })),
}

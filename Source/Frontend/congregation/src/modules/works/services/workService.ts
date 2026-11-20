import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { WorkDetail, WorkFields, WorkOptions, WorkPresenceOption, WorkQuery, WorkSummary } from '../types/Work.types'

const route = (controller: string, action: string) => apiPath('diocese', controller, action)

/** The largest page the API serves: the presences of one congregation within a province are far fewer. */
const PRESENCE_OPTION_PAGE_SIZE = 100

/**
 * The works of the congregation (Diocese API, `PortalWork`, README 10.2; Provincial only). Lists are paged, sorted and searched on the server (rule F-14); every
 * method returns an `ApiResult` (rule F-11).
 */
export const workService = {
  list: async (query: WorkQuery): Promise<ApiResult<PagedResult<WorkSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<WorkSummary>>>(route('PortalWork', 'GetWorks'), { params: query })),

  get: async (id: number): Promise<ApiResult<WorkDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<WorkDetail>>(route('PortalWork', 'GetWork'), { params: { id } })),

  /** The work types and at most 20 parishes of the presence's diocese whose name starts with `search`. */
  options: async (presenceId: number | undefined, search: string | undefined): Promise<ApiResult<WorkOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<WorkOptions>>(route('PortalWork', 'GetWorkOptions'), { params: { presenceId, search } })),

  /** Adds a work to a presence; the answer's data is the new id. */
  create: async (presenceId: number, fields: WorkFields): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('PortalWork', 'SaveWork'), { ...fields, presenceId })),

  update: async (id: number, fields: WorkFields): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('PortalWork', 'UpdateWork'), { ...fields, id })),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('PortalWork', 'DeleteWork'), { params: { id } })),

  /** The dioceses of the scope for the Diocese filter and select (`PortalPresence/GetPresences`, one page of the largest size). */
  presenceOptions: async (): Promise<ApiResult<PagedResult<WorkPresenceOption>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<WorkPresenceOption>>>(route('PortalPresence', 'GetPresences'), { params: { pageNumber: 1, pageSize: PRESENCE_OPTION_PAGE_SIZE, sortBy: 'diocese' } })),
}

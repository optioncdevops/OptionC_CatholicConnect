import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { Novena, NovenaDayInput, NovenaJoinInput, NovenaQuery } from '../types/Novena.types'

const route = (action: string) => apiPath('parish', 'Novena', action)

/**
 * The Novenas of a member (Parish API, `NovenaController`): the novenas of the parish, joining one with a reminder and an intention, changing them, leaving,
 * and ticking a day of prayer. Ids travel in the body or the query string. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const novenaService = {
  /** One page of the novenas with the member's own join and checked days. */
  list: async (query: NovenaQuery): Promise<ApiResult<PagedResult<Novena>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<Novena>>>(route('GetNovenas'), { params: query })),

  /** Joins a novena with an optional reminder and intention. */
  join: async (input: NovenaJoinInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('JoinNovena'), input)),

  /** Changes the reminder and the intention of a joined novena. */
  updateJoin: async (input: NovenaJoinInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateNovenaJoin'), input)),

  /** Leaves a novena. */
  leave: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('LeaveNovena'), { params: { id } })),

  /** Toggles one day of a joined novena; the API refuses a future day with a message. */
  checkDay: async (input: NovenaDayInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(route('CheckNovenaDay'), input)),
}

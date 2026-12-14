import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { SacramentStatus, SacramentalRecord, SacramentalRecordMember, SacramentalRecordQuery } from '../types/SacramentalRecord.types'

const route = (action: string) => apiPath('parish', 'SacramentalRecord', action)

/**
 * Sacramental Records (Parish API, `SacramentalRecordController`, feature 302, phase 16 step B): the signed-in member's own register entries, or the whole
 * family's for its head (owner decision F4), from every parish. Who may be seen is decided by the server; the member filter only narrows it. Every method
 * returns an `ApiResult` with the API's message (rule F-11).
 */
export const sacramentalRecordService = {
  members: async (): Promise<ApiResult<SacramentalRecordMember[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SacramentalRecordMember[]>>(route('GetMySacramentalRecordMembers'))),

  records: async (query: SacramentalRecordQuery): Promise<ApiResult<SacramentalRecord[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SacramentalRecord[]>>(route('GetMySacramentalRecords'), { params: query })),

  /** Whether each viewable member has received Baptism, Holy Eucharist, Confirmation and Matrimony (script 860). */
  status: async (): Promise<ApiResult<SacramentStatus[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SacramentStatus[]>>(route('GetMySacramentStatus'))),
}

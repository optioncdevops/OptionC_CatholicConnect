import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { ArchivedMemberQuery, ArchivedMemberRow } from '../types/ArchivedMember.types'

const route = (action: string) => apiPath('parish', 'Member', action)

/**
 * Archived Users (Parish API, `MemberController`, feature 86 on the actions): the archived members of the signed-in user's parish. The list is
 * paged, searched and sorted on the server; a restore puts the member back on the Members screen. The parish is never sent: the API takes it
 * from the token. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const archivedMemberService = {
  list: async (query: ArchivedMemberQuery): Promise<ApiResult<PagedResult<ArchivedMemberRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ArchivedMemberRow>>>(route('GetArchivedMembers'), { params: query })),

  restore: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('RestoreMember'), null, { params: { id } })),
}

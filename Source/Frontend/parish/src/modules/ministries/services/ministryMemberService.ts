import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  MinistryKind, MinistryMember, MinistryMemberInput, MinistryMemberUpdateInput, MinistryPersonOption, MinistryPersonQuery,
} from '../types/Ministry.types'
import { MINISTRY_KINDS } from '../utils/ministryUtils'

const route = (kind: MinistryKind, action: string) => apiPath('parish', MINISTRY_KINDS[kind].controller, action)

/**
 * The members of the councils, associations and communities and their person picker (the member actions of the same controllers). A change is refused while
 * the ministry is inactive. Ids travel in the query string; a save is JSON. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const ministryMemberService = {
  list: async (kind: MinistryKind, ministryId: number): Promise<ApiResult<MinistryMember[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MinistryMember[]>>(route(kind, 'GetMinistryMembers'), { params: { ministryId } })),

  get: async (kind: MinistryKind, id: number): Promise<ApiResult<MinistryMember>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MinistryMember>>(route(kind, 'GetMinistryMember'), { params: { id } })),

  /** One page of the people of one type the parish may choose (members, religious men and women of the parish, pastors of the diocese). */
  searchPeople: async (kind: MinistryKind, query: MinistryPersonQuery): Promise<ApiResult<PagedResult<MinistryPersonOption>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MinistryPersonOption>>>(route(kind, 'SearchMinistryPeople'), { params: query })),

  /** Saves a new member; the answer's data is the new id (201). */
  create: async (kind: MinistryKind, input: MinistryMemberInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route(kind, 'SaveMinistryMember'), input)),

  update: async (kind: MinistryKind, input: MinistryMemberUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route(kind, 'UpdateMinistryMember'), input)),

  remove: async (kind: MinistryKind, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route(kind, 'DeleteMinistryMember'), { params: { id } })),
}

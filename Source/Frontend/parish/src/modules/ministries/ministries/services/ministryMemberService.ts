import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  MinistryKind, MinistryMember, MinistryMemberInput, MinistryMemberQuery, MinistryMemberUpdateInput, MinistryPersonOption, MinistryPersonQuery,
} from '../types/Ministry.types'
import { MINISTRY_KINDS } from '../utils/ministryUtils'

/** The Groups actions an office bearer uses instead (`MyMinistryController`, P64): the API checks the office bearer and takes the kind from the ministry. */
const GROUPS_ACTIONS: Readonly<Partial<Record<string, string>>> = Object.freeze({
  GetMinistryMembers: 'GetMyMinistryMembers',
  GetMinistryMember: 'GetMyMinistryMember',
  SearchMinistryPeople: 'SearchMyMinistryPeople',
  SaveMinistryMember: 'SaveMyMinistryMember',
  UpdateMinistryMember: 'UpdateMyMinistryMember',
  DeleteMinistryMember: 'DeleteMyMinistryMember',
})

const route = (kind: MinistryKind, action: string, viaGroups: boolean) =>
  (viaGroups ? apiPath('parish', 'MyMinistry', GROUPS_ACTIONS[action] ?? action) : apiPath('parish', MINISTRY_KINDS[kind].controller, action))

/**
 * The members of the councils, associations and communities and their person picker (the member actions of the same controllers, or with `viaGroups` the
 * Groups actions of an office bearer, P64; the person search then names the ministry). A change is refused while the ministry is inactive. Ids travel in
 * the query string; a save is JSON. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const ministryMemberService = {
  /** One page of the members of one ministry, searched and sorted on the server. */
  list: async (kind: MinistryKind, query: MinistryMemberQuery, viaGroups = false): Promise<ApiResult<PagedResult<MinistryMember>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MinistryMember>>>(route(kind, 'GetMinistryMembers', viaGroups), { params: query })),

  get: async (kind: MinistryKind, id: number, viaGroups = false): Promise<ApiResult<MinistryMember>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MinistryMember>>(route(kind, 'GetMinistryMember', viaGroups), { params: { id } })),

  /** One page of the people of one type the parish may choose (members, religious men and women of the parish, pastors of the diocese). */
  searchPeople: async (kind: MinistryKind, query: MinistryPersonQuery, viaGroups = false): Promise<ApiResult<PagedResult<MinistryPersonOption>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MinistryPersonOption>>>(route(kind, 'SearchMinistryPeople', viaGroups), { params: query })),

  /** Saves a new member; the answer's data is the new id (201). */
  create: async (kind: MinistryKind, input: MinistryMemberInput, viaGroups = false): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route(kind, 'SaveMinistryMember', viaGroups), input)),

  update: async (kind: MinistryKind, input: MinistryMemberUpdateInput, viaGroups = false): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route(kind, 'UpdateMinistryMember', viaGroups), input)),

  remove: async (kind: MinistryKind, id: number, viaGroups = false): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route(kind, 'DeleteMinistryMember', viaGroups), { params: { id } })),
}

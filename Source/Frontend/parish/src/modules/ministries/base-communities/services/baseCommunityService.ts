import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  BaseCommunity, BaseCommunityFamily, BaseCommunityFamilyQuery, BaseCommunityInput, BaseCommunityMember, BaseCommunityMemberQuery, BaseCommunityPresident, BaseCommunityQuery, BaseCommunityRow,
  BaseCommunityUpdateInput,
} from '../types/BaseCommunity.types'

const route = (action: string) => apiPath('parish', 'BaseCommunity', action)

/**
 * Base communities (Parish API, `BaseCommunityController`, feature 44): the base communities of the signed-in user's parish with their families, members and
 * president choices. The lists of communities, families and members are paged, searched and sorted on the server; ids travel in the query string; a save is JSON. The
 * parish is never sent. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const baseCommunityService = {
  list: async (query: BaseCommunityQuery): Promise<ApiResult<PagedResult<BaseCommunityRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<BaseCommunityRow>>>(route('GetBaseCommunities'), { params: query })),

  get: async (id: number): Promise<ApiResult<BaseCommunity>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<BaseCommunity>>(route('GetBaseCommunity'), { params: { id } })),

  /** One page of the live families of a community. */
  families: async (query: BaseCommunityFamilyQuery): Promise<ApiResult<PagedResult<BaseCommunityFamily>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<BaseCommunityFamily>>>(route('GetBaseCommunityFamilies'), { params: query })),

  /** One page of the members of the families of a community. */
  members: async (query: BaseCommunityMemberQuery): Promise<ApiResult<PagedResult<BaseCommunityMember>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<BaseCommunityMember>>>(route('GetBaseCommunityMembers'), { params: query })),

  /** The heads of the live families of a community: the president choices. */
  presidents: async (id: number): Promise<ApiResult<BaseCommunityPresident[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<BaseCommunityPresident[]>>(route('GetBaseCommunityPresidents'), { params: { id } })),

  /** Saves a new community; the answer's data is the new id (201). */
  create: async (input: BaseCommunityInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveBaseCommunity'), input)),

  update: async (input: BaseCommunityUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateBaseCommunity'), input)),

  /** Deletes a community; refused while families belong to it. */
  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteBaseCommunity'), { params: { id } })),
}

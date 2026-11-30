import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { MinistryGroup, MinistryGroupActivity, MinistryGroupMeeting, MinistryGroupMember, MinistryGroupSummary } from '../types/MinistryGroup.types'

const route = (action: string) => apiPath('diocese', 'MinistryGroup', action)

/**
 * The groups of the signed-in user (Diocese API, `MinistryGroupController`): the ministry bodies the user is an active member of, and the members, activities and minutes of one of
 * them. Nothing is written here. Every list is paged, sorted and searched on the server (rule F-14); the user is never sent, the API takes it from the token, and a group the user
 * does not belong to answers as not found. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const ministryGroupService = {
  list: async (query: PageQuery): Promise<ApiResult<PagedResult<MinistryGroupSummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MinistryGroupSummary>>>(route('GetMyGroups'), { params: query })),

  get: async (id: number): Promise<ApiResult<MinistryGroup>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MinistryGroup>>(route('GetGroup'), { params: { id } })),

  members: async (ministryId: number, query: PageQuery): Promise<ApiResult<PagedResult<MinistryGroupMember>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MinistryGroupMember>>>(route('GetGroupMembers'), { params: { ...query, ministryId } })),

  activities: async (ministryId: number, query: PageQuery): Promise<ApiResult<PagedResult<MinistryGroupActivity>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MinistryGroupActivity>>>(route('GetGroupActivities'), { params: { ...query, ministryId } })),

  meetings: async (ministryId: number, query: PageQuery): Promise<ApiResult<PagedResult<MinistryGroupMeeting>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MinistryGroupMeeting>>>(route('GetGroupMeetings'), { params: { ...query, ministryId } })),
}

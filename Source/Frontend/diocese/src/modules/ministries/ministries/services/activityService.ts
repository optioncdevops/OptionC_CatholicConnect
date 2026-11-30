import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { Activity, ActivityInput, ActivityOptions, ActivitySummary } from '../types/Activity.types'
import type { ActivityOwnerConfig } from '../utils/activityUtils'
import { ACTIVITY_FIELD_LIMITS } from '../validators/Activity.validator'

const route = (owner: ActivityOwnerConfig, action: string) => apiPath('diocese', owner.activityController, action)

/**
 * The activities of a ministry body or a program (Diocese API: `CouncilActivityController`, `CommissionActivityController`, `AssociationActivityController`,
 * `CommunityActivityController` and `ProgramActivityController`, one shared implementation behind them): the list is paged, sorted and searched
 * on the server (rule F-14), ids travel in the query string, the owner id travels in the query of a list and in the body of an add. Every method returns an `ApiResult` with the
 * API's message (rule F-11).
 */
export const activityService = {
  list: async (owner: ActivityOwnerConfig, ownerId: number, query: PageQuery): Promise<ApiResult<PagedResult<ActivitySummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ActivitySummary>>>(route(owner, 'GetActivities'), { params: { ...query, ownerId } })),

  get: async (owner: ActivityOwnerConfig, id: number): Promise<ApiResult<Activity>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Activity>>(route(owner, 'GetActivity'), { params: { id } })),

  /** The owner's facts and the people matching `search` (at most the search page size) for the organizer select. */
  options: async (owner: ActivityOwnerConfig, ownerId: number, search: string): Promise<ApiResult<ActivityOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ActivityOptions>>(route(owner, 'GetActivityOptions'), { params: { ownerId, search: search === '' ? undefined : search, pageSize: ACTIVITY_FIELD_LIMITS.searchRows } })),

  /** Adds an activity to the owner; the answer's data is the new id. */
  create: async (owner: ActivityOwnerConfig, ownerId: number, input: ActivityInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route(owner, 'SaveActivity'), { ...input, ownerId })),

  update: async (owner: ActivityOwnerConfig, id: number, input: ActivityInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route(owner, 'UpdateActivity'), { ...input, id })),

  remove: async (owner: ActivityOwnerConfig, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route(owner, 'DeleteActivity'), { params: { id } })),
}

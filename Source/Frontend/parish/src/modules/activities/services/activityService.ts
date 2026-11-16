import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  Activity, ActivityCalendarRow, ActivityInput, ActivityKind, ActivityOptions, ActivityQuery, ActivityRow, ActivityUpdateInput,
} from '../types/Activity.types'
import { ACTIVITY_PARENTS } from '../utils/activityUtils'

const route = (kind: ActivityKind, action: string) => apiPath('parish', ACTIVITY_PARENTS[kind].controller, action)

/**
 * Activities (Parish API, `ActivityController` (church, feature 98, and the calendar), `CouncilActivityController`, `AssociationActivityController`,
 * `CommunityActivityController`, `BaseCommunityActivityController`, `ProgramActivityController` over `ActivityControllerBase`): one controller per parent
 * kind, so the right is the parent page's (decision P44). A list is paged, searched and sorted on the server; ids travel in the query string; a save is JSON.
 * The parish is never sent. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const activityService = {
  list: async (kind: ActivityKind, query: ActivityQuery): Promise<ApiResult<PagedResult<ActivityRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ActivityRow>>>(route(kind, 'GetActivities'), { params: query })),

  get: async (kind: ActivityKind, id: number): Promise<ApiResult<Activity>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Activity>>(route(kind, 'GetActivity'), { params: { id } })),

  /** The parent (name, establishment date, status) and the Headed By choices. */
  options: async (kind: ActivityKind, parentId: number | undefined): Promise<ApiResult<ActivityOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ActivityOptions>>(route(kind, 'GetActivityOptions'), { params: { parentId } })),

  /** The activities of every kind between two days (`yyyy-MM-dd`, at most 62 days; the Activities right). */
  calendar: async (fromDate: string, toDate: string): Promise<ApiResult<ActivityCalendarRow[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ActivityCalendarRow[]>>(route('church', 'GetActivityCalendar'), { params: { fromDate, toDate } })),

  /** Saves a new activity; the answer's data is the new id (201). */
  create: async (kind: ActivityKind, input: ActivityInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route(kind, 'SaveActivity'), input)),

  update: async (kind: ActivityKind, input: ActivityUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route(kind, 'UpdateActivity'), input)),

  remove: async (kind: ActivityKind, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route(kind, 'DeleteActivity'), { params: { id } })),
}

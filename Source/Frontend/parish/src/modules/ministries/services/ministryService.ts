import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  Ministry, MinistryInput, MinistryKind, MinistryOptions, MinistryQuery, MinistryRow, MinistryUpdateInput,
} from '../types/Ministry.types'
import { MINISTRY_KINDS } from '../utils/ministryUtils'

const route = (kind: MinistryKind, action: string) => apiPath('parish', MINISTRY_KINDS[kind].controller, action)

/**
 * Councils, associations and communities (Parish API, `CouncilController`, `AssociationController`, `CommunityController` over `MinistryControllerBase`,
 * features 40, 42, 43): one controller per page, so the right is the page's feature and the kind is the controller's. The list is paged, searched and sorted
 * on the server; ids travel in the query string; a save is JSON. The parish is never sent. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const ministryService = {
  list: async (kind: MinistryKind, query: MinistryQuery): Promise<ApiResult<PagedResult<MinistryRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MinistryRow>>>(route(kind, 'GetMinistries'), { params: query })),

  get: async (kind: MinistryKind, id: number): Promise<ApiResult<Ministry>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Ministry>>(route(kind, 'GetMinistry'), { params: { id } })),

  options: async (kind: MinistryKind): Promise<ApiResult<MinistryOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MinistryOptions>>(route(kind, 'GetMinistryOptions'))),

  /** Saves a new ministry of the kind; the answer's data is the new id (201). */
  create: async (kind: MinistryKind, input: MinistryInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route(kind, 'SaveMinistry'), input)),

  update: async (kind: MinistryKind, input: MinistryUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route(kind, 'UpdateMinistry'), input)),

  /** Deletes the ministry with its members. */
  remove: async (kind: MinistryKind, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route(kind, 'DeleteMinistry'), { params: { id } })),
}

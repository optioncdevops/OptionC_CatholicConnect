import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  Ministry, MinistryInput, MinistryKind, MinistryOptions, MinistryQuery, MinistryRow, MinistryUpdateInput,
} from '../types/Ministry.types'
import { MINISTRY_KINDS } from '../utils/ministryUtils'

/** The Groups actions an office bearer uses instead (`MyMinistryController`, P64): the API checks the office bearer and takes the kind from the ministry. */
const GROUPS_ACTIONS: Readonly<Partial<Record<string, string>>> = Object.freeze({
  GetMinistry: 'GetMyMinistryForEdit',
  GetMinistryOptions: 'GetMyMinistryOptions',
  UpdateMinistry: 'UpdateMyMinistry',
})

const route = (kind: MinistryKind, action: string, viaGroups = false) =>
  (viaGroups ? apiPath('parish', 'MyMinistry', GROUPS_ACTIONS[action] ?? action) : apiPath('parish', MINISTRY_KINDS[kind].controller, action))

/**
 * Councils, associations and communities (Parish API, `CouncilController`, `AssociationController`, `CommunityController` over `MinistryControllerBase`,
 * features 40, 42, 43): one controller per page, so the right is the page's feature and the kind is the controller's. The list is paged, searched and sorted
 * on the server; ids travel in the query string; a save is JSON. The parish is never sent. With `viaGroups` the read, the options and the update go to the
 * Groups actions of an office bearer (P64). Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const ministryService = {
  list: async (kind: MinistryKind, query: MinistryQuery): Promise<ApiResult<PagedResult<MinistryRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MinistryRow>>>(route(kind, 'GetMinistries'), { params: query })),

  get: async (kind: MinistryKind, id: number, viaGroups = false): Promise<ApiResult<Ministry>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Ministry>>(route(kind, 'GetMinistry', viaGroups), { params: { id } })),

  options: async (kind: MinistryKind, viaGroups = false): Promise<ApiResult<MinistryOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MinistryOptions>>(route(kind, 'GetMinistryOptions', viaGroups))),

  /** Saves a new ministry of the kind; the answer's data is the new id (201). */
  create: async (kind: MinistryKind, input: MinistryInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route(kind, 'SaveMinistry'), input)),

  update: async (kind: MinistryKind, input: MinistryUpdateInput, viaGroups = false): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route(kind, 'UpdateMinistry', viaGroups), input)),

  /** Deletes the ministry with its members. */
  remove: async (kind: MinistryKind, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route(kind, 'DeleteMinistry'), { params: { id } })),
}

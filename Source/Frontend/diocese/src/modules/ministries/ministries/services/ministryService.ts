import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { AssociationProcess, AssociationProcessInput, Ministry, MinistryInput, MinistryOptions, MinistryOverviewQuery, MinistryOverviewRow, MinistrySummary } from '../types/Ministry.types'
import type { MinistryKindConfig } from '../utils/ministryUtils'
import { MINISTRY_FIELD_LIMITS } from '../validators/Ministry.validator'

const route = (kind: MinistryKindConfig, action: string) => apiPath('diocese', kind.controller, action)

const processRoute = (action: string) => apiPath('diocese', 'AssociationProcess', action)

/**
 * The ministry bodies of the signed-in user's diocese (Diocese API: `CouncilController`, `CommissionController`, `AssociationController`, `CommunityController`, one shared
 * implementation behind them): the list is paged, sorted and searched on the server (rule F-14), ids travel in the query string, and the member list travels with the body of a
 * save. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const ministryService = {
  list: async (kind: MinistryKindConfig, query: PageQuery): Promise<ApiResult<PagedResult<MinistrySummary>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MinistrySummary>>>(route(kind, kind.actions.list), { params: query })),

  get: async (kind: MinistryKindConfig, id: number): Promise<ApiResult<Ministry>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Ministry>>(route(kind, kind.actions.get), { params: { id } })),

  /** The management roles and the people matching `search` (at most the search page size) for the member dialog. */
  options: async (kind: MinistryKindConfig, search: string): Promise<ApiResult<MinistryOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MinistryOptions>>(route(kind, kind.actions.options), { params: { search: search === '' ? undefined : search, pageSize: MINISTRY_FIELD_LIMITS.searchRows } })),

  /** Adds a body with its members; the answer's data is the new id. */
  create: async (kind: MinistryKindConfig, input: MinistryInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route(kind, kind.actions.save), input)),

  update: async (kind: MinistryKindConfig, id: number, input: MinistryInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route(kind, kind.actions.update), { ...input, id })),

  remove: async (kind: MinistryKindConfig, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route(kind, kind.actions.remove), { params: { id } })),
}

/** The process tracking of an association (Diocese API, `AssociationProcessController`): each call changes one process at once, nothing waits for the association form's Save. */
export const associationProcessService = {
  list: async (associationId: number): Promise<ApiResult<AssociationProcess[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AssociationProcess[]>>(processRoute('GetAssociationProcesses'), { params: { associationId } })),

  create: async (associationId: number, input: AssociationProcessInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(processRoute('SaveAssociationProcess'), { ...input, associationId })),

  update: async (associationId: number, id: number, input: AssociationProcessInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(processRoute('UpdateAssociationProcess'), { ...input, associationId, id })),

  /** Makes the process the association's active one; the others are switched off by the server. */
  activate: async (associationId: number, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(processRoute('ActivateAssociationProcess'), { associationId, id })),

  deactivate: async (associationId: number, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(processRoute('DeactivateAssociationProcess'), { associationId, id })),

  /** Deletes a process; the active one is refused by the server (422). */
  remove: async (associationId: number, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(processRoute('DeleteAssociationProcess'), { params: { associationId, id } })),
}

/** The "Ministries" page (Diocese API, `MinistryOverviewController`, feature 50): every body of the diocese, paged, sorted, searched and filtered by kind on the server. */
export const ministryOverviewService = {
  list: async (query: MinistryOverviewQuery): Promise<ApiResult<PagedResult<MinistryOverviewRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MinistryOverviewRow>>>(apiPath('diocese', 'MinistryOverview', 'GetMinistryOverview'), { params: query })),
}

import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { Membership, MembershipQuery, MembershipRespondInput } from '../types/Membership.types'

const route = (action: string) => apiPath('donor', 'Membership', action)

/**
 * The signed-in donor's organisations (Donor API, `MembershipController`, Donor only; the donor is the token's user): the referred
 * organisations and the open invitations, paged, sorted (`name`, `id`, `date`) and searched on the server (rule F-14), and the answer to an
 * invitation. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const membershipService = {
  list: async (query: MembershipQuery): Promise<ApiResult<PagedResult<Membership>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<Membership>>>(route('GetList'), { params: query })),

  /** Joins (accept) or rejects the signed-in donor's own invitation to an organisation. */
  respond: async (input: MembershipRespondInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('Respond'), input)),
}

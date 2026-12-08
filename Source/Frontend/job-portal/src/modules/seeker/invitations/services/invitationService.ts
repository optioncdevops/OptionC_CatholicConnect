import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { BlockedEmployerQuery, BlockedEmployerRow, EmployerBlockInput, InvitationDeclineInput, MyInvitationQuery, MyInvitationRow } from '../types/Invitation.types'

const route = (action: string) => apiPath('jobPortal', 'Invitation', action)

/**
 * The invitations of the signed-in Job Seeker (Job Portal API, `InvitationController`, Job Seeker accounts only; the account is the token's, PHASE.md
 * JP7 T5): the invitations received (reading them marks the invitation notices read), Not Interested with an optional block, the blocked employers and
 * Unblock. Another person's invitation answers 404.
 */
export const invitationService = {
  /** One page of the invitations received, newest first. */
  list: async (query: MyInvitationQuery): Promise<ApiResult<PagedResult<MyInvitationRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<MyInvitationRow>>>(route('GetMyInvitations'), { params: query })),

  /** Answers a Pending invitation Not Interested, optionally blocking the employer; 409 when it can no longer be changed. */
  decline: async (input: InvitationDeclineInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number | null>>(route('DeclineInvitation'), input)),

  /** One page of the blocked employers, newest first. */
  blocked: async (query: BlockedEmployerQuery): Promise<ApiResult<PagedResult<BlockedEmployerRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<BlockedEmployerRow>>>(route('GetBlockedEmployers'), { params: query })),

  /** Removes a block; 404 when there is none. */
  unblock: async (input: EmployerBlockInput): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<number | null>>(route('UnblockEmployer'), input)),
}

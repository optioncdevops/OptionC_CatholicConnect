import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  CommitmentDeleteTarget, CommitmentEventOption, CommitmentListQuery, CommitmentPage, PledgeForm, PledgeInput, PledgeSaved,
} from '../types/Commitment.types'

const route = (action: string) => apiPath('donor', 'Commitment', action)

/**
 * The signed-in donor's own pledges (Donor API, `CommitmentController`, Donor only; the donor is always the token's user). My Commitments is
 * paged and sorted on the server (rule F-14); ids travel in the query string of GET and DELETE. Every method returns an `ApiResult` with the
 * API's message (rule F-11).
 */
export const commitmentService = {
  /** My Commitments: the open item pledges and the unpaid money pledges; `sortBy` `date` (default, newest first) / `event`. */
  mine: async (query: CommitmentListQuery): Promise<ApiResult<CommitmentPage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CommitmentPage>>(route('GetMine'), { params: query })),

  /** The fund-raising events of the caller's organisations, newest start first, returned whole. */
  eventPicker: async (): Promise<ApiResult<CommitmentEventOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<CommitmentEventOption[]>>(route('GetEventPicker'))),

  /** The event, its offered items with the caller's open pledges, and the caller's joined groups. */
  pledgeForm: async (eventId: number): Promise<ApiResult<PledgeForm>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PledgeForm>>(route('GetPledgeForm'), { params: { eventId } })),

  /** Saves the caller's pledges of an event: a line per shown item (quantity 0 removes the open pledge of the item). */
  savePledges: async (input: PledgeInput): Promise<ApiResult<PledgeSaved>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<PledgeSaved>>(route('SavePledges'), input)),

  /** Deletes one of the caller's pledges: an open item pledge (`commitmentId`) or an unpaid money pledge (`donationId`). */
  remove: async (target: CommitmentDeleteTarget): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteMine'), { params: target })),
}

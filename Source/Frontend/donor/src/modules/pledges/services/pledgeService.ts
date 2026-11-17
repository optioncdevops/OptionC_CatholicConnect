import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  PledgeConfirmInput, PledgeConfirmRouteState, PledgeConfirmation, PledgeConfirmed, PledgeEventOption, PledgeListQuery, PledgePage, PledgeStatusPage,
  PledgeStatusQuery,
} from '../types/Pledge.types'

const pledgeRoute = (action: string) => apiPath('donor', 'Pledge', action)
const eventRoute = (action: string) => apiPath('donor', 'Event', action)
const donorRoute = (action: string) => apiPath('donor', 'Donor', action)

/**
 * The pledges of the signed-in Admin's organisation (Donor API, `PledgeController`, Admin only; the organisation is the token's). The two
 * lists are paged and sorted on the server (rule F-14); ids travel in the query string of GET. Every method returns an `ApiResult` with the
 * API's message (rule F-11), except `donorPhoto` and `eventImage`, which are the image files themselves.
 */
export const pledgeService = {
  /** The Pledges tab: open item pledges and money pledges; `sortBy` `event` (default) / `donor` / `date`. */
  list: async (query: PledgeListQuery): Promise<ApiResult<PledgePage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PledgePage>>(pledgeRoute('GetList'), { params: query })),

  /** The Pledge Status tab: per item, the committed, received and still expected quantities. */
  status: async (query: PledgeStatusQuery): Promise<ApiResult<PledgeStatusPage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PledgeStatusPage>>(pledgeRoute('GetStatus'), { params: query })),

  /** Confirm Donation: the donor, the event, the donor's open pledges of the type on the event and the receivers. */
  confirmation: async (query: PledgeConfirmRouteState): Promise<ApiResult<PledgeConfirmation>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PledgeConfirmation>>(pledgeRoute('GetConfirmation'), { params: query })),

  /** Records the receipts of the pledges given a received quantity (one transaction). */
  confirm: async (input: PledgeConfirmInput): Promise<ApiResult<PledgeConfirmed>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<PledgeConfirmed>>(pledgeRoute('Confirm'), input)),

  /** The organisation's fund-raising events, deleted ones included (the Event filter of both tabs). */
  eventPicker: async (): Promise<ApiResult<PledgeEventOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PledgeEventOption[]>>(eventRoute('GetPicker'), { params: { includeDeleted: true } })),

  /** A donor's photo (it needs the bearer token, so an `<img src>` cannot fetch it); a donor without a photo is a 404. */
  donorPhoto: async (donorId: number): Promise<Blob> =>
    await httpClient.get<Blob>(donorRoute('GetPhoto'), { params: { donorId }, responseType: 'blob', skipRetry: true }),

  /** An image of an event (it needs the bearer token). */
  eventImage: async (eventId: number, imageId: number): Promise<Blob> =>
    await httpClient.get<Blob>(eventRoute('GetImage'), { params: { eventId, imageId }, responseType: 'blob', skipRetry: true }),
}

import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { DashboardData, DashboardFilter } from '../types/Dashboard.types'

const route = (action: string) => apiPath('event', 'Dashboard', action)

/**
 * Dashboard (Event API, `DashboardController`): every figure of the Dashboard page in one call. The parish is the signed-in user's; nothing is sent. The answer carries
 * the API's message (rule F-11). `completeTask` marks a task of the dashboard widget completed through the Checklist API (the right and the event rules are that API's).
 */
export const dashboardService = {
  /** The figures; with a month filter (year and month together) only the events that start in that month. */
  get: async (filter: DashboardFilter): Promise<ApiResult<DashboardData>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DashboardData>>(route('GetDashboard'), { params: filter })),

  /** The cover image of an event card as an image file (it needs the bearer token, so it is fetched as a blob). */
  eventImage: async (eventId: number, imageId: number): Promise<Blob> =>
    await httpClient.get<Blob>(apiPath('event', 'EventFile', 'GetEventImage'), { params: { eventId, imageId }, responseType: 'blob' }),

  /** The logo of a sponsor shown on an event card, as an image file. */
  sponsorLogo: async (eventId: number, id: number): Promise<Blob> =>
    await httpClient.get<Blob>(apiPath('event', 'Sponsor', 'GetSponsorLogo'), { params: { eventId, id }, responseType: 'blob' }),

  /** The photo of a speaker shown on an event card, as an image file. */
  speakerPhoto: async (eventId: number, id: number): Promise<Blob> =>
    await httpClient.get<Blob>(apiPath('event', 'Speaker', 'GetSpeakerLogo'), { params: { eventId, id }, responseType: 'blob' }),

  completeTask: async (eventId: number, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(apiPath('event', 'Checklist', 'SetTaskCompleted'), undefined, { params: { eventId, id, isCompleted: true } })),
}

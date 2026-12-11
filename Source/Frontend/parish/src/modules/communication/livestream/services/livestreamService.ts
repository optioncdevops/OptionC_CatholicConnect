import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { AdorationData, AdorationSignUpInput, LivestreamData, LivestreamReminder, VideoProgressInput } from '../types/Livestream.types'

/**
 * The Livestream & Videos tab of a member (Parish API, `LivestreamController`, `VideoController`, `AdorationController`): the broadcasts, the recorded homilies,
 * the faith formation videos with the member's progress, and the hours of Eucharistic Adoration. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const livestreamService = {
  /** The featured broadcast, the upcoming ones, the homilies and the videos. */
  getLivestream: async (): Promise<ApiResult<LivestreamData>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LivestreamData>>(apiPath('parish', 'Livestream', 'GetLivestream'))),

  /** Records the member's progress on a video (1 watched, 2 continue watching). */
  saveVideoProgress: async (input: VideoProgressInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(apiPath('parish', 'Video', 'SaveVideoProgress'), input)),

  /** The hours of one adoration day (`yyyy-MM-dd`); the next planned day when no date is given. */
  getAdoration: async (date?: string): Promise<ApiResult<AdorationData>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AdorationData>>(apiPath('parish', 'Adoration', 'GetAdoration'), { params: date ? { date } : undefined })),

  /** Signs the member up for an hour; the API answers 409 when already signed up and 404 when the hour is gone. */
  signUpAdoration: async (input: AdorationSignUpInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(apiPath('parish', 'Adoration', 'SignUpAdoration'), input)),

  /** Cancels the member's sign-up for an hour. */
  cancelAdoration: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(apiPath('parish', 'Adoration', 'CancelAdoration'), { params: { id } })),

  /** Whether the member asked to be told when a broadcast goes live. */
  getReminder: async (): Promise<ApiResult<LivestreamReminder>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LivestreamReminder>>(apiPath('parish', 'LivestreamReminder', 'GetLivestreamReminder'))),

  /** Turns the go-live reminder on or off; the API answers the saved state. */
  saveReminder: async (input: LivestreamReminder): Promise<ApiResult<LivestreamReminder>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<LivestreamReminder>>(apiPath('parish', 'LivestreamReminder', 'SaveLivestreamReminder'), input)),
}

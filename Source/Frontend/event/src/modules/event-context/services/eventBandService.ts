import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'

/** What the event header shows: the name, the schedule in the event's own time zone (`yyyy-MM-dd`, `HH:mm`), the location and the status (`Event/GetEventById`). */
export interface EventBandData {
  name: string
  /** The description of the event (the share preview of Marketing shows it). */
  description: string
  startDate: string
  startTime: string
  endDate: string
  endTime: string
  timeZoneId: string
  locationName: string
  statusName: string
  isCompleted: boolean
  /** 0 Offline, 1 Online (the Live Streaming tab shows for an online event). */
  modeOfEvent: number
  /** A fund-raising event always shows the Donations tab. */
  isFundRaising: boolean
  /** The currency of every amount of the event (ISO 4217, `USD`). */
  currencyCode: string
}

/** The module switches of one event (`EventSetting/GetEventSetting`): which pages the event's tab row holds. */
export interface EventModuleSwitches {
  checklistEnabled: boolean
  budgetEnabled: boolean
  donationEnabled: boolean
  inKindGiftsEnabled: boolean
  registrationFormEnabled: boolean
  discountsEnabled: boolean
  sponsorsEnabled: boolean
  speakersEnabled: boolean
  photoGalleryEnabled: boolean
}

/** The calls of the event header: the event of an event page and its module switches. The parish and the user are never sent: the API takes them from the token. */
export const eventBandService = {
  get: async (eventId: number): Promise<ApiResult<EventBandData>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<EventBandData>>(apiPath('event', 'Event', 'GetEventById'), { params: { id: eventId } })),

  switches: async (eventId: number): Promise<ApiResult<EventModuleSwitches>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<EventModuleSwitches>>(apiPath('event', 'EventSetting', 'GetEventSetting'), { params: { eventId } })),
}

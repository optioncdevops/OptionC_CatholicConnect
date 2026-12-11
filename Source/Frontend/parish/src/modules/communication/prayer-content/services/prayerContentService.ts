import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type {
  AdorationHourInput, AdorationHourRow, ContentPeopleQuery, ContentPersonRow, RosaryGatheringInput, RosaryGatheringRow, LivestreamEventInput, LivestreamEventRow, ParishVideoInput, ParishVideoRow, PrayerContentQuery,
} from '../types/PrayerContent.types'
import type {
  DailyReadingInput, DailyReadingRow, LiturgicalDayInput, LiturgicalDayRow, NovenaInput, NovenaRow, ReadingPlanDetail, ReadingPlanInput, ReadingPlanRow, ResourceInput, ResourceRow,
} from '../types/PrayerContent.types'

const livestreamRoute = (action: string) => apiPath('parish', 'LivestreamEvent', action)
const videoRoute = (action: string) => apiPath('parish', 'ParishVideo', action)
const adorationRoute = (action: string) => apiPath('parish', 'AdorationHour', action)
const readingRoute = (action: string) => apiPath('parish', 'ParishDailyReading', action)
const planRoute = (action: string) => apiPath('parish', 'ParishReadingPlan', action)
const novenaRoute = (action: string) => apiPath('parish', 'ParishNovena', action)
const dayRoute = (action: string) => apiPath('parish', 'LiturgicalDay', action)
const resourceRoute = (action: string) => apiPath('parish', 'CatholicResource', action)
const gatheringRoute = (action: string) => apiPath('parish', 'ParishRosaryGathering', action)
const goLiveRoute = (action: string) => apiPath('parish', 'LivestreamGoLive', action)
const novenaMemberRoute = (action: string) => apiPath('parish', 'NovenaMember', action)
const adorerRoute = (action: string) => apiPath('parish', 'AdorationAdorer', action)

/**
 * The Prayer Content of the parish staff (Parish API, `LivestreamEventController`, `ParishVideoController`, `AdorationHourController`, `ParishDailyReadingController`, `ParishReadingPlanController`, `ParishNovenaController`, `LiturgicalDayController`, `CatholicResourceController`, feature Prayer Content):
 * the broadcasts, the videos and the adoration hours the member Livestream & Videos tab shows. The parish is the token's; ids travel in the query string, a save is JSON.
 * Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const prayerContentService = {
  /** One page of the broadcasts, searched and sorted on the server. */
  listEvents: async (query: PrayerContentQuery): Promise<ApiResult<PagedResult<LivestreamEventRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<LivestreamEventRow>>>(livestreamRoute('GetLivestreamEvents'), { params: query })),

  /** Adds (`id` 0, the data is the new id) or updates a broadcast. */
  saveEvent: async (input: LivestreamEventInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(livestreamRoute('SaveLivestreamEvent'), input)),

  removeEvent: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(livestreamRoute('DeleteLivestreamEvent'), { params: { id } })),

  /** One page of the videos. */
  listVideos: async (query: PrayerContentQuery): Promise<ApiResult<PagedResult<ParishVideoRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ParishVideoRow>>>(videoRoute('GetParishVideos'), { params: query })),

  /** Adds (`id` 0, the data is the new id) or updates a video. */
  saveVideo: async (input: ParishVideoInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(videoRoute('SaveParishVideo'), input)),

  removeVideo: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(videoRoute('DeleteParishVideo'), { params: { id } })),

  /** One page of the adoration hours. */
  listHours: async (query: PrayerContentQuery): Promise<ApiResult<PagedResult<AdorationHourRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<AdorationHourRow>>>(adorationRoute('GetAdorationHours'), { params: query })),

  /** Adds the missing hours of a range (`id` 0, the data is how many were added; 409 when all exist) or moves one hour. */
  saveHour: async (input: AdorationHourInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(adorationRoute('SaveAdorationHour'), input)),

  removeHour: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(adorationRoute('DeleteAdorationHour'), { params: { id } })),

  /** One page of the daily readings. */
  listReadings: async (query: PrayerContentQuery): Promise<ApiResult<PagedResult<DailyReadingRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<DailyReadingRow>>>(readingRoute('GetParishDailyReadings'), { params: query })),

  /** Adds (`id` 0, the data is the new id) or updates a daily reading. */
  saveReading: async (input: DailyReadingInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(readingRoute('SaveParishDailyReading'), input)),

  removeReading: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(readingRoute('DeleteParishDailyReading'), { params: { id } })),

  /** One page of the reading plans. */
  listPlans: async (query: PrayerContentQuery): Promise<ApiResult<PagedResult<ReadingPlanRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ReadingPlanRow>>>(planRoute('GetParishReadingPlans'), { params: query })),

  /** Adds (`id` 0, the data is the new id) or updates a reading plan. */
  savePlan: async (input: ReadingPlanInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(planRoute('SaveParishReadingPlan'), input)),

  removePlan: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(planRoute('DeleteParishReadingPlan'), { params: { id } })),

  /** One reading plan with its passages, for the Edit dialog. */
  getPlan: async (id: number): Promise<ApiResult<ReadingPlanDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ReadingPlanDetail>>(planRoute('GetParishReadingPlan'), { params: { id } })),

  /** One page of the novenas. */
  listNovenas: async (query: PrayerContentQuery): Promise<ApiResult<PagedResult<NovenaRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<NovenaRow>>>(novenaRoute('GetParishNovenas'), { params: query })),

  /** Adds (`id` 0, the data is the new id) or updates a novena. */
  saveNovena: async (input: NovenaInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(novenaRoute('SaveParishNovena'), input)),

  removeNovena: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(novenaRoute('DeleteParishNovena'), { params: { id } })),

  /** One page of the liturgical days. */
  listDays: async (query: PrayerContentQuery): Promise<ApiResult<PagedResult<LiturgicalDayRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<LiturgicalDayRow>>>(dayRoute('GetLiturgicalDays'), { params: query })),

  /** Adds (`id` 0, the data is the new id) or updates a liturgical day. */
  saveDay: async (input: LiturgicalDayInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(dayRoute('SaveLiturgicalDay'), input)),

  removeDay: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(dayRoute('DeleteLiturgicalDay'), { params: { id } })),

  /** One page of the resources. */
  listResources: async (query: PrayerContentQuery): Promise<ApiResult<PagedResult<ResourceRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ResourceRow>>>(resourceRoute('GetCatholicResources'), { params: query })),

  /** Adds (`id` 0, the data is the new id) or updates a resource. */
  saveResource: async (input: ResourceInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(resourceRoute('SaveCatholicResource'), input)),

  removeResource: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(resourceRoute('DeleteCatholicResource'), { params: { id } })),

  /** Sends the file of a resource (a PDF or a picture of at most 10 MB); it replaces the stored one. */
  uploadResourceFile: async (id: number, file: File): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(resourceRoute('UploadCatholicResourceFile'), toFormData({ id, file }))),

  /** Removes the file of a resource. */
  removeResourceFile: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(resourceRoute('DeleteCatholicResourceFile'), { params: { id } })),

  /** One page of the rosary gatherings. */
  listGatherings: async (query: PrayerContentQuery): Promise<ApiResult<PagedResult<RosaryGatheringRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<RosaryGatheringRow>>>(gatheringRoute('GetParishRosaryGatherings'), { params: query })),

  /** Adds (`id` 0, the data is the new id) or updates a rosary gathering. */
  saveGathering: async (input: RosaryGatheringInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(gatheringRoute('SaveParishRosaryGathering'), input)),

  removeGathering: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(gatheringRoute('DeleteParishRosaryGathering'), { params: { id } })),

  /** Tells the members who asked to be told that the broadcast is live (the data is how many were notified); 404 when it is gone, 409 when already announced. */
  goLive: async (id: number): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(goLiveRoute('GoLiveLivestream'), null, { params: { id } })),

  /** One page of the members of a novena. */
  listNovenaMembers: async (query: ContentPeopleQuery): Promise<ApiResult<PagedResult<ContentPersonRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ContentPersonRow>>>(novenaMemberRoute('GetNovenaMembers'), { params: query })),

  /** One page of the adorers of an adoration hour. */
  listAdorers: async (query: ContentPeopleQuery): Promise<ApiResult<PagedResult<ContentPersonRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ContentPersonRow>>>(adorerRoute('GetAdorationAdorers'), { params: query })),
}

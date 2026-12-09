import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { DashboardEvent, DashboardEventQuery, DashboardLiturgyDay, DashboardLiturgyQuery, DashboardNewsItem, DashboardNewsQuery, DashboardPastorMessage } from '../types/Dashboard.types'

const eventRoute = (action: string) => apiPath('parish', 'ChurchEvent', action)
const newsRoute = (action: string) => apiPath('parish', 'News', action)
const pastorRoute = (action: string) => apiPath('parish', 'PastorMessage', action)
const liturgyRoute = (action: string) => apiPath('parish', 'LiturgyCalendar', action)

/**
 * The parish and liturgical content the dashboard shows next to the administrative figures: the upcoming events, the latest news, the pastor message and the liturgy calendar. Each call
 * reuses an existing action of its own controller (features 115, 114, 91 and 58), so the right check, the parish of the token and the visibility rules are those of the pages; each is its
 * own request, so one failure does not touch the others.
 */
export const dashboardContentService = {
  /** The first page of the events grid. */
  events: async (query: DashboardEventQuery): Promise<ApiResult<PagedResult<DashboardEvent>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<DashboardEvent>>>(eventRoute('GetEventList'), { params: query })),

  /** The first page of the news grid. */
  news: async (query: DashboardNewsQuery): Promise<ApiResult<PagedResult<DashboardNewsItem>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<DashboardNewsItem>>>(newsRoute('GetNewsList'), { params: query })),

  /** The one current pastor message (an empty text when none was saved). */
  pastorMessage: async (): Promise<ApiResult<DashboardPastorMessage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DashboardPastorMessage>>(pastorRoute('GetPastorMessage'))),

  /** The days of the liturgy calendar inside the range (at most 62 days). */
  liturgy: async (query: DashboardLiturgyQuery): Promise<ApiResult<DashboardLiturgyDay[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DashboardLiturgyDay[]>>(liturgyRoute('GetLiturgyCalendar'), { params: query })),
}

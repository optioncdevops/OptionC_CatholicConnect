import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { ApiError, httpClient } from '@app/config/httpClient'
import { toFormData } from '@app/utilities/multipart'
import type { BadgeEventPick, BadgeEventPickQuery, BadgePeopleQuery, BadgePeoplePage, BadgeTemplateInput, BadgeTemplateList, PrintBadgesInput } from '../types/Badge.types'

const route = (action: string) => apiPath('event', 'Badge', action)

/** The document actions answer `text/html` on success and the JSON envelope on a failure, so the request accepts both. */
const DOCUMENT_HEADERS = { Accept: 'text/html, application/json' }

/**
 * A failed blob request carries its JSON envelope as a blob; this reads it back so `errorMessage` can show the API's own message (rule F-11).
 * Any other failure is passed on unchanged.
 */
const readableFailure = async (error: unknown): Promise<unknown> => {
  if (!(error instanceof ApiError) || !(error.body instanceof Blob)) return error
  try {
    const body = JSON.parse(await error.body.text()) as { statusMessage?: unknown }
    const message = typeof body.statusMessage === 'string' && body.statusMessage.trim() ? body.statusMessage : error.message
    return new ApiError(error.status, message, body, error.traceId)
  } catch {
    return error
  }
}

/** Awaits a blob request and turns a blob-bodied failure into a readable one. */
const asBlob = async (request: Promise<Blob>): Promise<Blob> => {
  try {
    return await request
  } catch (error) {
    throw await readableFailure(error)
  }
}

/**
 * Badges (Event API, `BadgeController`): the people of the event who can get a badge, the badge templates and the printable document. The event and
 * the row ids travel in the query string (the print call carries the event in its body); a template save is multipart; the parish and the user are never
 * sent. The people list is paged on the server (rule F-14). Every method returns an `ApiResult` with the API's message (rule F-11), except the three that
 * return a file: `preview` and `print` (the `text/html` document) and `templateImage` (the background image).
 */
export const badgeService = {
  people: async (query: BadgePeopleQuery): Promise<ApiResult<BadgePeoplePage>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<BadgePeoplePage>>(route('GetBadgePeople'), { params: query })),

  templates: async (eventId: number): Promise<ApiResult<BadgeTemplateList>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<BadgeTemplateList>>(route('GetBadgeTemplates'), { params: { eventId } })),

  /** Saves a template (201); the answer's data is the new template id. A template is never edited. */
  saveTemplate: async (eventId: number, input: BadgeTemplateInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveBadgeTemplate'), toFormData({ ...input }), { params: { eventId } })),

  /** Deletes a custom template (a system template answers 409). */
  removeTemplate: async (eventId: number, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteBadgeTemplate'), { params: { eventId, id } })),

  /** The background image of a template (it needs the bearer token, so it is fetched as a blob); 404 when the template has none. */
  templateImage: async (eventId: number, id: number): Promise<Blob> =>
    await httpClient.get<Blob>(route('GetBadgeTemplateImage'), { params: { eventId, id }, responseType: 'blob' }),

  /** The printable document of one sample badge of a template (open to a Read Only role too), as a blob. */
  preview: (eventId: number, templateId: number): Promise<Blob> =>
    asBlob(httpClient.get<Blob>(route('PreviewBadge'), { params: { eventId, templateId }, responseType: 'blob', headers: DOCUMENT_HEADERS })),

  /** The printable document of the chosen people (1 to 200 keys) as a blob. */
  print: (input: PrintBadgesInput): Promise<Blob> =>
    asBlob(httpClient.post<Blob, PrintBadgesInput>(route('PrintBadges'), input, { responseType: 'blob', headers: DOCUMENT_HEADERS })),

  /** One page of the events of the parish for the event picker (`Event/GetEvents`). */
  events: async (query: BadgeEventPickQuery): Promise<ApiResult<PagedResult<BadgeEventPick>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<BadgeEventPick>>>(apiPath('event', 'Event', 'GetEvents'), { params: query })),
}

import { unwrapEnvelope, type ApiResponse, type ApiResult, type PageQuery, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  DonorEventCard, DonorEventDetail, DonorEventQuery, EventSettingRow, EventSettingSaveInput, EventSettingSaved, ShareByEmailInput, ShareEmailSaved, ShareGroupPicker,
  ShareLinkCreated, ShareToGroupsInput, ShareToGroupsResult, SocialChannel, UpcomingEvent, WishlistAdded,
} from '../types/DonorEvent.types'

const donorRoute = (action: string) => apiPath('donor', 'EventDonor', action)
const settingRoute = (action: string) => apiPath('donor', 'EventSetting', action)
const shareRoute = (action: string) => apiPath('donor', 'EventShare', action)
const wishlistRoute = (action: string) => apiPath('donor', 'Wishlist', action)

/**
 * The phase 4 event calls of the Donor API: the donor cards, details and images (`EventDonorController`; the details and the images also for
 * the Admin, read only), Upcoming Events and Event Settings (`EventSettingController`, Admin), the shares (`EventShareController`) and the
 * Interested button (`Wishlist/Add` of phase 3). The caller, his organisation and role come from the token; lists are paged on the server (rule
 * F-14). Every method returns an `ApiResult` with the API's message (rule F-11), except `image`, which is the image file itself.
 */
export const donorEventService = {
  /** One page of the event cards of the caller's organisations (`sortBy` `organization` / `name` / `start`). */
  cards: async (query: DonorEventQuery): Promise<ApiResult<PagedResult<DonorEventCard>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<DonorEventCard>>>(donorRoute('GetEvents'), { params: query })),

  /** The details of an event the caller may see, with its images. */
  details: async (eventId: number): Promise<ApiResult<DonorEventDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<DonorEventDetail>>(donorRoute('GetEventDetails'), { params: { eventId } })),

  /** An image of an event the caller may see (it needs the bearer token, so an `<img src>` cannot fetch it). */
  image: async (eventId: number, imageId: number): Promise<Blob> =>
    await httpClient.get<Blob>(donorRoute('GetImage'), { params: { eventId, imageId }, responseType: 'blob', skipRetry: true }),

  /** Interested: adds the event to My Wishlist ("Already Added To Wishlist." when it is there). */
  addToWishlist: async (eventId: number): Promise<ApiResult<WishlistAdded>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<WishlistAdded>>(wishlistRoute('Add'), { eventId })),

  /** A filled heart clicked: removes that row from My Wishlist (the answer has the same shape as Add). */
  removeFromWishlist: async (wishlistId: number): Promise<ApiResult<WishlistAdded>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<WishlistAdded>>(wishlistRoute('Remove'), { params: { wishlistId } })),

  /** One page of the upcoming fund-raising events of the Admin's organisation (`sortBy` `start` / `name`). */
  upcoming: async (query: PageQuery): Promise<ApiResult<PagedResult<UpcomingEvent>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<UpcomingEvent>>>(settingRoute('GetUpcoming'), { params: query })),

  /** One page of the Event Settings switches (`sortBy` `name` / `start`). */
  settings: async (query: PageQuery): Promise<ApiResult<PagedResult<EventSettingRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<EventSettingRow>>>(settingRoute('GetSettings'), { params: query })),

  /** Saves the switches of the changed events, all or nothing. */
  saveSettings: async (input: EventSettingSaveInput): Promise<ApiResult<EventSettingSaved>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<EventSettingSaved>>(settingRoute('SaveSettings'), input)),

  /** Creates a share link for Facebook (1) or Twitter (2); the answer carries the token. */
  createLink: async (eventId: number, channel: SocialChannel): Promise<ApiResult<ShareLinkCreated>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<ShareLinkCreated>>(shareRoute('CreateLink'), { eventId, channel })),

  /** Shares an event by e-mail (also Invite Donors of the Admin): one link per address; mail is off. */
  shareByEmail: async (input: ShareByEmailInput): Promise<ApiResult<ShareEmailSaved>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<ShareEmailSaved>>(shareRoute('ShareByEmail'), input)),

  /** The caller's joined groups of the event's organisation that do not have the event yet. */
  shareGroups: async (eventId: number): Promise<ApiResult<ShareGroupPicker>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ShareGroupPicker>>(shareRoute('GetGroups'), { params: { eventId } })),

  /** Shares an event in groups; the answer says per group whether it was new. */
  shareToGroups: async (input: ShareToGroupsInput): Promise<ApiResult<ShareToGroupsResult>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<ShareToGroupsResult>>(shareRoute('ShareToGroups'), input)),
}

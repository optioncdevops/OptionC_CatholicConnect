import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { Contact, ContactForm, ContactInput, ContactQuery, ParishUser } from '../types/Contact.types'

const route = (action: string) => apiPath('event', 'Contact', action)

/**
 * Contact Directory (Event API, `ContactController`): the contacts of the signed-in user's parish (not of an event) and its active users, read only.
 * The row ids travel in the query string and a save is JSON; the parish and the user are never sent. Both lists are paged, sorted (favourites first)
 * and searched on the server (rule F-14). Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const contactService = {
  list: async (query: ContactQuery): Promise<ApiResult<PagedResult<Contact>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<Contact>>>(route('GetContacts'), { params: query })),

  /** One page of the active users of the parish (read only, with the favourite flag). */
  users: async (query: ContactQuery): Promise<ApiResult<PagedResult<ParishUser>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ParishUser>>>(route('GetParishUsers'), { params: query })),

  /** The contact form: the contact (`id` 0 gives the blank form, no contact) and the categories. */
  get: async (id: number): Promise<ApiResult<ContactForm>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ContactForm>>(route('GetContactById'), { params: { id } })),

  /** Adds a contact (201); the answer's data is the new contact id. */
  create: async (input: ContactInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveContact'), input)),

  update: async (id: number, input: ContactInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateContact'), input, { params: { id } })),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteContact'), { params: { id } })),

  setContactFavourite: async (id: number, isFavourite: boolean): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SetContactFavourite'), undefined, { params: { id, isFavourite } })),

  setUserFavourite: async (userId: number, isFavourite: boolean): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SetUserFavourite'), undefined, { params: { userId, isFavourite } })),
}

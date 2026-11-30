import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { Song, SongCategory, SongInput, SongQuery, SongRow, SongUpdateInput } from '../types/Song.types'

const route = (action: string) => apiPath('parish', 'Song', action)

/**
 * Song library (Parish API, `SongController`, feature 61): songs with a category, a link and lyrics (no file). The list is paged, searched and sorted on the
 * server; ids travel in the query string; a save is JSON. The parish is never sent. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const songService = {
  list: async (query: SongQuery): Promise<ApiResult<PagedResult<SongRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<SongRow>>>(route('GetSongs'), { params: query })),

  get: async (id: number): Promise<ApiResult<Song>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<Song>>(route('GetSong'), { params: { id } })),

  /** The song categories of the parish. */
  categories: async (): Promise<ApiResult<SongCategory[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SongCategory[]>>(route('GetSongOptions'))),

  /** Saves a new song; the answer's data is the new id (201). */
  create: async (input: SongInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveSong'), input)),

  /** Saves a new category; the answer's data is the new category id (201). */
  createCategory: async (name: string): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveSongCategory'), { name })),

  update: async (input: SongUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateSong'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteSong'), { params: { id } })),
}
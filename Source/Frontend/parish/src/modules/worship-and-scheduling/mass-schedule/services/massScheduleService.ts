import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { MassChurch, MassPlace, MassSchedule, MassScheduleInput, MassScheduleOptions, MassScheduleRow, MassScheduleUpdateInput } from '../types/MassSchedule.types'

const route = (action: string) => apiPath('parish', 'MassSchedule', action)

/**
 * Mass schedule (Parish API, `MassScheduleController`, feature 57): the schedules of the parish (the API also answers its mission parishes), with their places. A church's
 * schedule is a few dozen rows, read whole; ids travel in the query string; a save is JSON. The parish is never sent. Every method returns an `ApiResult`
 * with the API's message (rule F-11).
 */
export const massScheduleService = {
  churches: async (): Promise<ApiResult<MassChurch[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MassChurch[]>>(route('GetMassChurches'))),

  schedule: async (churchId: number): Promise<ApiResult<MassScheduleRow[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MassScheduleRow[]>>(route('GetMassSchedule'), { params: { churchId } })),

  get: async (id: number): Promise<ApiResult<MassSchedule>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MassSchedule>>(route('GetMassScheduleEntry'), { params: { id } })),

  options: async (): Promise<ApiResult<MassScheduleOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MassScheduleOptions>>(route('GetMassScheduleOptions'))),

  places: async (): Promise<ApiResult<MassPlace[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<MassPlace[]>>(route('GetMassPlaces'))),

  /** Saves a new schedule; the answer's data is the new id (201). */
  create: async (input: MassScheduleInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveMassSchedule'), input)),

  update: async (input: MassScheduleUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateMassSchedule'), input)),

  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteMassSchedule'), { params: { id } })),

  /** Adds (id 0, 201 with the id) or renames (200) a place. */
  savePlace: async (id: number, name: string): Promise<ApiResult<number | null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number | null>>(route('SaveMassPlace'), { id, name })),

  removePlace: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteMassPlace'), { params: { id } })),
}
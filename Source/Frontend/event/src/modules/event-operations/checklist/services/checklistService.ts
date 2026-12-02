import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { ChecklistEventPick, ChecklistEventPickQuery, ChecklistForm, ChecklistList, ChecklistOrderInput, ChecklistTaskInput } from '../types/Checklist.types'

const route = (action: string) => apiPath('event', 'Checklist', action)

/**
 * Checklist (Event API, `ChecklistController`): the tasks of one event of the signed-in user's parish. The event and the task ids travel in the query
 * string and a save is JSON; the parish and the user are never sent. The list is bounded (at most 500 tasks) and returned whole in one call, so
 * it is not paged (rule F-14, backend rule 0.28). Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const checklistService = {
  list: async (eventId: number): Promise<ApiResult<ChecklistList>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ChecklistList>>(route('GetTasks'), { params: { eventId } })),

  /** The task form: the header, the task (`id` 0 gives the blank form, no task), the task categories and the active users of the parish. */
  get: async (eventId: number, id: number): Promise<ApiResult<ChecklistForm>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ChecklistForm>>(route('GetTaskById'), { params: { eventId, id } })),

  /** Adds a task (201); the answer's data is the new task id. */
  create: async (eventId: number, input: ChecklistTaskInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveTask'), input, { params: { eventId } })),

  update: async (eventId: number, id: number, input: ChecklistTaskInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('UpdateTask'), input, { params: { eventId, id } })),

  remove: async (eventId: number, id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteTask'), { params: { eventId, id } })),

  setCompleted: async (eventId: number, id: number, isCompleted: boolean): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SetTaskCompleted'), undefined, { params: { eventId, id, isCompleted } })),

  setImportant: async (eventId: number, id: number, isImportant: boolean): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SetTaskImportant'), undefined, { params: { eventId, id, isImportant } })),

  /** Sets the status of a task: Not Started, In Progress or On Hold. */
  setStatus: async (eventId: number, id: number, taskStatus: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SetTaskStatus'), { taskStatus }, { params: { eventId, id } })),

  /** Saves the order of the pending tasks: every pending task of the event, once, in the new order. */
  saveOrder: async (eventId: number, input: ChecklistOrderInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveTaskOrder'), input, { params: { eventId } })),

  /** One page of the events of the parish for the event picker (`Event/GetEvents`). */
  events: async (query: ChecklistEventPickQuery): Promise<ApiResult<PagedResult<ChecklistEventPick>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<ChecklistEventPick>>>(apiPath('event', 'Event', 'GetEvents'), { params: query })),
}

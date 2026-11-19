import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { ReportCategory, ReportEvent, ReportFormData, ReportState } from '../types/Report.types'

/**
 * The pickers the report filters reuse (no new endpoint): `Lookup/GetStates`, `Event/GetPicker`, `Category/GetPicker` and `InHand/GetFormData`
 * (donors and groups), each returned whole.
 */
export const reportPickerService = {
  /** The states of the Donor State filter. */
  states: async (): Promise<ApiResult<ReportState[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ReportState[]>>(apiPath('donor', 'Lookup', 'GetStates'))),

  /** The organisation's fund-raising events, deleted ones included (their donations are still reported). */
  events: async (): Promise<ApiResult<ReportEvent[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ReportEvent[]>>(apiPath('donor', 'Event', 'GetPicker'), { params: { includeDeleted: true } })),

  /** The organisation's categories and the global one. */
  categories: async (): Promise<ApiResult<ReportCategory[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ReportCategory[]>>(apiPath('donor', 'Category', 'GetPicker'))),

  /** The donors and groups of the organisation (the Donor and Family Group pickers). */
  formData: async (): Promise<ApiResult<ReportFormData>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<ReportFormData>>(apiPath('donor', 'InHand', 'GetFormData'))),
}

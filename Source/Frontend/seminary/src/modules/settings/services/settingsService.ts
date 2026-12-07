import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { GradeScaleInput, MasterValueInput, SeminarySettings, SettingValues, YearLevelInput, YearLevelMoveInput } from '../types/Settings.types'

const route = (action: string) => apiPath('seminary', 'Settings', action)

/**
 * Administration > Settings (Seminary API, `SettingsController`): the lists and rules of the seminary the token names. A save answers the row's id; every method returns
 * an `ApiResult` with the API's message (rule F-11).
 */
export const settingsService = {
  get: async (): Promise<ApiResult<SeminarySettings>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<SeminarySettings>>(route('GetSettings'))),

  saveYearLevel: async (input: YearLevelInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveYearLevel'), input)),

  deleteYearLevel: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteYearLevel'), { params: { id } })),

  moveYearLevel: async (input: YearLevelMoveInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('MoveYearLevel'), input)),

  saveGrade: async (input: GradeScaleInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveGrade'), input)),

  deleteGrade: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteGrade'), { params: { id } })),

  saveMasterValue: async (input: MasterValueInput): Promise<ApiResult<number>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<number>>(route('SaveMasterValue'), input)),

  deleteMasterValue: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(route('DeleteMasterValue'), { params: { id } })),

  /** The theology prerequisite minimums and the retention years, saved together. */
  saveValues: async (input: SettingValues): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(route('SaveSettingValues'), input)),
}

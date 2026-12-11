import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { AISetting, AISettingUpdateInput } from '../types/AISetting.types'

const settingRoute = (action: string) => apiPath('aiAssistant', 'AISetting', action)

/**
 * The AI settings of the AI Settings screen (AI Assistant API, `AISettingController`, staff only): the whole list in one call (a bounded catalog of about thirty settings), a save of the changed
 * values, and the two resets. Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const aiSettingService = {
  /** Every setting with its group, label, description, type, limits, current value, default, override flag and live flag. */
  list: async (): Promise<ApiResult<AISetting[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<AISetting[]>>(settingRoute('GetAISettingList'))),

  /** Saves the settings that changed, all or nothing. */
  update: async (input: AISettingUpdateInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.put<ApiResponse<null>>(settingRoute('UpdateAISettings'), input)),

  /** Removes the stored value of one setting, so it uses its default again. */
  reset: async (code: string): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(settingRoute('ResetAISetting'), { params: { code } })),

  /** Removes every stored value. */
  resetAll: async (): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(settingRoute('ResetAISettingList'))),
}

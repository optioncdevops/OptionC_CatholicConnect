import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { PaymentSettings, PaymentSettingsInput, PaymentSettingsSaved } from '../types/PaymentSettings.types'

const route = (action: string) => apiPath('donor', 'PaymentSettings', action)

/**
 * Payment Settings of the signed-in Admin's organisation (Donor API, `PaymentSettingsController`, Admin only; the organisation is the token's):
 * MattMoney's organisation id, the Organization Key (write-only) and the accepted methods. Every method returns an `ApiResult` with the API's
 * message (rule F-11).
 */
export const paymentSettingsService = {
  /** The settings (the key is never returned, only `hasOrgKey`). */
  get: async (): Promise<ApiResult<PaymentSettings>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PaymentSettings>>(route('Get'))),

  /** Saves the settings; the API checks the key with MattMoney (422 when it is not accepted). */
  save: async (input: PaymentSettingsInput): Promise<ApiResult<PaymentSettingsSaved>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<PaymentSettingsSaved>>(route('Save'), input)),
}

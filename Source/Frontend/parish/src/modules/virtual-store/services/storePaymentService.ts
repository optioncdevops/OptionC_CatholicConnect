import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  StorePaymentAccount, StorePaymentAccountInput, StorePaymentCheckout, StorePaymentDetail, StorePaymentQuery, StorePaymentQueue, StorePaymentRefundDoneInput, StorePaymentRefundOutcome,
  StorePaymentRefundRecord, StorePaymentRefundRequestInput, StorePaymentRefundRetryInput, StorePaymentReport, StorePaymentReportQuery, StorePaymentReturnInput, StorePaymentSaveOutcome,
  StorePaymentSetting, StorePaymentSettingInput, StorePaymentStartInput, StorePaymentStatus, StorePaymentStatusQuery,
} from '../types/StorePayment.types'

import type { StorePayOrderInput } from '../types/StorePayMethod.types'

const shopRoute = (action: string) => apiPath('parish', 'StoreShop', action)
const officeRoute = (action: string) => apiPath('parish', 'StorePaymentOffice', action)

/**
 * The online card payment of the Virtual Store (Parish API, Phase D): the member side on `StoreShopController` (feature 124: start a payment, read its status, confirm the return of
 * the hosted page) and the office side on `StorePaymentOfficeController` (feature 126: settings, merchant account, queue, detail, report and refunds). No card data and no merchant
 * key is ever read here: the key is only sent, once, by `savePaymentAccount`.
 */
export const storePaymentService = {
  //#region Member
  startPayment: async (input: StorePaymentStartInput): Promise<ApiResult<StorePaymentCheckout>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StorePaymentCheckout>>(shopRoute('StartPayment'), input)),

  payOrder: async (input: StorePayOrderInput): Promise<ApiResult<StorePaymentStatus>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StorePaymentStatus>>(shopRoute('PayOrder'), input)),

  paymentStatus: async (query: StorePaymentStatusQuery): Promise<ApiResult<StorePaymentStatus>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StorePaymentStatus>>(shopRoute('GetPaymentStatus'), { params: query })),

  confirmReturn: async (input: StorePaymentReturnInput): Promise<ApiResult<StorePaymentStatus>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StorePaymentStatus>>(shopRoute('ConfirmReturn'), input)),
  //#endregion

  //#region Settings and account (office)
  settings: async (): Promise<ApiResult<StorePaymentSetting>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StorePaymentSetting>>(officeRoute('GetPaymentSettings'))),

  saveSettings: async (input: StorePaymentSettingInput): Promise<ApiResult<StorePaymentSaveOutcome>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StorePaymentSaveOutcome>>(officeRoute('SavePaymentSettings'), input)),

  account: async (): Promise<ApiResult<StorePaymentAccount>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StorePaymentAccount>>(officeRoute('GetPaymentAccount'))),

  saveAccount: async (input: StorePaymentAccountInput): Promise<ApiResult<StorePaymentSaveOutcome>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StorePaymentSaveOutcome>>(officeRoute('SavePaymentAccount'), input)),
  //#endregion

  //#region Queue, detail and report (office)
  payments: async (query: StorePaymentQuery): Promise<ApiResult<StorePaymentQueue>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StorePaymentQueue>>(officeRoute('GetPayments'), { params: query })),

  exportPayments: async (query: StorePaymentQuery): Promise<Blob> =>
    await httpClient.get<Blob>(officeRoute('ExportPayments'), { params: query, responseType: 'blob' }),

  payment: async (attemptId: number): Promise<ApiResult<StorePaymentDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StorePaymentDetail>>(officeRoute('GetPayment'), { params: { attemptId } })),

  report: async (query: StorePaymentReportQuery): Promise<ApiResult<StorePaymentReport>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StorePaymentReport>>(officeRoute('GetPaymentReport'), { params: query })),
  //#endregion

  //#region Refunds (office)
  requestRefund: async (input: StorePaymentRefundRequestInput): Promise<ApiResult<StorePaymentRefundOutcome>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StorePaymentRefundOutcome>>(officeRoute('RequestRefund'), input)),

  retryRefund: async (input: StorePaymentRefundRetryInput): Promise<ApiResult<StorePaymentRefundRecord>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StorePaymentRefundRecord>>(officeRoute('RetryRefund'), input)),

  markRefundDone: async (input: StorePaymentRefundDoneInput): Promise<ApiResult<StorePaymentRefundRecord>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StorePaymentRefundRecord>>(officeRoute('MarkRefundDone'), input)),
  //#endregion
}

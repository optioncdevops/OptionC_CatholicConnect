import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  StoreDailySalesQuery, StoreDailySalesReport, StoreItemSalesQuery, StoreItemSalesReport, StorePaymentSummary, StorePeriodQuery, StoreReturn, StoreReturnInput, StoreReturnList, StoreReturnPost,
  StoreReturnQuery, StoreSale, StoreSaleInput, StoreSaleItemOption, StoreSaleItemSearchQuery, StoreSaleLookupQuery, StoreSaleMemberOption, StoreSaleMemberSearchQuery, StoreSaleOptions, StoreSalePost,
  StoreSaleQuery, StoreSaleRow, StoreSalesSetting, StoreSalesSettingInput, StoreSalesSummary,
} from '../types/StoreSales.types'

const saleRoute = (action: string) => apiPath('parish', 'StoreSale', action)
const saleSettingRoute = (action: string) => apiPath('parish', 'StoreSaleSetting', action)
const returnRoute = (action: string) => apiPath('parish', 'StoreReturn', action)
const reportRoute = (action: string) => apiPath('parish', 'StoreSalesReport', action)

/**
 * The physical sales of the Virtual Store (Parish API, Phase B): `StoreSaleController` (feature 120: New Sale, the sales history, the receipt), `StoreSaleSettingController`
 * (feature 118: tax, receipt and discount settings), `StoreReturnController` (feature 121: returns and refunds, Admin and Pastor by default) and `StoreSalesReportController`
 * (feature 122: the sales reports). The parish and the user are the token's, never sent; the price of a line is the item's current price on the server; a write carries an
 * idempotency key so a retry cannot record a sale or a return twice. Every list is bound on the server; an export answers the `.xlsx` file.
 */
export const storeSalesService = {
  //#region Sales
  saleOptions: async (): Promise<ApiResult<StoreSaleOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreSaleOptions>>(saleRoute('GetSaleOptions'))),

  saleItems: async (query: StoreSaleItemSearchQuery): Promise<ApiResult<StoreSaleItemOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreSaleItemOption[]>>(saleRoute('SearchSaleItems'), { params: query })),

  saleMembers: async (query: StoreSaleMemberSearchQuery): Promise<ApiResult<StoreSaleMemberOption[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreSaleMemberOption[]>>(saleRoute('SearchSaleMembers'), { params: query })),

  sales: async (query: StoreSaleQuery): Promise<ApiResult<PagedResult<StoreSaleRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<StoreSaleRow>>>(saleRoute('GetSales'), { params: query })),

  sale: async (id: number): Promise<ApiResult<StoreSale>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreSale>>(saleRoute('GetSale'), { params: { saleId: id } })),

  salesSummary: async (query: StorePeriodQuery): Promise<ApiResult<StoreSalesSummary>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreSalesSummary>>(saleRoute('GetSalesSummary'), { params: query })),

  saveSale: async (input: StoreSaleInput): Promise<ApiResult<StoreSalePost>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StoreSalePost>>(saleRoute('SaveSale'), input)),

  exportSales: async (query: StoreSaleQuery): Promise<Blob> =>
    await httpClient.get<Blob>(saleRoute('ExportSales'), { params: query, responseType: 'blob' }),
  //#endregion

  //#region Sales settings
  salesSetting: async (): Promise<ApiResult<StoreSalesSetting>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreSalesSetting>>(saleSettingRoute('GetSalesSettings'))),

  saveSalesSetting: async (input: StoreSalesSettingInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(saleSettingRoute('SaveSalesSettings'), input)),
  //#endregion

  //#region Returns
  returns: async (query: StoreReturnQuery): Promise<ApiResult<StoreReturnList>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreReturnList>>(returnRoute('GetReturns'), { params: query })),

  returnDetail: async (id: number): Promise<ApiResult<StoreReturn>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreReturn>>(returnRoute('GetReturn'), { params: { returnId: id } })),

  saleForReturn: async (query: StoreSaleLookupQuery): Promise<ApiResult<StoreSale>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreSale>>(returnRoute('GetSaleForReturn'), { params: query })),

  saveReturn: async (input: StoreReturnInput): Promise<ApiResult<StoreReturnPost>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StoreReturnPost>>(returnRoute('SaveReturn'), input)),

  exportReturns: async (query: StoreReturnQuery): Promise<Blob> =>
    await httpClient.get<Blob>(returnRoute('ExportReturns'), { params: query, responseType: 'blob' }),
  //#endregion

  //#region Reports
  dailySales: async (query: StoreDailySalesQuery): Promise<ApiResult<StoreDailySalesReport>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreDailySalesReport>>(reportRoute('GetDailySales'), { params: query })),

  itemSales: async (query: StoreItemSalesQuery): Promise<ApiResult<StoreItemSalesReport>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreItemSalesReport>>(reportRoute('GetItemSales'), { params: query })),

  paymentSummary: async (query: StorePeriodQuery): Promise<ApiResult<StorePaymentSummary>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StorePaymentSummary>>(reportRoute('GetPaymentSummary'), { params: query })),

  exportDailySales: async (query: StoreDailySalesQuery): Promise<Blob> =>
    await httpClient.get<Blob>(reportRoute('ExportDailySales'), { params: query, responseType: 'blob' }),

  exportItemSales: async (query: StoreItemSalesQuery): Promise<Blob> =>
    await httpClient.get<Blob>(reportRoute('ExportItemSales'), { params: query, responseType: 'blob' }),

  exportPaymentSummary: async (query: StorePeriodQuery): Promise<Blob> =>
    await httpClient.get<Blob>(reportRoute('ExportPaymentSummary'), { params: query, responseType: 'blob' }),
  //#endregion
}

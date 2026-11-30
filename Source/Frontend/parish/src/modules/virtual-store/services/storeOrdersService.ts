import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { StoreSale } from '../types/StoreSales.types'
import type {
  StoreCart, StoreCartLineInput, StoreCartPost, StoreMyOrder, StoreMyOrderCancelInput, StoreMyOrderQuery, StoreMyOrderRow, StoreMyReceiptQuery, StoreMyReceiptRow, StoreMyReturnQuery, StoreMyReturnRow,
  StoreOfficeOrder, StoreOrderCancelInput, StoreOrderChangePost, StoreOrderCompleteInput, StoreOrderCompletePost, StoreOrderExtendInput, StoreOrderPlaceInput, StoreOrderPlacePost, StoreOrderQuery,
  StoreOrderRow, StoreOrderSetting, StoreOrderSettingInput, StoreOrderStatusInput, StoreOrderSummary, StoreShopOptions,
} from '../types/StoreOrders.types'

const shopRoute = (action: string) => apiPath('parish', 'StoreShop', action)
const orderRoute = (action: string) => apiPath('parish', 'StoreOrder', action)
const orderSettingRoute = (action: string) => apiPath('parish', 'StoreOrderSetting', action)

/**
 * The orders of the Virtual Store (Parish API, Phase C): `StoreShopController` (feature 124: the cart, placing an order, My Orders, My Receipts, My Returns; the member is the signed-in
 * user and is never sent), `StoreOrderController` (feature 123: the order queue and its steps, the completion at pickup) and `StoreOrderSettingController` (feature 118). Placing and
 * completing an order carry an idempotency key, so a retry cannot place or complete it twice.
 */
export const storeOrdersService = {
  //#region Shop (member)
  shopOptions: async (): Promise<ApiResult<StoreShopOptions>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreShopOptions>>(shopRoute('GetShopOptions'))),

  cart: async (): Promise<ApiResult<StoreCart>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreCart>>(shopRoute('GetCart'))),

  saveCartLine: async (input: StoreCartLineInput): Promise<ApiResult<StoreCartPost>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StoreCartPost>>(shopRoute('SaveCartLine'), input)),

  clearCart: async (): Promise<ApiResult<StoreCartPost>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StoreCartPost>>(shopRoute('ClearCart'), {})),

  placeOrder: async (input: StoreOrderPlaceInput): Promise<ApiResult<StoreOrderPlacePost>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StoreOrderPlacePost>>(shopRoute('PlaceOrder'), input)),

  myOrders: async (query: StoreMyOrderQuery): Promise<ApiResult<PagedResult<StoreMyOrderRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<StoreMyOrderRow>>>(shopRoute('GetMyOrders'), { params: query })),

  myOrder: async (id: number): Promise<ApiResult<StoreMyOrder>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreMyOrder>>(shopRoute('GetMyOrder'), { params: { orderId: id } })),

  cancelMyOrder: async (input: StoreMyOrderCancelInput): Promise<ApiResult<StoreOrderChangePost>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StoreOrderChangePost>>(shopRoute('CancelMyOrder'), input)),

  myReceipts: async (query: StoreMyReceiptQuery): Promise<ApiResult<PagedResult<StoreMyReceiptRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<StoreMyReceiptRow>>>(shopRoute('GetMyReceipts'), { params: query })),

  myReceipt: async (id: number): Promise<ApiResult<StoreSale>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreSale>>(shopRoute('GetMyReceipt'), { params: { saleId: id } })),

  myReturns: async (query: StoreMyReturnQuery): Promise<ApiResult<PagedResult<StoreMyReturnRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<StoreMyReturnRow>>>(shopRoute('GetMyReturns'), { params: query })),
  //#endregion

  //#region Orders (office)
  orders: async (query: StoreOrderQuery): Promise<ApiResult<PagedResult<StoreOrderRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<StoreOrderRow>>>(orderRoute('GetOrders'), { params: query })),

  order: async (id: number): Promise<ApiResult<StoreOfficeOrder>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreOfficeOrder>>(orderRoute('GetOrder'), { params: { orderId: id } })),

  orderSummary: async (): Promise<ApiResult<StoreOrderSummary>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreOrderSummary>>(orderRoute('GetOrderSummary'))),

  changeOrderStatus: async (input: StoreOrderStatusInput): Promise<ApiResult<StoreOrderChangePost>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StoreOrderChangePost>>(orderRoute('ChangeOrderStatus'), input)),

  completeOrder: async (input: StoreOrderCompleteInput): Promise<ApiResult<StoreOrderCompletePost>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StoreOrderCompletePost>>(orderRoute('CompleteOrder'), input)),

  cancelOrder: async (input: StoreOrderCancelInput): Promise<ApiResult<StoreOrderChangePost>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StoreOrderChangePost>>(orderRoute('CancelOrder'), input)),

  extendOrder: async (input: StoreOrderExtendInput): Promise<ApiResult<StoreOrderChangePost>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StoreOrderChangePost>>(orderRoute('ExtendOrder'), input)),

  exportOrders: async (query: StoreOrderQuery): Promise<Blob> =>
    await httpClient.get<Blob>(orderRoute('ExportOrders'), { params: query, responseType: 'blob' }),
  //#endregion

  //#region Order settings
  orderSetting: async (): Promise<ApiResult<StoreOrderSetting>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreOrderSetting>>(orderSettingRoute('GetOrderSettings'))),

  saveOrderSetting: async (input: StoreOrderSettingInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(orderSettingRoute('SaveOrderSettings'), input)),
  //#endregion
}

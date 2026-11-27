import { unwrapEnvelope, type ApiResponse, type ApiResult, type PagedResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  StoreDeliveryDeliveredInput, StoreDeliveryDeliveredOutcome, StoreDeliveryDetail, StoreDeliveryFailedInput, StoreDeliveryFee, StoreDeliveryQuery, StoreDeliveryQueue, StoreDeliveryReturnInput,
  StoreDeliveryReturnOutcome, StoreDeliveryShipInput, StoreDeliveryStepInput, StoreDeliveryStepOutcome, StoreDeliveryZone, StoreDeliveryZoneOutcome, StoreDeliveryZoneQuery, StoreDeliveryZoneRow,
  StoreDeliveryReport, StoreDeliveryReportQuery, StoreDeliveryZoneSaveInput, StoreMyDeliveryZone,
} from '../types/StoreDelivery.types'

const deliveryRoute = (action: string) => apiPath('parish', 'StoreDelivery', action)
const shopRoute = (action: string) => apiPath('parish', 'StoreShop', action)

/**
 * The delivery of the Virtual Store (Parish API, Phase E): `StoreDeliveryController` (feature 125: the zones, the delivery queue and the steps Pack, Ship, Out For Delivery, Delivered,
 * Delivery Failed and Return To Parish) and the two delivery calls of `StoreShopController` for the member (feature 124: the fee for a ZIP and the zones). Marking an order delivered
 * carries an idempotency key, so a retry cannot create the sale twice.
 */
export const storeDeliveryService = {
  //#region Shop (member)
  feeForZip: async (zip: string): Promise<ApiResult<StoreDeliveryFee>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreDeliveryFee>>(shopRoute('GetDeliveryFee'), { params: { zip } })),

  myZones: async (): Promise<ApiResult<StoreMyDeliveryZone[]>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreMyDeliveryZone[]>>(shopRoute('GetMyDeliveryZones'))),
  //#endregion

  //#region Zones (office)
  zones: async (query: StoreDeliveryZoneQuery): Promise<ApiResult<PagedResult<StoreDeliveryZoneRow>>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<PagedResult<StoreDeliveryZoneRow>>>(deliveryRoute('GetDeliveryZones'), { params: query })),

  zone: async (zoneId: number): Promise<ApiResult<StoreDeliveryZone>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreDeliveryZone>>(deliveryRoute('GetDeliveryZone'), { params: { zoneId } })),

  saveZone: async (input: StoreDeliveryZoneSaveInput): Promise<ApiResult<StoreDeliveryZoneOutcome>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StoreDeliveryZoneOutcome>>(deliveryRoute('SaveDeliveryZone'), input)),

  deleteZone: async (zoneId: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(deliveryRoute('DeleteDeliveryZone'), { params: { zoneId } })),
  //#endregion

  //#region Deliveries (office)
  deliveries: async (query: StoreDeliveryQuery): Promise<ApiResult<StoreDeliveryQueue>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreDeliveryQueue>>(deliveryRoute('GetDeliveries'), { params: query })),

  delivery: async (orderId: number): Promise<ApiResult<StoreDeliveryDetail>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreDeliveryDetail>>(deliveryRoute('GetDelivery'), { params: { orderId } })),

  report: async (query: StoreDeliveryReportQuery): Promise<ApiResult<StoreDeliveryReport>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<StoreDeliveryReport>>(deliveryRoute('GetDeliveryReport'), { params: query })),

  pack: async (input: StoreDeliveryStepInput): Promise<ApiResult<StoreDeliveryStepOutcome>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StoreDeliveryStepOutcome>>(deliveryRoute('PackDelivery'), input)),

  ship: async (input: StoreDeliveryShipInput): Promise<ApiResult<StoreDeliveryStepOutcome>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StoreDeliveryStepOutcome>>(deliveryRoute('ShipDelivery'), input)),

  outForDelivery: async (input: StoreDeliveryStepInput): Promise<ApiResult<StoreDeliveryStepOutcome>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StoreDeliveryStepOutcome>>(deliveryRoute('MarkOutForDelivery'), input)),

  delivered: async (input: StoreDeliveryDeliveredInput): Promise<ApiResult<StoreDeliveryDeliveredOutcome>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StoreDeliveryDeliveredOutcome>>(deliveryRoute('MarkDelivered'), input)),

  failed: async (input: StoreDeliveryFailedInput): Promise<ApiResult<StoreDeliveryStepOutcome>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StoreDeliveryStepOutcome>>(deliveryRoute('MarkDeliveryFailed'), input)),

  returnToParish: async (input: StoreDeliveryReturnInput): Promise<ApiResult<StoreDeliveryReturnOutcome>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<StoreDeliveryReturnOutcome>>(deliveryRoute('ReturnDeliveryToParish'), input)),
  //#endregion
}

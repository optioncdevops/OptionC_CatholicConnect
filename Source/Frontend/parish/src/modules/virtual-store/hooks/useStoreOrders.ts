import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { storeOrdersService } from '../services/storeOrdersService'
import type {
  StoreCartLineInput, StoreCartPost, StoreMyOrderCancelInput, StoreMyOrderQuery, StoreMyReceiptQuery, StoreMyReturnQuery, StoreOrderCancelInput, StoreOrderChangePost, StoreOrderCompleteInput,
  StoreOrderCompletePost, StoreOrderExtendInput, StoreOrderPlaceInput, StoreOrderPlacePost, StoreOrderQuery, StoreOrderSettingInput, StoreOrderStatusInput,
} from '../types/StoreOrders.types'
import { virtualStoreKeys } from './useVirtualStore'

/** Query keys of the order screens; they sit under `virtualStoreKeys.all`, so an order, a cart change or a stock posting refetches every list and figure of the module. */
export const storeOrdersKeys = {
  shopOptions: ['virtual-store', 'shop-options'] as const,
  cart: ['virtual-store', 'cart'] as const,
  myOrders: (query: StoreMyOrderQuery) => ['virtual-store', 'my-orders', query] as const,
  myOrder: (id: number) => ['virtual-store', 'my-order', id] as const,
  myReceipts: (query: StoreMyReceiptQuery) => ['virtual-store', 'my-receipts', query] as const,
  myReceipt: (id: number) => ['virtual-store', 'my-receipt', id] as const,
  myReturns: (query: StoreMyReturnQuery) => ['virtual-store', 'my-returns', query] as const,
  orders: (query: StoreOrderQuery) => ['virtual-store', 'orders', query] as const,
  order: (id: number) => ['virtual-store', 'order', id] as const,
  summary: ['virtual-store', 'order-summary'] as const,
  setting: ['virtual-store', 'order-setting'] as const,
}

//#region Shop (member)

/** Whether ordering is on, whether the signed-in user is a member, the hold time and the limits. */
export const useShopOptions = (enabled = true) =>
  useQuery({ queryKey: storeOrdersKeys.shopOptions, queryFn: () => storeOrdersService.shopOptions(), select: (result) => result.data, enabled })

/** The cart of the signed-in member, read every time the tab shows (the available stock moves). */
export const useCart = (enabled: boolean) =>
  useQuery({ queryKey: storeOrdersKeys.cart, queryFn: () => storeOrdersService.cart(), select: (result) => result.data, enabled, gcTime: 0 })

/** One cart line (a quantity of 0 removes it); every list of the module refetches. */
export function useSaveCartLine() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StoreCartLineInput): Promise<ApiResult<StoreCartPost>> => storeOrdersService.saveCartLine(input), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

export function useClearCart() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (): Promise<ApiResult<StoreCartPost>> => storeOrdersService.clearCart(), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

/** Places the order: the stock is reserved, so every list of the module refetches. */
export function usePlaceOrder() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StoreOrderPlaceInput): Promise<ApiResult<StoreOrderPlacePost>> => storeOrdersService.placeOrder(input), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

export const useMyOrders = (query: StoreMyOrderQuery) =>
  useQuery({ queryKey: storeOrdersKeys.myOrders(query), queryFn: () => storeOrdersService.myOrders(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One order of the member with its lines and history, read every time its dialog opens. */
export const useMyOrder = (id: number | undefined) =>
  useQuery({ queryKey: storeOrdersKeys.myOrder(id ?? 0), queryFn: () => storeOrdersService.myOrder(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

export function useCancelMyOrder() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StoreMyOrderCancelInput): Promise<ApiResult<StoreOrderChangePost>> => storeOrdersService.cancelMyOrder(input), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

export const useMyReceipts = (query: StoreMyReceiptQuery) =>
  useQuery({ queryKey: storeOrdersKeys.myReceipts(query), queryFn: () => storeOrdersService.myReceipts(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One receipt of the member (the sale detail), read every time it opens. */
export const useMyReceipt = (id: number | undefined) =>
  useQuery({ queryKey: storeOrdersKeys.myReceipt(id ?? 0), queryFn: () => storeOrdersService.myReceipt(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

export const useMyReturns = (query: StoreMyReturnQuery) =>
  useQuery({ queryKey: storeOrdersKeys.myReturns(query), queryFn: () => storeOrdersService.myReturns(query), select: (result) => result.data, placeholderData: keepPreviousData })

//#endregion

//#region Orders (office)

export const useOrders = (query: StoreOrderQuery) =>
  useQuery({ queryKey: storeOrdersKeys.orders(query), queryFn: () => storeOrdersService.orders(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One order with its member, lines, history and reservations, read every time its dialog opens. */
export const useOrder = (id: number | undefined) =>
  useQuery({ queryKey: storeOrdersKeys.order(id ?? 0), queryFn: () => storeOrdersService.order(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The cards of the order queue. */
export const useOrderSummary = () =>
  useQuery({ queryKey: storeOrdersKeys.summary, queryFn: () => storeOrdersService.orderSummary(), select: (result) => result.data })

export function useChangeOrderStatus() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StoreOrderStatusInput): Promise<ApiResult<StoreOrderChangePost>> => storeOrdersService.changeOrderStatus(input), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

/** The completion at pickup: it records the sale and deducts the stock, so every list of the module refetches. */
export function useCompleteOrder() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StoreOrderCompleteInput): Promise<ApiResult<StoreOrderCompletePost>> => storeOrdersService.completeOrder(input), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

export function useCancelOrder() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StoreOrderCancelInput): Promise<ApiResult<StoreOrderChangePost>> => storeOrdersService.cancelOrder(input), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

/** Adds hours to the hold of an open order. */
export function useExtendOrder() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StoreOrderExtendInput): Promise<ApiResult<StoreOrderChangePost>> => storeOrdersService.extendOrder(input), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

/** The `.xlsx` of the order queue. */
export function useOrdersExport() {
  return useMutation({ mutationFn: (query: StoreOrderQuery): Promise<Blob> => storeOrdersService.exportOrders(query) })
}

//#endregion

//#region Order settings

export const useOrderSetting = (enabled: boolean) =>
  useQuery({ queryKey: storeOrdersKeys.setting, queryFn: () => storeOrdersService.orderSetting(), select: (result) => result.data, enabled })

export function useSaveOrderSetting() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StoreOrderSettingInput): Promise<ApiResult<null>> => storeOrdersService.saveOrderSetting(input), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

//#endregion

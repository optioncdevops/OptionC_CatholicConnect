import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { storeSalesService } from '../services/storeSalesService'
import type {
  StoreDailySalesQuery, StoreItemSalesQuery, StorePeriodQuery, StoreReturnInput, StoreReturnPost, StoreReturnQuery, StoreSaleInput, StoreSaleItemSearchQuery, StoreSaleLookupQuery,
  StoreSaleMemberSearchQuery, StoreSalePost, StoreSaleQuery, StoreSalesSettingInput,
} from '../types/StoreSales.types'
import { virtualStoreKeys } from './useVirtualStore'

/** Query keys of the sales screens; they sit under `virtualStoreKeys.all`, so a sale, a return or a stock posting refetches every list and figure of the module. */
export const storeSalesKeys = {
  options: ['virtual-store', 'sale-options'] as const,
  items: (query: StoreSaleItemSearchQuery) => ['virtual-store', 'sale-items', query] as const,
  members: (query: StoreSaleMemberSearchQuery) => ['virtual-store', 'sale-members', query] as const,
  sales: (query: StoreSaleQuery) => ['virtual-store', 'sales', query] as const,
  sale: (id: number) => ['virtual-store', 'sale', id] as const,
  summary: (query: StorePeriodQuery) => ['virtual-store', 'sales-summary', query] as const,
  setting: ['virtual-store', 'sales-setting'] as const,
  returns: (query: StoreReturnQuery) => ['virtual-store', 'returns', query] as const,
  returnDetail: (id: number) => ['virtual-store', 'return', id] as const,
  saleForReturn: (query: StoreSaleLookupQuery) => ['virtual-store', 'sale-for-return', query] as const,
  daily: (query: StoreDailySalesQuery) => ['virtual-store', 'report-daily', query] as const,
  itemSales: (query: StoreItemSalesQuery) => ['virtual-store', 'report-items', query] as const,
  payments: (query: StorePeriodQuery) => ['virtual-store', 'report-payments', query] as const,
}

//#region Sales

/** The tax, currency and discount limit of the New Sale form. */
export const useSaleOptions = () =>
  useQuery({ queryKey: storeSalesKeys.options, queryFn: () => storeSalesService.saleOptions(), select: (result) => result.data })

/** The items of the item select of the New Sale (at most 30, searched on the server). */
export const useSaleItems = (query: StoreSaleItemSearchQuery) =>
  useQuery({ queryKey: storeSalesKeys.items(query), queryFn: () => storeSalesService.saleItems(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The members of the member select of the New Sale (at most 20, searched on the server). */
export const useSaleMembers = (query: StoreSaleMemberSearchQuery) =>
  useQuery({ queryKey: storeSalesKeys.members(query), queryFn: () => storeSalesService.saleMembers(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useSales = (query: StoreSaleQuery) =>
  useQuery({ queryKey: storeSalesKeys.sales(query), queryFn: () => storeSalesService.sales(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One sale with its lines, payments and returns, read every time a receipt opens. */
export const useSale = (id: number | undefined) =>
  useQuery({ queryKey: storeSalesKeys.sale(id ?? 0), queryFn: () => storeSalesService.sale(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The cards of the sales history. */
export const useSalesSummary = (query: StorePeriodQuery) =>
  useQuery({ queryKey: storeSalesKeys.summary(query), queryFn: () => storeSalesService.salesSummary(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** A sale; every list of the module refetches (the stock and the sales figures changed). */
export function useSaveSale() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StoreSaleInput): Promise<ApiResult<StoreSalePost>> => storeSalesService.saveSale(input), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

/** The `.xlsx` of the sales history. */
export function useSalesExport() {
  return useMutation({ mutationFn: (query: StoreSaleQuery): Promise<Blob> => storeSalesService.exportSales(query) })
}

//#endregion

//#region Sales settings

export const useSalesSetting = (enabled: boolean) =>
  useQuery({ queryKey: storeSalesKeys.setting, queryFn: () => storeSalesService.salesSetting(), select: (result) => result.data, enabled })

export function useSaveSalesSetting() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StoreSalesSettingInput): Promise<ApiResult<null>> => storeSalesService.saveSalesSetting(input), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

//#endregion

//#region Returns

export const useReturns = (query: StoreReturnQuery) =>
  useQuery({ queryKey: storeSalesKeys.returns(query), queryFn: () => storeSalesService.returns(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One return with its lines, read every time its dialog opens. */
export const useReturn = (id: number | undefined) =>
  useQuery({ queryKey: storeSalesKeys.returnDetail(id ?? 0), queryFn: () => storeSalesService.returnDetail(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The sale a return is made against, found by its receipt number or id; read only when a lookup is asked for, and every time. */
export const useSaleForReturn = (query: StoreSaleLookupQuery | undefined) =>
  useQuery({ queryKey: storeSalesKeys.saleForReturn(query ?? {}), queryFn: () => storeSalesService.saleForReturn(query ?? {}), select: (result) => result.data, enabled: query !== undefined, gcTime: 0, retry: false })

/** A return and its refund record; every list of the module refetches (the sale status and the stock changed). */
export function useSaveReturn() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StoreReturnInput): Promise<ApiResult<StoreReturnPost>> => storeSalesService.saveReturn(input), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

/** The `.xlsx` of the returns list. */
export function useReturnsExport() {
  return useMutation({ mutationFn: (query: StoreReturnQuery): Promise<Blob> => storeSalesService.exportReturns(query) })
}

//#endregion

//#region Reports

export const useDailySales = (query: StoreDailySalesQuery) =>
  useQuery({ queryKey: storeSalesKeys.daily(query), queryFn: () => storeSalesService.dailySales(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const useItemSales = (query: StoreItemSalesQuery) =>
  useQuery({ queryKey: storeSalesKeys.itemSales(query), queryFn: () => storeSalesService.itemSales(query), select: (result) => result.data, placeholderData: keepPreviousData })

export const usePaymentSummary = (query: StorePeriodQuery) =>
  useQuery({ queryKey: storeSalesKeys.payments(query), queryFn: () => storeSalesService.paymentSummary(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The `.xlsx` of the daily sales report. */
export function useDailySalesExport() {
  return useMutation({ mutationFn: (query: StoreDailySalesQuery): Promise<Blob> => storeSalesService.exportDailySales(query) })
}

/** The `.xlsx` of the item sales report. */
export function useItemSalesExport() {
  return useMutation({ mutationFn: (query: StoreItemSalesQuery): Promise<Blob> => storeSalesService.exportItemSales(query) })
}

/** The `.xlsx` of the payment summary. */
export function usePaymentSummaryExport() {
  return useMutation({ mutationFn: (query: StorePeriodQuery): Promise<Blob> => storeSalesService.exportPaymentSummary(query) })
}

//#endregion

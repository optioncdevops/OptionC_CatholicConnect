import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { storeDeliveryService } from '../services/storeDeliveryService'
import type {
  StoreDeliveryDeliveredInput, StoreDeliveryDeliveredOutcome, StoreDeliveryFailedInput, StoreDeliveryQuery, StoreDeliveryReturnInput, StoreDeliveryReturnOutcome, StoreDeliveryShipInput,
  StoreDeliveryReportQuery, StoreDeliveryStepInput, StoreDeliveryStepOutcome, StoreDeliveryZoneOutcome, StoreDeliveryZoneQuery, StoreDeliveryZoneSaveInput,
} from '../types/StoreDelivery.types'
import { virtualStoreKeys } from './useVirtualStore'

/** Query keys of the delivery screens; they sit under `virtualStoreKeys.all`, so a step, a zone change or a cart change refetches every list and figure of the module. */
export const storeDeliveryKeys = {
  fee: (zip: string) => ['virtual-store', 'delivery-fee', zip] as const,
  myZones: ['virtual-store', 'my-delivery-zones'] as const,
  zones: (query: StoreDeliveryZoneQuery) => ['virtual-store', 'delivery-zones', query] as const,
  zone: (id: number) => ['virtual-store', 'delivery-zone', id] as const,
  deliveries: (query: StoreDeliveryQuery) => ['virtual-store', 'deliveries', query] as const,
  delivery: (id: number) => ['virtual-store', 'delivery', id] as const,
  report: (query: StoreDeliveryReportQuery) => ['virtual-store', 'delivery-report', query] as const,
}

//#region Shop (member)

/** The delivery fee and the total with it for a ZIP code; asked only when a ZIP is given (the page debounces it and checks its format). A refusal (no zone, not available) is the query error. */
export const useDeliveryFee = (zip: string | undefined) =>
  useQuery({ queryKey: storeDeliveryKeys.fee(zip ?? ''), queryFn: () => storeDeliveryService.feeForZip(zip ?? ''), select: (result) => result.data, enabled: zip !== undefined, retry: false, gcTime: 0 })

/** The zones the parish delivers to, for the member. */
export const useMyDeliveryZones = (enabled: boolean) =>
  useQuery({ queryKey: storeDeliveryKeys.myZones, queryFn: () => storeDeliveryService.myZones(), select: (result) => result.data, enabled })

//#endregion

//#region Zones (office)

export const useDeliveryZones = (query: StoreDeliveryZoneQuery) =>
  useQuery({ queryKey: storeDeliveryKeys.zones(query), queryFn: () => storeDeliveryService.zones(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One zone, read every time its dialog opens. */
export const useDeliveryZone = (id: number | undefined) =>
  useQuery({ queryKey: storeDeliveryKeys.zone(id ?? 0), queryFn: () => storeDeliveryService.zone(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

export function useSaveDeliveryZone() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StoreDeliveryZoneSaveInput): Promise<ApiResult<StoreDeliveryZoneOutcome>> => storeDeliveryService.saveZone(input), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

export function useDeleteDeliveryZone() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (id: number): Promise<ApiResult<null>> => storeDeliveryService.deleteZone(id), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

//#endregion

//#region Deliveries (office)

/** One page of the delivery queue with its cards. */
export const useDeliveries = (query: StoreDeliveryQuery) =>
  useQuery({ queryKey: storeDeliveryKeys.deliveries(query), queryFn: () => storeDeliveryService.deliveries(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** One delivery order with the full address, lines and history, read every time its dialog opens. */
export const useDelivery = (id: number | undefined) =>
  useQuery({ queryKey: storeDeliveryKeys.delivery(id ?? 0), queryFn: () => storeDeliveryService.delivery(id ?? 0), select: (result) => result.data, enabled: id !== undefined, gcTime: 0 })

/** The delivery report for a range of days. */
export const useDeliveryReport = (query: StoreDeliveryReportQuery) =>
  useQuery({ queryKey: storeDeliveryKeys.report(query), queryFn: () => storeDeliveryService.report(query), select: (result) => result.data, placeholderData: keepPreviousData })

export function usePackDelivery() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StoreDeliveryStepInput): Promise<ApiResult<StoreDeliveryStepOutcome>> => storeDeliveryService.pack(input), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

/** Ship: the stock is deducted, so every list of the module refetches. */
export function useShipDelivery() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StoreDeliveryShipInput): Promise<ApiResult<StoreDeliveryStepOutcome>> => storeDeliveryService.ship(input), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

export function useMarkOutForDelivery() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StoreDeliveryStepInput): Promise<ApiResult<StoreDeliveryStepOutcome>> => storeDeliveryService.outForDelivery(input), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

/** Delivered: the payment is recorded as a sale, so every list of the module refetches. */
export function useMarkDelivered() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StoreDeliveryDeliveredInput): Promise<ApiResult<StoreDeliveryDeliveredOutcome>> => storeDeliveryService.delivered(input), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

export function useMarkDeliveryFailed() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StoreDeliveryFailedInput): Promise<ApiResult<StoreDeliveryStepOutcome>> => storeDeliveryService.failed(input), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

/** Return To Parish: the quantities go back to the stock (damaged items excepted), so every list of the module refetches. */
export function useReturnDeliveryToParish() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StoreDeliveryReturnInput): Promise<ApiResult<StoreDeliveryReturnOutcome>> => storeDeliveryService.returnToParish(input), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

//#endregion

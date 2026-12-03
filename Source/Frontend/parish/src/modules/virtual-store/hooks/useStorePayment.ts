import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import type { ApiResult } from '@app/api/unwrapEnvelope'
import { storePaymentService } from '../services/storePaymentService'
import type {
  StorePaymentAccountInput, StorePaymentCheckout, StorePaymentQuery, StorePaymentRefundDoneInput, StorePaymentRefundOutcome, StorePaymentRefundRecord, StorePaymentRefundRequestInput,
  StorePaymentRefundRetryInput, StorePaymentReportQuery, StorePaymentReturnInput, StorePaymentSaveOutcome, StorePaymentSettingInput, StorePaymentStartInput, StorePaymentStatus,
} from '../types/StorePayment.types'
import type { StorePayOrderInput } from '../types/StorePayMethod.types'
import { STORE_PAYMENT_POLL, isFinalPaymentOutcome, paymentOutcomeOf } from '../utils/storePaymentUtils'
import { virtualStoreKeys } from './useVirtualStore'

/** Query keys of the payment screens; they sit under `virtualStoreKeys.all`, so a payment, a refund or a change of settings refetches every list and figure of the module. */
export const storePaymentKeys = {
  status: (orderId: number) => ['virtual-store', 'payment-status', orderId] as const,
  settings: ['virtual-store', 'payment-settings'] as const,
  account: ['virtual-store', 'payment-account'] as const,
  payments: (query: StorePaymentQuery) => ['virtual-store', 'payments', query] as const,
  payment: (attemptId: number) => ['virtual-store', 'payment', attemptId] as const,
  report: (query: StorePaymentReportQuery) => ['virtual-store', 'payment-report', query] as const,
}

//#region Member

/** Opens a payment attempt for an order of the member and answers the hosted page address; every list of the module refetches (the order may have changed). */
export function useStartPayment() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StorePaymentStartInput): Promise<ApiResult<StorePaymentCheckout>> => storePaymentService.startPayment(input), onSettled: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

/** Takes the payment of an order with the card or bank account typed on the checkout (the API charges the stored order total); every list of the module refetches whatever the answer. */
export function usePayOrder() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StorePayOrderInput): Promise<ApiResult<StorePaymentStatus>> => storePaymentService.payOrder(input), onSettled: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

/** Tells the server the member came back from the hosted page (a hint: it stores nothing and never marks an order paid). */
export function useConfirmPaymentReturn() {
  return useMutation({ mutationFn: (input: StorePaymentReturnInput): Promise<ApiResult<StorePaymentStatus>> => storePaymentService.confirmReturn(input) })
}

/**
 * The payment status of an order of the member, asked again every few seconds while nothing final has arrived (the callback of the provider is the confirmation) and for a bounded number
 * of times (`polling` says whether it is still asking). Pass `undefined` to keep it off. The whole `ApiResult` is kept, so the page can show the API's message.
 */
export function usePaymentStatus(orderId: number | undefined) {
  const client = useQueryClient()
  const key = storePaymentKeys.status(orderId ?? 0)
  const query = useQuery({
    queryKey: key,
    queryFn: () => storePaymentService.paymentStatus({ orderId: orderId ?? 0 }),
    enabled: orderId !== undefined,
    gcTime: 0,
    refetchInterval: (current) => (isFinalPaymentOutcome(paymentOutcomeOf(current.state.data?.data)) || current.state.dataUpdateCount >= STORE_PAYMENT_POLL.maxAttempts ? false : STORE_PAYMENT_POLL.intervalMs),
  })
  const updates = client.getQueryState(key)?.dataUpdateCount ?? 0
  return { ...query, polling: orderId !== undefined && !isFinalPaymentOutcome(paymentOutcomeOf(query.data?.data)) && updates < STORE_PAYMENT_POLL.maxAttempts }
}

//#endregion

//#region Settings and account (office)

export const usePaymentSettings = (enabled: boolean) =>
  useQuery({ queryKey: storePaymentKeys.settings, queryFn: () => storePaymentService.settings(), select: (result) => result.data, enabled })

export function useSavePaymentSettings() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StorePaymentSettingInput): Promise<ApiResult<StorePaymentSaveOutcome>> => storePaymentService.saveSettings(input), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

/** The MattMoney settings of the parish (flags only, never a key), read from the API every time the tab opens. */
export const usePaymentAccount = (enabled: boolean) =>
  useQuery({ queryKey: storePaymentKeys.account, queryFn: () => storePaymentService.account(), select: (result) => result.data, enabled, gcTime: 0 })

/** Saves the MattMoney settings; the keys in the input are write-only and are not kept by the hook. */
export function useSavePaymentAccount() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StorePaymentAccountInput): Promise<ApiResult<StorePaymentSaveOutcome>> => storePaymentService.saveAccount(input), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

//#endregion

//#region Queue, detail and report (office)

export const usePayments = (query: StorePaymentQuery) =>
  useQuery({ queryKey: storePaymentKeys.payments(query), queryFn: () => storePaymentService.payments(query), select: (result) => result.data, placeholderData: keepPreviousData })

/** The `.xlsx` of the payment queue. */
export function usePaymentsExport() {
  return useMutation({ mutationFn: (query: StorePaymentQuery): Promise<Blob> => storePaymentService.exportPayments(query) })
}

/** One payment with its events, refunds and history, read every time its dialog opens. */
export const usePayment = (attemptId: number | undefined) =>
  useQuery({ queryKey: storePaymentKeys.payment(attemptId ?? 0), queryFn: () => storePaymentService.payment(attemptId ?? 0), select: (result) => result.data, enabled: attemptId !== undefined, gcTime: 0 })

export const usePaymentReport = (query: StorePaymentReportQuery) =>
  useQuery({ queryKey: storePaymentKeys.report(query), queryFn: () => storePaymentService.report(query), select: (result) => result.data, placeholderData: keepPreviousData })

//#endregion

//#region Refunds (office)

export function useRequestRefund() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StorePaymentRefundRequestInput): Promise<ApiResult<StorePaymentRefundOutcome>> => storePaymentService.requestRefund(input), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

export function useRetryRefund() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StorePaymentRefundRetryInput): Promise<ApiResult<StorePaymentRefundRecord>> => storePaymentService.retryRefund(input), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

export function useMarkRefundDone() {
  const client = useQueryClient()
  return useMutation({ mutationFn: (input: StorePaymentRefundDoneInput): Promise<ApiResult<StorePaymentRefundRecord>> => storePaymentService.markRefundDone(input), onSuccess: () => client.invalidateQueries({ queryKey: virtualStoreKeys.all }) })
}

//#endregion

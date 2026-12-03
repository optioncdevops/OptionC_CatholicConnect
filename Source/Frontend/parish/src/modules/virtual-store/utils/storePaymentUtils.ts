import type { TableState } from '@app/components/dataTable'
import type { BadgeTone } from '@app/components/ui'
import { parseUtcInstant } from '@app/utilities/timeZone'
import { emptyToUndefined, idToText, intToText, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { StoreShopOptions } from '../types/StoreOrders.types'
import type {
  StorePaymentAccount, StorePaymentAccountFormValues, StorePaymentAccountInput, StorePaymentCheckout, StorePaymentFilters, StorePaymentOutcome, StorePaymentQuery, StorePaymentRefundDoneFormValues,
  StorePaymentRefundDoneInput, StorePaymentRefundFormValues, StorePaymentRefundRequestInput, StorePaymentReportQuery, StorePaymentReturnInput, StorePaymentSetting, StorePaymentSettingFormValues,
  StorePaymentSettingInput, StorePaymentStartMemo, StorePaymentStatus, StorePaymentsSubTab,
} from '../types/StorePayment.types'
import { STORE_ORDER_STATUS } from '../validators/StoreOrders.validator'
import { STORE_ATTEMPT_STATUS, STORE_ORDER_PAYMENT_STATUS, STORE_PAYMENT_MODE, STORE_REFUND_STATUS } from '../validators/StorePayment.validator'

//#region Constants

/** The routes the payment screens use: the rights row of the online payment feature (126) and the page the hosted page returns to (the Return URL the API is configured with). */
export const STORE_PAYMENT_PATHS = Object.freeze({ rights: '/virtual-store/payments', returnPage: '/virtual-store/payment-return', returnRoute: 'virtual-store/payment-return' } as const)

/** The name of the Excel file of the payment queue. */
export const STORE_PAYMENTS_EXPORT_FILE = 'virtual-store-payments.xlsx'

/** The sub-tabs of the Payments tab of the office, in order. */
export const STORE_PAYMENTS_TABS: readonly { key: StorePaymentsSubTab; id: string; label: string }[] = Object.freeze([
  { key: 'queue', id: 'tabStorePaymentsQueue', label: 'Payment Queue' },
  { key: 'report', id: 'tabStorePaymentsReport', label: 'Payment Report' },
])

/** How the return page asks for the payment status: every 3 seconds, at most 30 times (90 seconds); then it shows the state it has and offers Check Again. */
export const STORE_PAYMENT_POLL = Object.freeze({ intervalMs: 3000, maxAttempts: 30 } as const)

/** The words of the two ways an order is paid. */
export const STORE_PAYMENT_MODE_LABEL: Record<number, string> = {
  [STORE_PAYMENT_MODE.handover]: 'Pay In Person',
  [STORE_PAYMENT_MODE.online]: 'Pay Online',
}

/** The label and tone of the payment status of an order. */
export const STORE_ORDER_PAYMENT_STATUS_VIEW: Record<number, { label: string; tone: BadgeTone }> = {
  [STORE_ORDER_PAYMENT_STATUS.notApplicable]: { label: 'Not Paid Online', tone: 'neutral' },
  [STORE_ORDER_PAYMENT_STATUS.awaiting]: { label: 'Awaiting Payment', tone: 'warning' },
  [STORE_ORDER_PAYMENT_STATUS.paid]: { label: 'Paid Online', tone: 'success' },
  [STORE_ORDER_PAYMENT_STATUS.partiallyRefunded]: { label: 'Partially Refunded', tone: 'info' },
  [STORE_ORDER_PAYMENT_STATUS.refunded]: { label: 'Refunded', tone: 'neutral' },
}

/** The label and tone of the status of a payment attempt. */
export const STORE_ATTEMPT_STATUS_VIEW: Record<number, { label: string; tone: BadgeTone }> = {
  [STORE_ATTEMPT_STATUS.created]: { label: 'Created', tone: 'neutral' },
  [STORE_ATTEMPT_STATUS.redirected]: { label: 'Awaiting Payment', tone: 'warning' },
  [STORE_ATTEMPT_STATUS.processing]: { label: 'Processing', tone: 'info' },
  [STORE_ATTEMPT_STATUS.paid]: { label: 'Paid', tone: 'success' },
  [STORE_ATTEMPT_STATUS.failed]: { label: 'Failed', tone: 'danger' },
  [STORE_ATTEMPT_STATUS.cancelled]: { label: 'Cancelled', tone: 'neutral' },
  [STORE_ATTEMPT_STATUS.expired]: { label: 'Expired', tone: 'neutral' },
  [STORE_ATTEMPT_STATUS.reversed]: { label: 'Reversed', tone: 'warning' },
  [STORE_ATTEMPT_STATUS.disputed]: { label: 'Disputed', tone: 'danger' },
}

/** The statuses the payment queue can be filtered by. */
export const STORE_ATTEMPT_STATUS_OPTIONS: readonly { value: string; label: string }[] = Object.freeze(
  Object.entries(STORE_ATTEMPT_STATUS_VIEW).map(([value, view]) => ({ value, label: view.label })),
)

/** The label and tone of the status of a refund. */
export const STORE_REFUND_STATUS_VIEW: Record<number, { label: string; tone: BadgeTone }> = {
  [STORE_REFUND_STATUS.requested]: { label: 'Requested', tone: 'info' },
  [STORE_REFUND_STATUS.sent]: { label: 'Sent', tone: 'info' },
  [STORE_REFUND_STATUS.done]: { label: 'Done', tone: 'success' },
  [STORE_REFUND_STATUS.failed]: { label: 'Failed', tone: 'danger' },
  [STORE_REFUND_STATUS.manualPending]: { label: 'Manual Refund Needed', tone: 'danger' },
}

/** Why an attempt failed (fixed codes; the processor's own text is never kept). */
export const STORE_PAYMENT_FAILURE_LABEL: Record<number, string> = { 1: 'Card Declined', 2: 'Provider Start Failed', 4: 'Amount Mismatch' }

/** Why a refund failed (fixed codes). */
export const STORE_REFUND_FAILURE_LABEL: Record<number, string> = { 1: 'Provider Unavailable', 2: 'Declined By Provider', 3: 'Retries Exhausted', 4: 'Manual Refund' }

/** How the return page names what it found: the label and tone of the badge and of the alert. */
export const STORE_PAYMENT_OUTCOME_VIEW: Record<StorePaymentOutcome, { label: string; tone: 'success' | 'info' | 'warning' | 'danger'; hint: string }> = {
  paid: { label: 'Payment Received', tone: 'success', hint: 'Your payment was received and your order is placed.' },
  confirming: { label: 'Being Confirmed', tone: 'info', hint: 'The payment provider is confirming your payment.' },
  waiting: { label: 'Waiting For Confirmation', tone: 'info', hint: 'We have not heard from the payment provider yet.' },
  failed: { label: 'Payment Not Completed', tone: 'danger', hint: 'The payment was not completed. You can try again while the order is held.' },
  expired: { label: 'Order Expired Or Cancelled', tone: 'warning', hint: 'The order expired or was cancelled. Place a new order to buy these items.' },
}

/** The key under which the page remembers the order it sent to the hosted page (session only). */
const START_MEMO_KEY = 'virtual-store.payment-start'

//#endregion

//#region Status

/** True when the order was paid online (fully or partly refunded included): it takes no second payment at hand-over. */
export const isPaidOnline = (paymentMode: number, paymentStatus: number): boolean =>
  paymentMode === STORE_PAYMENT_MODE.online && paymentStatus >= STORE_ORDER_PAYMENT_STATUS.paid

/** True when the payment of an online order was returned to the card (no money is held for the order any more). */
export const isPaymentRefunded = (paymentStatus: number): boolean => paymentStatus === STORE_ORDER_PAYMENT_STATUS.refunded

/** The payment status badge text for a row or a header: paid, awaiting, refunded; or `-` when the order was not an online one. */
export const orderPaymentLabel = (paymentMode: number, paymentStatus: number): string =>
  paymentMode === STORE_PAYMENT_MODE.online ? (STORE_ORDER_PAYMENT_STATUS_VIEW[paymentStatus]?.label ?? '-') : '-'

/** The whole minutes left until a hold ends, as `12 Minutes Left`, or an empty text when there is no end or it has passed. */
export const timeLeftText = (holdEndsAt: string | null | undefined): string => {
  const end = parseUtcInstant(holdEndsAt)
  if (end === null) return ''
  const minutes = Math.ceil((end.getTime() - Date.now()) / 60000)
  if (minutes <= 0) return ''
  return `${String(minutes)} ${minutes === 1 ? 'Minute' : 'Minutes'} Left`
}

/** What the return page found: paid, being confirmed, failed, expired or cancelled; `waiting` while nothing final has arrived. */
export const paymentOutcomeOf = (status: StorePaymentStatus | undefined): StorePaymentOutcome => {
  if (!status) return 'waiting'
  if (status.paymentStatus >= STORE_ORDER_PAYMENT_STATUS.paid) return 'paid'
  if (status.orderStatus === STORE_ORDER_STATUS.cancelled) return 'expired'
  if (status.isBeingConfirmed || status.latestAttemptStatus === STORE_ATTEMPT_STATUS.processing) return 'confirming'
  if (status.latestAttemptStatus === STORE_ATTEMPT_STATUS.failed || status.latestAttemptStatus === STORE_ATTEMPT_STATUS.cancelled || status.latestAttemptStatus === STORE_ATTEMPT_STATUS.expired) return 'failed'
  return 'waiting'
}

/** True when polling can stop: the payment is paid, failed, or the order is gone. */
export const isFinalPaymentOutcome = (outcome: StorePaymentOutcome): boolean => outcome === 'paid' || outcome === 'failed' || outcome === 'expired'

//#endregion

//#region Cart

/** The way the member pays the order being placed: online by card, when the parish can take it. Empty while online payment is off or not ready: then orders cannot be placed. */
export const paymentChoices = (options: StoreShopOptions | undefined): { value: string; label: string }[] =>
  options?.onlinePaymentAvailable ? [{ value: String(STORE_PAYMENT_MODE.online), label: 'Pay Online Now' }] : []

/** The payment mode to send: the one chosen when it is on offer, else the first on offer, else at hand-over (online payment off: the order is placed as before). */
export const effectivePaymentMode = (value: string, choices: readonly { value: string }[]): number =>
  toPositiveInt(choices.some((choice) => choice.value === value) ? value : choices[0]?.value) ?? STORE_PAYMENT_MODE.handover

/** True when the payment mode is the online one. */
export const isOnlineMode = (paymentMode: number): boolean => paymentMode === STORE_PAYMENT_MODE.online

/** The body of `StartPayment`. */
export const toStartPaymentInput = (orderId: number, idempotencyKey: string) => ({ orderId, idempotencyKey })

//#endregion

//#region Hosted page and return

/**
 * Sends the browser to the hosted payment page (a full-page redirect: card details are entered only there, never in this app). Only an absolute https or http address is followed.
 * Before leaving it remembers the order and the attempt for the session, because the return address carries the attempt and not the order. Returns `false` when the address is not usable.
 */
export const goToHostedPage = (checkout: StorePaymentCheckout): boolean => {
  let url: URL
  try {
    url = new URL(checkout.redirectUrl)
  } catch {
    return false
  }
  if (url.protocol !== 'https:' && url.protocol !== 'http:') return false
  const memo: StorePaymentStartMemo = { orderId: checkout.orderId, attemptId: checkout.attemptId }
  try {
    sessionStorage.setItem(START_MEMO_KEY, JSON.stringify(memo))
  } catch {
    // Storage can be blocked: the return page then sends the member to My Orders, where the status is read.
  }
  window.location.assign(url.href)
  return true
}

/** The order and attempt remembered by `goToHostedPage` in this session, or `undefined`. */
export const recallPaymentStart = (): StorePaymentStartMemo | undefined => {
  try {
    const parsed: unknown = JSON.parse(sessionStorage.getItem(START_MEMO_KEY) ?? 'null')
    if (typeof parsed !== 'object' || parsed === null || !('orderId' in parsed) || !('attemptId' in parsed)) return undefined
    const { orderId, attemptId } = parsed
    return typeof orderId === 'number' && typeof attemptId === 'number' ? { orderId, attemptId } : undefined
  } catch {
    return undefined
  }
}

/** Forgets the remembered start once the return page has used it. */
export const forgetPaymentStart = (): void => {
  try {
    sessionStorage.removeItem(START_MEMO_KEY)
  } catch {
    // Nothing to forget when storage is blocked.
  }
}

/** One value of the return address, whatever the case of its name (`PaymentId` or `paymentId`). */
const returnValue = (params: URLSearchParams, name: string): string | undefined => {
  for (const [key, value] of params) if (key.toLowerCase() === name) return value
  return undefined
}

/** A whole number of the return address, or `undefined`. */
const returnInteger = (params: URLSearchParams, name: string): number | undefined => {
  const value = toNumberOrUndefined(returnValue(params, name))
  return value !== undefined && Number.isSafeInteger(value) ? value : undefined
}

/** The attempt (`PaymentId`) the hosted page came back for, or `undefined`. */
export const returnPaymentId = (search: string): number | undefined => returnInteger(new URLSearchParams(search), 'paymentid')

/** The body of `ConfirmReturn` from the return address and the order the member started; `undefined` when a signed value is missing. The signature is only passed on, never shown or logged. */
export const parsePaymentReturn = (search: string, orderId: number): StorePaymentReturnInput | undefined => {
  const params = new URLSearchParams(search)
  const paymentId = returnInteger(params, 'paymentid')
  const partnerUserId = returnInteger(params, 'partneruserid')
  const mmUserId = returnInteger(params, 'mmuserid')
  const resultCode = returnInteger(params, 'resultcode')
  const t = returnInteger(params, 't')
  const sig = emptyToUndefined(returnValue(params, 'sig'))
  if (paymentId === undefined || partnerUserId === undefined || mmUserId === undefined || resultCode === undefined || t === undefined || sig === undefined) return undefined
  return { orderId, paymentId, partnerUserId, mmUserId, resultCode, refId: emptyToUndefined(returnValue(params, 'refid')), totalAmount: emptyToUndefined(returnValue(params, 'totalamount')), t, sig }
}

//#endregion

//#region Queries

/** No filter on the payment queue. */
export const emptyStorePaymentFilters = (): StorePaymentFilters => ({ attemptStatus: '', dateFrom: '', dateTo: '' })

/** The query of the payment queue: the table state (newest first until a column is chosen: the API's default) and the filters. */
export const toPaymentQuery = (filters: StorePaymentFilters, state: TableState): StorePaymentQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
  attemptStatus: toPositiveInt(filters.attemptStatus),
  dateFrom: emptyToUndefined(filters.dateFrom),
  dateTo: emptyToUndefined(filters.dateTo),
})

/** The query of the payment report. */
export const toPaymentReportQuery = (dateFrom: string, dateTo: string): StorePaymentReportQuery => ({ dateFrom: emptyToUndefined(dateFrom), dateTo: emptyToUndefined(dateTo) })

//#endregion

//#region Form values and bodies

/** The Payment Settings form before the settings are read: online payment off, pay at pickup on, a 30 minute hold. */
export const emptyStorePaymentSetting = (): StorePaymentSettingFormValues => ({ onlinePaymentEnabled: false, allowPayAtPickup: false, paymentHoldMinutes: '30' })

/** The Payment Settings form for settings read from the API. */
export const toPaymentSettingFormValues = (setting: StorePaymentSetting): StorePaymentSettingFormValues => ({
  onlinePaymentEnabled: setting.onlinePaymentEnabled,
  allowPayAtPickup: setting.allowPayAtPickup,
  paymentHoldMinutes: intToText(setting.paymentHoldMinutes),
})

/** The body of `SavePaymentSettings`. */
export const toPaymentSettingInput = (v: StorePaymentSettingFormValues): StorePaymentSettingInput => ({
  onlinePaymentEnabled: v.onlinePaymentEnabled,
  allowPayAtPickup: false,
  paymentHoldMinutes: toPositiveInt(v.paymentHoldMinutes) ?? 0,
})

/** The MattMoney form: the key boxes always start empty (a saved key is never read back). */
export const toPaymentAccountFormValues = (account: StorePaymentAccount | undefined): StorePaymentAccountFormValues => ({
  providerOrganizationId: idToText(account?.providerOrganizationId),
  orgKey: '',
  appKey: '',
  isCardEnabled: account?.isCardEnabled ?? false,
  isAchEnabled: account?.isAchEnabled ?? false,
})

/** The body of `SavePaymentAccount`: a blank key is `null`, which keeps the saved key. */
export const toPaymentAccountInput = (v: StorePaymentAccountFormValues): StorePaymentAccountInput => ({
  providerOrganizationId: toPositiveInt(v.providerOrganizationId) ?? 0,
  orgKey: emptyToUndefined(v.orgKey) ?? null,
  appKey: emptyToUndefined(v.appKey) ?? null,
  isCardEnabled: v.isCardEnabled,
  isAchEnabled: v.isAchEnabled,
})

/** "Enabled" / "Disabled" beside a switch. */
export const switchStateText = (enabled: boolean): string => (enabled ? 'Enabled' : 'Disabled')

/** The empty Request Refund form (an empty amount refunds what is left). */
export const emptyStorePaymentRefundForm = (): StorePaymentRefundFormValues => ({ amount: '', reason: '' })

/** The body of `RequestRefund` for a cancelled paid order. */
export const toRefundRequestInput = (orderId: number, v: StorePaymentRefundFormValues, idempotencyKey: string): StorePaymentRefundRequestInput => ({
  orderId,
  amount: toNumberOrUndefined(v.amount),
  reason: v.reason.trim(),
  idempotencyKey,
})

/** The empty Mark Refund Done form. */
export const emptyStorePaymentRefundDoneForm = (): StorePaymentRefundDoneFormValues => ({ gatewayRefundReference: '' })

/** The body of `MarkRefundDone`. */
export const toRefundDoneInput = (refundId: number, v: StorePaymentRefundDoneFormValues): StorePaymentRefundDoneInput => ({ refundId, gatewayRefundReference: v.gatewayRefundReference.trim() })

//#endregion

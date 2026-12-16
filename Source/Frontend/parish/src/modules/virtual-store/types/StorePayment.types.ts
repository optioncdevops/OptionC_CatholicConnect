import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'

//#region Member checkout

/** The body of `StartPayment`: the order and a key of this attempt (a new key closes the open attempt and opens a new one). The amount is never sent: the server uses the stored order total. */
export interface StorePaymentStartInput {
  orderId: number
  idempotencyKey: string
}

/** The answer of `StartPayment`: where the browser goes (the hosted payment page; card details are entered only there) and the attempt that was opened. */
export interface StorePaymentCheckout {
  redirectUrl: string
  attemptId: number
  paymentNumber: string
  orderId: number
  pageExpiresAt: string
}

/** The payment status of one order of the member (`GetPaymentStatus`, `ConfirmReturn`): no gateway data. */
export interface StorePaymentStatus {
  orderId: number
  orderNumber: string
  orderStatus: number
  statusName: string
  paymentMode: number
  paymentStatus: number
  paymentStatusName: string
  amount: number
  currency: string | null
  paidAt: string | null
  holdEndsAt: string | null
  canRetry: boolean
  attemptCount: number
  latestAttemptStatus: number | null
  latestFailureCode: number | null
  isBeingConfirmed: boolean
  refundPending: boolean
}

/** The query of `GetPaymentStatus`. */
export interface StorePaymentStatusQuery {
  orderId: number
}

/** The signed values the hosted page puts on the return address (`ConfirmReturn`); the server checks the signature and the age, and a return is a hint, never proof of payment. */
export interface StorePaymentReturnInput {
  orderId: number
  paymentId: number
  partnerUserId: number
  mmUserId: number
  resultCode: number
  refId?: string
  totalAmount?: string
  t: number
  sig: string
}

/** What the page remembers of a started payment, so the return page can name the order (the return address carries the attempt, not the order). Ids only: no secret and no card data. */
export interface StorePaymentStartMemo {
  orderId: number
  attemptId: number
}

/** How the return page reads the payment status: paid, being confirmed, failed, or expired or cancelled; `waiting` while nothing final has arrived yet. */
export type StorePaymentOutcome = 'paid' | 'confirming' | 'waiting' | 'failed' | 'expired'

//#endregion

//#region Settings and account (office)

/** The payment settings of the parish and the status of its merchant account (`GetPaymentSettings`); the merchant key is never sent. */
export interface StorePaymentSetting {
  onlinePaymentEnabled: boolean
  allowPayAtPickup: boolean
  paymentHoldMinutes: number
  updatedAt: string | null
  hasAccount: boolean
  providerOrganizationId: number | null
  hasKey: boolean
  isActive: boolean
  isCardEnabled: boolean
  lastSettingsPushAt: string | null
  canPay: boolean
  /** The API's own answer: the account is active, holds both keys and takes a method, so online payment can be turned on. */
  accountReady: boolean
}

/** The body of `SavePaymentSettings`. */
export interface StorePaymentSettingInput {
  onlinePaymentEnabled: boolean
  allowPayAtPickup: boolean
  paymentHoldMinutes: number
}

/** The values of the Payment Settings form (the hold in minutes as text). */
export interface StorePaymentSettingFormValues {
  onlinePaymentEnabled: boolean
  allowPayAtPickup: boolean
  paymentHoldMinutes: string
}

/** The MattMoney settings of the parish (`GetPaymentAccount`, a copy of Donor's Payment Settings): the keys themselves are never sent, only whether one is saved. */
export interface StorePaymentAccount {
  parishId: number
  providerOrganizationId: number | null
  hasOrgKey: boolean
  hasAppKey: boolean
  isCardEnabled: boolean
  isAchEnabled: boolean
  settingsUpdatedOn: string | null
}

/** The body of `SavePaymentAccount`: `orgKey` and `appKey` are write-only, `null` keeps the saved key. */
export interface StorePaymentAccountInput {
  providerOrganizationId: number
  orgKey: string | null
  appKey: string | null
  isCardEnabled: boolean
  isAchEnabled: boolean
}

/** The values of the MattMoney form: the keys are typed here only and are cleared as soon as the form is saved. */
export interface StorePaymentAccountFormValues {
  providerOrganizationId: string
  orgKey: string
  appKey: string
  isCardEnabled: boolean
  isAchEnabled: boolean
}

/** The outcome of `SavePaymentSettings` and `SavePaymentAccount` (the key flags and `canPay` only for the account). */
export interface StorePaymentSaveOutcome {
  result: number
  hasOrgKey?: boolean
  hasAppKey?: boolean
  canPay?: boolean
}

//#endregion

//#region Queue, detail and report (office)

/** One row of the payment queue (`GetPayments`). */
export interface StorePaymentRow {
  attemptId: number
  paymentNumber: string
  orderId: number
  orderNumber: string
  memberId: number
  memberName: string
  amount: number
  currency: string | null
  status: number
  statusName: string
  failureCode: number | null
  isExtra: boolean
  hasMismatch: boolean
  createdAt: string
  updatedAt: string
  paidAt: string | null
  refundedAmount: number
  openRefundCount: number
}

/** The cards of the payment queue. */
export interface StorePaymentCards {
  awaitingCount: number
  paidCount: number
  failedCount: number
  reversedCount: number
  disputedCount: number
  refundPendingCount: number
  manualPendingCount: number
}

/** The answer of `GetPayments`: one page and the cards. */
export interface StorePaymentQueue {
  page: PagedResult<StorePaymentRow>
  cards: StorePaymentCards
}

/** The query of the payment queue (`attemptStatus` 1 to 9, days as `yyyy-MM-dd`). */
export interface StorePaymentQuery extends PageQuery {
  attemptStatus?: number
  dateFrom?: string
  dateTo?: string
}

/** The values of the filters of the payment queue (numbers and dates as text). */
export interface StorePaymentFilters {
  attemptStatus: string
  dateFrom: string
  dateTo: string
}

/** The header of one payment (`GetPayment`). */
export interface StorePaymentHeader extends StorePaymentRow {
  orderStatus: number
  orderPaymentStatus: number
  orderTotal: number
  gatewayReference: string | null
  accountType: number | null
  pageExpiresAt: string | null
  refundableAmount: number
}

/** One event the gateway sent about a payment (the body is never kept or shown). */
export interface StorePaymentEvent {
  eventId: number
  gatewayStatus: number
  gatewayStatusName: string
  outcome: number
  outcomeName: string
  amount: number | null
  receivedAt: string
  receivedCount: number
  lastReceivedAt: string
}

/** One refund of a payment. */
export interface StorePaymentRefund {
  refundId: number
  refundNumber: string
  returnId: number | null
  amount: number
  reason: string
  kind: number
  kindName: string
  status: number
  statusName: string
  gatewayRefundReference: string | null
  failureCode: number | null
  attemptCount: number
  nextRetryAt: string | null
  approvedBy: number | null
  approvedByName: string | null
  createdAt: string
  updatedAt: string
  doneAt: string | null
}

/** One step of the history of a payment or of a refund (`refundId` is set for a refund). */
export interface StorePaymentHistory {
  historyId: number
  refundId: number | null
  fromStatus: number | null
  toStatus: number
  note: string | null
  changedBy: number | null
  changedAt: string
}

/** One payment with its events, refunds and history (`GetPayment`). */
export interface StorePaymentDetail {
  header: StorePaymentHeader
  events: StorePaymentEvent[]
  refunds: StorePaymentRefund[]
  history: StorePaymentHistory[]
}

/** The figures of the payment report. */
export interface StorePaymentReportTotals {
  paidCount: number
  paidAmount: number
  refundedCount: number
  refundedAmount: number
  netAmount: number
  failedCount: number
}

/** One day of the payment report. */
export interface StorePaymentReportDay extends StorePaymentReportTotals {
  day: string
}

/** The answer of `GetPaymentReport`: the days, newest first, and the totals. */
export interface StorePaymentReport {
  days: StorePaymentReportDay[]
  totals: StorePaymentReportTotals
}

/** The query of the payment report (days as `yyyy-MM-dd`; empty is the last 30 days). */
export interface StorePaymentReportQuery {
  dateFrom?: string
  dateTo?: string
}

/** The body of `RequestRefund`: the cancelled paid order (`amount` empty = what is left); the key makes a retry safe. */
export interface StorePaymentRefundRequestInput {
  orderId: number
  amount?: number
  reason: string
  idempotencyKey: string
}

/** The values of the Request Refund form (the amount as text; empty refunds what is left). */
export interface StorePaymentRefundFormValues {
  amount: string
  reason: string
}

/** The body of `RetryRefund`. */
export interface StorePaymentRefundRetryInput {
  refundId: number
  attemptId: number
}

/** The body of `MarkRefundDone`: the reference typed from the provider's own admin. */
export interface StorePaymentRefundDoneInput {
  refundId: number
  gatewayRefundReference: string
}

/** The values of the Mark Refund Done form. */
export interface StorePaymentRefundDoneFormValues {
  gatewayRefundReference: string
}

/** The outcome of `RequestRefund`. */
export interface StorePaymentRefundOutcome {
  result: number
  refundId: number | null
  refundNumber: string | null
  amount: number | null
  status: number | null
  replayed: boolean
}

/** The outcome of `RetryRefund` and `MarkRefundDone`. */
export interface StorePaymentRefundRecord {
  result: number
  refundId: number | null
  status: number | null
  attemptId: number | null
  orderId: number | null
  paymentStatus: number | null
}

//#endregion

//#region Tabs

/** The sub-tabs of the Payments tab of the office. */
export type StorePaymentsSubTab = 'queue' | 'report'

//#endregion

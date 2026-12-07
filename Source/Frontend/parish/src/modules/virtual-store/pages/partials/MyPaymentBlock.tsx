import { Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, SecondaryCard } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import type { StoreMyOrderHeader } from '../../types/StoreOrders.types'
import { isAwaitingPayment } from '../../utils/storeOrdersUtils'
import { STORE_ORDER_PAYMENT_STATUS_VIEW, isPaidOnline, timeLeftText } from '../../utils/storePaymentUtils'
import { STORE_ORDER_PAYMENT_STATUS } from '../../validators/StorePayment.validator'
import { PayNowButton } from './PayNowButton'

export interface MyPaymentBlockProps {
  header: StoreMyOrderHeader
  pageTitle: string
}

/**
 * The online payment part of My Order: the payment status, for an order that waits for its payment the time left and Pay Now (a new attempt: an earlier one that failed, was cancelled or
 * expired does not block it), for a paid order the date, and the refund state of a cancelled paid order. It never shows card data or gateway details.
 */
export function MyPaymentBlock({ header, pageTitle }: MyPaymentBlockProps) {
  //#region Render
  const awaiting = isAwaitingPayment(header.status)
  const view = STORE_ORDER_PAYMENT_STATUS_VIEW[header.paymentStatus]
  const timeLeft = timeLeftText(header.holdEndsAt)
  return (
    <SecondaryCard id="cardMyOrderPayment">
      <Stack gap={3}>
        <Row gap={3} wrap>
          <Text id="txtMyOrderPaymentTitle" weight="semibold">Online Payment</Text>
          <Badge tone={view?.tone ?? 'neutral'}>{view?.label ?? '-'}</Badge>
          <Show when={header.refundPending}>
            <Badge tone="warning">Refund Pending</Badge>
          </Show>
        </Row>
        <Show when={awaiting}>
          <Stack gap={1}>
            <Show when={header.holdEndsAt}>
              <Text id="txtMyOrderPayBefore" tone="muted">{`Pay Before ${formatUtcDateTime(header.holdEndsAt)}${timeLeft === '' ? '' : ` (${timeLeft})`}`}</Text>
            </Show>
            <Show when={header.attemptCount > 0}>
              <Text id="txtMyOrderPaymentAttempts" tone="muted">{`Payment Attempts: ${String(header.attemptCount)}`}</Text>
            </Show>
          </Stack>
          <Show when={header.attemptCount > 0 && !header.canRetry && timeLeft !== ''}>
            <Text id="txtMyOrderPaymentProcessing" tone="muted">Payment processing. We will notify you when it is confirmed. You do not need to pay again.</Text>
          </Show>
          <Show when={header.canRetry}>
            <Row gap={2}>
              <PayNowButton id="btnPayMyOrderNow" orderId={header.orderId} pageTitle={pageTitle} label={header.attemptCount > 0 ? 'Try Again' : 'Pay Now'} />
            </Row>
          </Show>
        </Show>
        <Show when={isPaidOnline(header.paymentMode, header.paymentStatus) || header.paymentStatus === STORE_ORDER_PAYMENT_STATUS.refunded}>
          <Show when={header.paidAt}>
            <Text id="txtMyOrderPaidAt" tone="muted">{`Paid On ${formatUtcDateTime(header.paidAt)}`}</Text>
          </Show>
        </Show>
      </Stack>
    </SecondaryCard>
  )
  //#endregion
}

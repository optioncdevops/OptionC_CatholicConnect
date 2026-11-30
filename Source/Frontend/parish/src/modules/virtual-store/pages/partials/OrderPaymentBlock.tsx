import { useState } from 'react'
import { CreditCard } from '@app/components/icons/fontAwesome'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, Button, Icon } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import type { StoreOfficeOrderHeader } from '../../types/StoreOrders.types'
import { STORE_ORDER_PAYMENT_STATUS_VIEW, STORE_PAYMENT_MODE_LABEL, isPaidOnline } from '../../utils/storePaymentUtils'
import { moneyText } from '../../utils/storeSalesUtils'
import { STORE_PAYMENT_MODE } from '../../validators/StorePayment.validator'
import { OrderSectionCard } from './OrderSectionCard'
import { PaymentDetailModal } from './PaymentDetailModal'

export interface OrderPaymentBlockProps {
  header: StoreOfficeOrderHeader
  pageTitle: string
  /** True with Read on the Store Online Payment feature (126): View Payment is shown. */
  canReadPayments: boolean
  /** True with Read/Write on features 126 and 121: the payment dialog can refund. */
  canRefund: boolean
}

/** The payment part of an order for the office: how it is paid, the payment status, the amount paid and refunded, a refund still on its way, and View Payment (the attempts, events and refunds) with the right. */
export function OrderPaymentBlock({ header, pageTitle, canReadPayments, canRefund }: OrderPaymentBlockProps) {
  //#region States
  const [attemptId, setAttemptId] = useState<number>()
  //#endregion

  //#region Render
  const view = STORE_ORDER_PAYMENT_STATUS_VIEW[header.paymentStatus]
  return (
    <OrderSectionCard id="cardOrderPayment" icon={CreditCard} title="Payment Method">
      <Stack gap={2}>
        <Row gap={3} wrap>
          <Text id="txtOrderPaymentMode" weight="semibold">{STORE_PAYMENT_MODE_LABEL[header.paymentMode] ?? '-'}</Text>
          <Show when={header.paymentMode === STORE_PAYMENT_MODE.online}>
            <Badge tone={view?.tone ?? 'neutral'}>{view?.label ?? '-'}</Badge>
          </Show>
          <Show when={header.refundPending}>
            <Badge tone="warning">Refund Pending</Badge>
          </Show>
        </Row>
        <Show when={isPaidOnline(header.paymentMode, header.paymentStatus) || header.paidAmount > 0}>
          <Text id="txtOrderPaidAmount" tone="muted">{`Paid ${moneyText(header.paidAmount, header.currency)}${header.paidAt ? ` On ${formatUtcDateTime(header.paidAt)}` : ''}`}</Text>
        </Show>
        <Show when={header.refundedAmount > 0}>
          <Text id="txtOrderRefundedAmount" tone="muted">{`Refunded ${moneyText(header.refundedAmount, header.currency)}`}</Text>
        </Show>
        <Show when={header.attemptCount > 0}>
          <Text id="txtOrderPaymentAttempts" tone="muted">{`Payment Attempts: ${String(header.attemptCount)}`}</Text>
        </Show>
        <Show when={canReadPayments && header.paymentAttemptId}>
          <Row gap={2}>
            <Button id="btnViewOrderPayment" size="sm" variant="outline" startIcon={<Icon as={CreditCard} />} onClick={() => { setAttemptId(header.paymentAttemptId ?? undefined) }}>View Payment</Button>
          </Row>
        </Show>
      </Stack>
      <PaymentDetailModal attemptId={attemptId} pageTitle={pageTitle} canRefund={canRefund} onClose={() => { setAttemptId(undefined) }} />
    </OrderSectionCard>
  )
  //#endregion
}

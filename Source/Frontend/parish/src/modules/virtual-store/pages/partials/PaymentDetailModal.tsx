import { useState } from 'react'
import { ClipboardList, History, RefreshCw, Undo2, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, Modal, PageSpinner, SecondaryCard } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { usePayment, useRetryRefund } from '../../hooks/useStorePayment'
import type { StorePaymentRefund } from '../../types/StorePayment.types'
import { STORE_ATTEMPT_STATUS_VIEW, STORE_ORDER_PAYMENT_STATUS_VIEW, STORE_PAYMENT_FAILURE_LABEL, STORE_REFUND_FAILURE_LABEL, STORE_REFUND_STATUS_VIEW } from '../../utils/storePaymentUtils'
import { moneyText } from '../../utils/storeSalesUtils'
import { STORE_ORDER_STATUS } from '../../validators/StoreOrders.validator'
import { STORE_REFUND_STATUS } from '../../validators/StorePayment.validator'
import { OrderSectionCard } from './OrderSectionCard'
import { PaymentRefundDoneModal } from './PaymentRefundDoneModal'
import { PaymentRefundModal } from './PaymentRefundModal'

export interface PaymentDetailModalProps {
  /** The payment to show; undefined keeps the dialog closed. */
  attemptId: number | undefined
  pageTitle: string
  /** True with Read/Write on the Store Online Payment feature (126) and on Store Returns (121): a refund can be requested, sent again or closed by hand. */
  canRefund: boolean
  onClose: () => void
}

/**
 * One payment for the office: the amount, status, order and member, the events the gateway sent (no body, no card data), the refunds and the history. With the right (126 Read/Write and
 * 121, the Admin and the Pastor) the office requests a refund for a cancelled paid order, sends a failed refund again or closes a manual refund with the provider's reference.
 */
export function PaymentDetailModal({ attemptId, pageTitle, canRefund, onClose }: PaymentDetailModalProps) {
  //#region Hooks
  const { data: payment, isLoading, error } = usePayment(attemptId)
  const retry = useRetryRefund()
  //#endregion

  //#region States
  const [refunding, setRefunding] = useState(false)
  const [closing, setClosing] = useState<{ refundId: number; refundNumber: string }>()
  //#endregion

  //#region Handlers
  const sendAgain = (refund: StorePaymentRefund) => {
    if (attemptId === undefined) return
    retry.mutate({ refundId: refund.refundId, attemptId }, { onSuccess: (result) => { notify.result(pageTitle, result) }, onError: (e) => { notify.failure(pageTitle, e) } })
  }
  //#endregion

  //#region Render
  const header = payment?.header
  const status = header ? STORE_ATTEMPT_STATUS_VIEW[header.status] : undefined
  const canRequest = canRefund && header !== undefined && header.orderStatus === STORE_ORDER_STATUS.cancelled && header.refundableAmount > 0
  return (
    <Modal
      id="dlgPaymentDetail"
      open={attemptId !== undefined}
      onClose={onClose}
      size="xl"
      title="Payment Details"
      description={header ? `Payment ${header.paymentNumber}` : undefined}
      footer={(
        <Row gap={2} justify="end" wrap>
          <Show when={canRequest}>
            <Button id="btnRequestPaymentRefund" variant="danger" startIcon={<Icon as={Undo2} />} onClick={() => { setRefunding(true) }}>Request Refund</Button>
          </Show>
          <Button id="btnClosePaymentDetail" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Close</Button>
        </Row>
      )}
    >
      <Show when={isLoading}><PageSpinner /></Show>
      <Show when={error}><Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert></Show>
      <Show when={payment}>
        {payment && header ? (
          <Stack gap={4}>
            <Row gap={3} wrap>
              <Badge tone={status?.tone ?? 'neutral'}>{status?.label ?? '-'}</Badge>
              <Show when={header.isExtra}><Badge tone="warning">Extra Payment</Badge></Show>
              <Show when={header.hasMismatch}><Badge tone="danger">Amount Mismatch</Badge></Show>
              <Text id="txtPaymentMember" weight="semibold">{header.memberName}</Text>
              <Text id="txtPaymentOrder" tone="muted">{`Order ${header.orderNumber}`}</Text>
            </Row>
            <SecondaryCard id="cardPaymentFigures">
              <Stack gap={1}>
                <Text id="txtPaymentAmount" size="lg" weight="bold">{`Amount: ${moneyText(header.amount, header.currency)}`}</Text>
                <Text id="txtPaymentOrderTotal" tone="muted">{`Order Total: ${moneyText(header.orderTotal, header.currency)}`}</Text>
                <Text id="txtPaymentRefunded" tone="muted">{`Refunded: ${moneyText(header.refundedAmount, header.currency)} - Left To Refund: ${moneyText(header.refundableAmount, header.currency)}`}</Text>
                <Text id="txtPaymentOrderPaymentStatus" tone="muted">{`Order Payment Status: ${STORE_ORDER_PAYMENT_STATUS_VIEW[header.orderPaymentStatus]?.label ?? '-'}`}</Text>
                <Text id="txtPaymentCreated" tone="muted">{`Started On ${formatUtcDateTime(header.createdAt)}`}</Text>
                <Show when={header.paidAt}>
                  <Text id="txtPaymentPaidAt" tone="muted">{`Paid On ${formatUtcDateTime(header.paidAt)}`}</Text>
                </Show>
                <Show when={header.gatewayReference}>
                  <Text id="txtPaymentGatewayReference" tone="muted" breakWords>{`Provider Reference: ${header.gatewayReference ?? ''}`}</Text>
                </Show>
                <Show when={header.failureCode}>
                  <Text id="txtPaymentFailure" tone="danger">{`Failure: ${STORE_PAYMENT_FAILURE_LABEL[header.failureCode ?? 0] ?? '-'}`}</Text>
                </Show>
              </Stack>
            </SecondaryCard>
            <OrderSectionCard id="cardPaymentRefunds" icon={Undo2} title="Refunds">
            <Stack gap={2}>
              <Show when={payment.refunds.length === 0}>
                <Text id="txtPaymentNoRefunds" tone="muted">No refund was requested for this payment.</Text>
              </Show>
              {payment.refunds.map((refund) => {
                const refundView = STORE_REFUND_STATUS_VIEW[refund.status]
                const handOpen = canRefund && (refund.status === STORE_REFUND_STATUS.failed || refund.status === STORE_REFUND_STATUS.manualPending)
                return (
                  <SecondaryCard key={refund.refundId} id={`cardPaymentRefund${String(refund.refundId)}`}>
                    <Stack gap={2}>
                      <Row gap={3} wrap>
                        <Text id={`txtPaymentRefundNumber${String(refund.refundId)}`} weight="semibold">{refund.refundNumber}</Text>
                        <Badge tone={refundView?.tone ?? 'neutral'}>{refundView?.label ?? '-'}</Badge>
                        <Text id={`txtPaymentRefundAmount${String(refund.refundId)}`}>{moneyText(refund.amount, header.currency)}</Text>
                        <Text id={`txtPaymentRefundKind${String(refund.refundId)}`} tone="muted">{refund.kindName}</Text>
                      </Row>
                      <Text id={`txtPaymentRefundReason${String(refund.refundId)}`} tone="muted">{`${refund.reason} - ${formatUtcDateTime(refund.createdAt)}${refund.approvedByName ? ` By ${refund.approvedByName}` : ''}`}</Text>
                      <Show when={refund.failureCode}>
                        <Text id={`txtPaymentRefundFailure${String(refund.refundId)}`} tone="danger">{STORE_REFUND_FAILURE_LABEL[refund.failureCode ?? 0] ?? '-'}</Text>
                      </Show>
                      <Show when={refund.gatewayRefundReference}>
                        <Text id={`txtPaymentRefundReference${String(refund.refundId)}`} tone="muted" breakWords>{`Provider Reference: ${refund.gatewayRefundReference ?? ''}`}</Text>
                      </Show>
                      <Show when={refund.nextRetryAt}>
                        <Text id={`txtPaymentRefundRetry${String(refund.refundId)}`} tone="muted">{`Next Try On ${formatUtcDateTime(refund.nextRetryAt)} (Tried ${String(refund.attemptCount)} Times)`}</Text>
                      </Show>
                      <Show when={handOpen}>
                        <Row gap={2} wrap>
                          <Show when={refund.status === STORE_REFUND_STATUS.failed}>
                            <Button id={`btnRetryPaymentRefund${String(refund.refundId)}`} size="sm" variant="outline" startIcon={<Icon as={RefreshCw} />} loading={retry.isPending} onClick={() => { sendAgain(refund) }}>Send Again</Button>
                          </Show>
                          <Button id={`btnMarkPaymentRefundDone${String(refund.refundId)}`} size="sm" variant="primary" onClick={() => { setClosing({ refundId: refund.refundId, refundNumber: refund.refundNumber }) }}>Mark Refund Done</Button>
                        </Row>
                      </Show>
                    </Stack>
                  </SecondaryCard>
                )
              })}
            </Stack>
            </OrderSectionCard>
            <OrderSectionCard id="cardPaymentEvents" icon={ClipboardList} title="Gateway Events">
            <Stack gap={1}>
              <Show when={payment.events.length === 0}>
                <Text id="txtPaymentNoEvents" tone="muted">The payment provider has not sent any event yet.</Text>
              </Show>
              {payment.events.map((event) => (
                <Text key={event.eventId} id={`txtPaymentEvent${String(event.eventId)}`} tone="muted">
                  {`${event.gatewayStatusName} - ${event.outcomeName} - ${formatUtcDateTime(event.receivedAt)}${event.receivedCount > 1 ? ` (Received ${String(event.receivedCount)} Times)` : ''}${event.amount === null ? '' : ` - ${moneyText(event.amount, header.currency)}`}`}
                </Text>
              ))}
            </Stack>
            </OrderSectionCard>
            <OrderSectionCard id="cardPaymentHistory" icon={History} title="History">
            <Stack gap={1}>
              {payment.history.map((step) => (
                <Text key={step.historyId} id={`txtPaymentHistory${String(step.historyId)}`} tone="muted">
                  {`${step.refundId === null ? (STORE_ATTEMPT_STATUS_VIEW[step.toStatus]?.label ?? '-') : (STORE_REFUND_STATUS_VIEW[step.toStatus]?.label ?? '-')}${step.refundId === null ? '' : ' (Refund)'} On ${formatUtcDateTime(step.changedAt)}${step.note ? ` - ${step.note}` : ''}`}
                </Text>
              ))}
            </Stack>
            </OrderSectionCard>
          </Stack>
        ) : null}
      </Show>
      <PaymentRefundModal target={refunding && header ? { orderId: header.orderId, orderNumber: header.orderNumber, refundableAmount: header.refundableAmount, currency: header.currency } : null} pageTitle={pageTitle} onClose={() => { setRefunding(false) }} />
      <PaymentRefundDoneModal refund={closing ?? null} pageTitle={pageTitle} onClose={() => { setClosing(undefined) }} />
    </Modal>
  )
  //#endregion
}

import { useCallback, useMemo, useState } from 'react'
import { Check, ClipboardList, History, RefreshCw, Undo2, X } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, Modal, PageSpinner, SecondaryCard } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { usePayment, useRetryRefund } from '../../hooks/useStorePayment'
import type { StorePaymentEvent, StorePaymentHistory, StorePaymentRefund } from '../../types/StorePayment.types'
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
  const retryMutate = retry.mutate
  const sendAgain = useCallback((refund: StorePaymentRefund) => {
    if (attemptId === undefined) return
    retryMutate({ refundId: refund.refundId, attemptId }, { onSuccess: (result) => { notify.result(pageTitle, result) }, onError: (e) => { notify.failure(pageTitle, e) } })
  }, [attemptId, pageTitle, retryMutate])
  //#endregion

  //#region Columns
  const currency = payment?.header.currency ?? null
  const retrying = retry.isPending
  const refundColumns = useMemo<ColumnDef<StorePaymentRefund>[]>(() => [
    actionsColumn<StorePaymentRefund>((row) => {
      const handOpen = canRefund && (row.status === STORE_REFUND_STATUS.failed || row.status === STORE_REFUND_STATUS.manualPending)
      if (!handOpen) return []
      const items = []
      if (row.status === STORE_REFUND_STATUS.failed) items.push({ key: 'retry', id: 'btnRetryPaymentRefund', label: 'Send Again', icon: <Icon as={RefreshCw} />, disabled: retrying, onSelect: () => { sendAgain(row) } })
      items.push({ key: 'done', id: 'btnMarkPaymentRefundDone', label: 'Mark Refund Done', icon: <Icon as={Check} />, onSelect: () => { setClosing({ refundId: row.refundId, refundNumber: row.refundNumber }) } })
      return items
    }, (row) => row.refundNumber),
    { id: 'refundNumber', header: 'Refund Number', accessorKey: 'refundNumber', enableSorting: false },
    { id: 'status', header: 'Status', accessorFn: (row) => row.status, cell: ({ row }) => <Badge tone={STORE_REFUND_STATUS_VIEW[row.original.status]?.tone ?? 'neutral'}>{STORE_REFUND_STATUS_VIEW[row.original.status]?.label ?? '-'}</Badge>, enableSorting: false },
    { id: 'amount', header: 'Amount', accessorFn: (row) => moneyText(row.amount, currency), enableSorting: false },
    { id: 'kind', header: 'Kind', accessorKey: 'kindName', enableSorting: false },
    { id: 'reason', header: 'Reason', accessorKey: 'reason', enableSorting: false },
    { id: 'requested', header: 'Requested On', accessorFn: (row) => `${formatUtcDateTime(row.createdAt)}${row.approvedByName ? ` By ${row.approvedByName}` : ''}`, enableSorting: false },
    { id: 'failure', header: 'Failure', accessorFn: (row) => (row.failureCode ? (STORE_REFUND_FAILURE_LABEL[row.failureCode] ?? '-') : '-'), enableSorting: false },
    { id: 'reference', header: 'Provider Reference', accessorFn: (row) => row.gatewayRefundReference ?? '-', enableSorting: false },
    { id: 'nextTry', header: 'Next Try On', accessorFn: (row) => (row.nextRetryAt ? `${formatUtcDateTime(row.nextRetryAt)} (Tried ${String(row.attemptCount)} Times)` : '-'), enableSorting: false },
  ], [canRefund, currency, retrying, sendAgain])

  const eventColumns = useMemo<ColumnDef<StorePaymentEvent>[]>(() => [
    { id: 'gatewayStatus', header: 'Provider Status', accessorKey: 'gatewayStatusName', enableSorting: false },
    { id: 'outcome', header: 'Outcome', accessorKey: 'outcomeName', enableSorting: false },
    { id: 'receivedAt', header: 'Received On', accessorFn: (row) => formatUtcDateTime(row.receivedAt), enableSorting: false },
    { id: 'receivedCount', header: 'Times Received', accessorKey: 'receivedCount', enableSorting: false },
    { id: 'amount', header: 'Amount', accessorFn: (row) => (row.amount === null ? '-' : moneyText(row.amount, currency)), enableSorting: false },
  ], [currency])

  const historyColumns = useMemo<ColumnDef<StorePaymentHistory>[]>(() => [
    { id: 'status', header: 'Status', accessorFn: (row) => `${row.refundId === null ? (STORE_ATTEMPT_STATUS_VIEW[row.toStatus]?.label ?? '-') : (STORE_REFUND_STATUS_VIEW[row.toStatus]?.label ?? '-')}${row.refundId === null ? '' : ' (Refund)'}`, enableSorting: false },
    { id: 'changedAt', header: 'Changed On', accessorFn: (row) => formatUtcDateTime(row.changedAt), enableSorting: false },
    { id: 'note', header: 'Note', accessorFn: (row) => row.note ?? '-', enableSorting: false },
  ], [])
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
              <DataTable id="tblPaymentRefunds" level="secondary" columns={refundColumns} initiallyHidden={['reference']} data={payment.refunds} getRowId={(row) => String(row.refundId)} searchable={false} hidePrint initialPageSize={100} emptyTitle="No Refunds" emptyDescription="No refund was requested for this payment." />
            </OrderSectionCard>
            <OrderSectionCard id="cardPaymentEvents" icon={ClipboardList} title="Gateway Events">
              <DataTable id="tblPaymentEvents" level="secondary" columns={eventColumns} data={payment.events} getRowId={(row) => String(row.eventId)} searchable={false} hidePrint initialPageSize={100} emptyTitle="No Events" emptyDescription="The payment provider has not sent any event yet." />
            </OrderSectionCard>
            <OrderSectionCard id="cardPaymentHistory" icon={History} title="History">
              <DataTable id="tblPaymentHistory" level="secondary" columns={historyColumns} data={payment.history} getRowId={(row) => String(row.historyId)} searchable={false} hidePrint initialPageSize={100} emptyTitle="No History" emptyDescription="This payment has no history yet." />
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

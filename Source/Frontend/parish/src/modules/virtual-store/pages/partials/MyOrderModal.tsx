import { useState } from 'react'
import { Ban, ClipboardList, History, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { useCancelMyOrder, useMyOrder } from '../../hooks/useStoreOrders'
import { STORE_FULFILMENT_LABEL } from '../../utils/storeDeliveryUtils'
import { STORE_ORDER_STATUS_VIEW, isDeliveryOrder, isOpenOrder, toMyOrderCancelInput } from '../../utils/storeOrdersUtils'
import { isOnlineMode, isPaidOnline } from '../../utils/storePaymentUtils'
import { OrderCancelModal } from './OrderCancelModal'
import { MyDeliveryBlock } from './MyDeliveryBlock'
import { MyPaymentBlock } from './MyPaymentBlock'
import { OrderHistoryList } from './OrderHistoryList'
import { OrderLinesTable } from './OrderLinesTable'
import { OrderSectionCard } from './OrderSectionCard'
import { OrderSummaryStrip } from './OrderSummaryStrip'
import { OrderTotalsCards } from './OrderTotalsCards'

export interface MyOrderModalProps {
  /** The order to show; undefined keeps the dialog closed. */
  orderId: number | undefined
  pageTitle: string
  onClose: () => void
}

/** One order of the signed-in member: the status, the hold time, the items with the prices saved when it was placed, the pickup instructions, the history and, until the order is packed, Cancel Order. */
export function MyOrderModal({ orderId, pageTitle, onClose }: MyOrderModalProps) {
  //#region Hooks
  const { data: order, isLoading, error } = useMyOrder(orderId)
  const cancel = useCancelMyOrder()
  //#endregion

  //#region States
  const [cancelling, setCancelling] = useState(false)
  //#endregion

  //#region Render
  const header = order?.header
  const delivered = header ? isDeliveryOrder(header.fulfilmentType) : false
  return (
    <Modal
      id="dlgMyOrder"
      open={orderId !== undefined}
      onClose={onClose}
      size="xl"
      title="Order Details"
      description={header ? `Order ${header.orderNumber}` : undefined}
      footer={(
        <Row gap={2} justify="end">
          <Show when={header?.canCancel}>
            <Button id="btnCancelMyOrder" variant="danger" startIcon={<Icon as={Ban} />} onClick={() => { setCancelling(true) }}>Cancel Order</Button>
          </Show>
          <Button id="btnCloseMyOrder" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Close</Button>
        </Row>
      )}
    >
      <Show when={isLoading}><PageSpinner /></Show>
      <Show when={error}><Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert></Show>
      <Show when={order}>
        {order && header ? (
          <Stack gap={4}>
            <OrderSummaryStrip
              statusLabel={STORE_ORDER_STATUS_VIEW[header.status]?.label ?? '-'}
              statusTone={STORE_ORDER_STATUS_VIEW[header.status]?.tone ?? 'neutral'}
              placedOn={formatUtcDateTime(header.createdAt)}
              heldUntil={isOpenOrder(header.status) && header.expiresAt !== null ? formatUtcDateTime(header.expiresAt) : undefined}
              fulfilmentLabel={STORE_FULFILMENT_LABEL[header.fulfilmentType]}
              receiptNumber={header.receiptNumber}
            />
            <Show when={isOnlineMode(header.paymentMode)}>
              <MyPaymentBlock header={header} pageTitle={pageTitle} />
            </Show>
            <OrderSectionCard id="cardMyOrderItems" icon={ClipboardList} title="Order Items">
              <OrderLinesTable lines={order.lines} currency={header.currency} />
            </OrderSectionCard>
            <Show when={header.isGift}>
              <Alert tone="info" title="Gift">{`For ${header.giftRecipientName ?? ''} (${header.giftRecipientEmail ?? ''}, ${header.giftRecipientPhone ?? ''})${header.giftMessage ? `: ${header.giftMessage}` : ''}`}</Alert>
            </Show>
            <Show when={delivered}>
              <MyDeliveryBlock header={header} delivery={order.delivery} />
            </Show>
            <OrderTotalsCards subtotal={header.subtotal} deliveryFee={delivered ? header.deliveryFee : undefined} total={header.total} currency={header.currency} />
              <Text id="txtMyOrderPayment" tone="muted">{isOnlineMode(header.paymentMode) ? 'You pay online by card or eCheck.' : (delivered ? 'Payment is taken when the order is delivered.' : 'Payment is taken at the parish office when you collect the order.')}</Text>
            <Show when={!delivered && header.pickupInstructions}>
              <Alert tone="info" title="Pickup Instructions">{header.pickupInstructions}</Alert>
            </Show>
            <Show when={header.cancelReason}>
              <Text id="txtMyOrderCancelReason" tone="muted">{`Cancel Reason: ${header.cancelReason ?? ''}`}</Text>
            </Show>
            <Show when={header.notes}>
              <Text id="txtMyOrderNotes" tone="muted">{`Your Note: ${header.notes ?? ''}`}</Text>
            </Show>
            <OrderSectionCard id="cardMyOrderHistory" icon={History} title="History">
              <OrderHistoryList history={order.history} />
            </OrderSectionCard>
          </Stack>
        ) : null}
      </Show>
      <OrderCancelModal
        order={cancelling && header ? { orderId: header.orderId, orderNumber: header.orderNumber } : null}
        pageTitle={pageTitle}
        reasonRequired={false}
        paidOnline={header ? isPaidOnline(header.paymentMode, header.paymentStatus) : false}
        onCancelOrder={(id, values) => cancel.mutateAsync(toMyOrderCancelInput(id, values))}
        onClose={() => { setCancelling(false) }}
      />
    </Modal>
  )
  //#endregion
}

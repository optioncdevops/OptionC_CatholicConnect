import { useState } from 'react'
import { Ban, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { useCancelMyOrder, useMyOrder } from '../../hooks/useStoreOrders'
import { STORE_FULFILMENT_LABEL } from '../../utils/storeDeliveryUtils'
import { STORE_ORDER_STATUS_VIEW, isDeliveryOrder, isOpenOrder, toMyOrderCancelInput } from '../../utils/storeOrdersUtils'
import { moneyText } from '../../utils/storeSalesUtils'
import { OrderCancelModal } from './OrderCancelModal'
import { MyDeliveryBlock } from './MyDeliveryBlock'
import { OrderHistoryList } from './OrderHistoryList'
import { OrderLinesTable } from './OrderLinesTable'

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
            <Row gap={3} wrap>
              <Badge tone={STORE_ORDER_STATUS_VIEW[header.status]?.tone ?? 'neutral'}>{STORE_ORDER_STATUS_VIEW[header.status]?.label ?? '-'}</Badge>
              <Text id="txtMyOrderPlaced" tone="muted">{`Placed On ${formatUtcDateTime(header.createdAt)}`}</Text>
              <Text id="txtMyOrderFulfilment" tone="muted">{`Fulfilment: ${STORE_FULFILMENT_LABEL[header.fulfilmentType] ?? '-'}`}</Text>
              <Show when={isOpenOrder(header.status)}>
                <Text id="txtMyOrderExpires" tone="muted">{`Held Until ${formatUtcDateTime(header.expiresAt)}`}</Text>
              </Show>
            </Row>
            <OrderLinesTable lines={order.lines} currency={header.currency} />
            <Show when={delivered}>
              <MyDeliveryBlock header={header} delivery={order.delivery} />
            </Show>
            <Stack gap={1}>
              <Text id="txtMyOrderSubtotal">{`Subtotal: ${moneyText(header.subtotal, header.currency)}`}</Text>
              <Text id="txtMyOrderTax">{`Tax (${String(header.taxRate)} Percent): ${moneyText(header.taxAmount, header.currency)}`}</Text>
              <Show when={delivered}>
                <Text id="txtMyOrderDeliveryFee">{`Delivery Fee${header.zoneName ? ` (${header.zoneName})` : ''}: ${moneyText(header.deliveryFee, header.currency)}`}</Text>
              </Show>
              <Text id="txtMyOrderTotal" size="lg" weight="bold">{`Total: ${moneyText(header.total, header.currency)}`}</Text>
              <Text id="txtMyOrderPayment" tone="muted">{delivered ? 'Payment is taken when the order is delivered.' : 'Payment is taken at the parish office when you collect the order.'}</Text>
            </Stack>
            <Show when={!delivered && header.pickupInstructions}>
              <Alert tone="info" title="Pickup Instructions">{header.pickupInstructions}</Alert>
            </Show>
            <Show when={header.cancelReason}>
              <Text id="txtMyOrderCancelReason" tone="muted">{`Cancel Reason: ${header.cancelReason ?? ''}`}</Text>
            </Show>
            <Show when={header.notes}>
              <Text id="txtMyOrderNotes" tone="muted">{`Your Note: ${header.notes ?? ''}`}</Text>
            </Show>
            <OrderHistoryList history={order.history} />
          </Stack>
        ) : null}
      </Show>
      <OrderCancelModal
        order={cancelling && header ? { orderId: header.orderId, orderNumber: header.orderNumber } : null}
        pageTitle={pageTitle}
        reasonRequired={false}
        onCancelOrder={(id, values) => cancel.mutateAsync(toMyOrderCancelInput(id, values))}
        onClose={() => { setCancelling(false) }}
      />
    </Modal>
  )
  //#endregion
}

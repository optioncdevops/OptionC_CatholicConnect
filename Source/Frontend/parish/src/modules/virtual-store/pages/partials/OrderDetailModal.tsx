import { useState } from 'react'
import { Ban, Check, Clock, Printer, X } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { useCancelOrder, useChangeOrderStatus, useOrder } from '../../hooks/useStoreOrders'
import { STORE_FULFILMENT_LABEL, deliveryPlaceText } from '../../utils/storeDeliveryUtils'
import { canCompleteOrder, isDeliveryOrder, isOpenOrder, nextOrderSteps, STORE_ORDER_STATUS_VIEW, toOrderCancelInput, toOrderStatusInput } from '../../utils/storeOrdersUtils'
import { STORE_SALES_PATHS, moneyText } from '../../utils/storeSalesUtils'
import { STORE_PATHS } from '../../utils/virtualStoreUtils'
import { OrderCancelModal } from './OrderCancelModal'
import { OrderCompleteModal } from './OrderCompleteModal'
import { OrderExtendModal } from './OrderExtendModal'
import { OrderHistoryList } from './OrderHistoryList'
import { OrderLinesTable } from './OrderLinesTable'

export interface OrderDetailModalProps {
  /** The order to show; undefined keeps the dialog closed. */
  orderId: number | undefined
  pageTitle: string
  /** True with Read/Write on the Store Orders feature (123): the steps, Complete Order, Extend Hold and Cancel Order are shown. */
  canWrite: boolean
  onClose: () => void
}

/**
 * One order for the office: the member and how to reach them, the status and the hold time, the items with the prices saved when it was placed, the reservations and the history. With the
 * right it moves the order forward (Confirm Order, Mark Packed, Mark Ready For Pickup), completes it at pickup (payment form, receipt and stock), extends the hold or cancels it.
 */
export function OrderDetailModal({ orderId, pageTitle, canWrite, onClose }: OrderDetailModalProps) {
  //#region Hooks
  const navigate = useNavigate()
  const { data: order, isLoading, error } = useOrder(orderId)
  const changeStatus = useChangeOrderStatus()
  const cancel = useCancelOrder()
  //#endregion

  //#region States
  const [completing, setCompleting] = useState(false)
  const [extending, setExtending] = useState(false)
  const [cancelling, setCancelling] = useState(false)
  //#endregion

  //#region Handlers
  const step = (toStatus: number) => {
    if (orderId === undefined) return
    changeStatus.mutate(toOrderStatusInput(orderId, toStatus), { onSuccess: (result) => { notify.result(pageTitle, result) }, onError: (e) => { notify.failure(pageTitle, e) } })
  }

  const printReceipt = (saleId: number | null) => {
    if (saleId !== null) void navigate(STORE_SALES_PATHS.print, { state: { saleId, backTo: STORE_PATHS.list, mine: false, backTab: 'orders' } })
  }
  //#endregion

  //#region Render
  const header = order?.header
  const open = header ? isOpenOrder(header.status) : false
  const delivered = header ? isDeliveryOrder(header.fulfilmentType) : false
  const target = header ? { orderId: header.orderId, orderNumber: header.orderNumber } : null
  return (
    <Modal
      id="dlgOrderDetail"
      open={orderId !== undefined}
      onClose={onClose}
      size="xl"
      title="Order Details"
      description={header ? `Order ${header.orderNumber}` : undefined}
      footer={(
        <Row gap={2} justify="end" wrap>
          <Show when={canWrite && header && nextOrderSteps(header.status, header.fulfilmentType).length > 0}>
            {header ? nextOrderSteps(header.status, header.fulfilmentType).slice(0, 1).map((next) => (
              <Button key={next.toStatus} id={next.id} variant="primary" startIcon={<Icon as={Check} />} loading={changeStatus.isPending} onClick={() => { step(next.toStatus) }}>{next.label}</Button>
            )) : null}
          </Show>
          <Show when={canWrite && header && canCompleteOrder(header.status, header.fulfilmentType)}>
            <Button id="btnCompleteOrder" variant="success" startIcon={<Icon as={Check} />} onClick={() => { setCompleting(true) }}>Complete Order</Button>
          </Show>
          <Show when={canWrite && open}>
            <Button id="btnExtendOrder" variant="outline" startIcon={<Icon as={Clock} />} onClick={() => { setExtending(true) }}>Extend Hold</Button>
            <Button id="btnCancelOrder" variant="danger" startIcon={<Icon as={Ban} />} onClick={() => { setCancelling(true) }}>Cancel Order</Button>
          </Show>
          <Show when={header?.saleId}>
            <Button id="btnPrintOrderReceipt" variant="outline" startIcon={<Icon as={Printer} />} onClick={() => { printReceipt(header?.saleId ?? null) }}>Print Receipt</Button>
          </Show>
          <Button id="btnCloseOrderDetail" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Close</Button>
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
              <Text id="txtOrderMember" weight="semibold">{header.memberName}</Text>
              <Text id="txtOrderMemberContact" tone="muted">{[header.memberPhone, header.memberEmail].filter((part) => part).join(' - ')}</Text>
            </Row>
            <Show when={delivered}>
              <Alert tone="info" title={STORE_FULFILMENT_LABEL[header.fulfilmentType]}>{`This order is delivered to ${deliveryPlaceText(header.city, header.zip)}. Pack, ship and hand it over in the Delivery tab.`}</Alert>
            </Show>
            <Row gap={3} wrap>
              <Text id="txtOrderPlaced" tone="muted">{`Placed On ${formatUtcDateTime(header.createdAt)}`}</Text>
              <Show when={open}>
                <Text id="txtOrderExpires" tone="muted">{`Held Until ${formatUtcDateTime(header.expiresAt)}`}</Text>
              </Show>
              <Show when={header.receiptNumber}>
                <Text id="txtOrderReceipt" tone="muted">{`Receipt ${header.receiptNumber ?? ''}`}</Text>
              </Show>
            </Row>
            <OrderLinesTable lines={order.lines} currency={header.currency} />
            <Stack gap={1}>
              <Text id="txtOrderSubtotal">{`Subtotal: ${moneyText(header.subtotal, header.currency)}`}</Text>
              <Text id="txtOrderTax">{`Tax (${String(header.taxRate)} Percent): ${moneyText(header.taxAmount, header.currency)}`}</Text>
              <Show when={delivered}>
                <Text id="txtOrderDeliveryFee">{`Delivery Fee: ${moneyText(header.deliveryFee, header.currency)}`}</Text>
              </Show>
              <Text id="txtOrderTotal" size="lg" weight="bold">{`Total: ${moneyText(header.total, header.currency)}`}</Text>
            </Stack>
            <Show when={header.notes}>
              <Text id="txtOrderNotes" tone="muted">{`Member Note: ${header.notes ?? ''}`}</Text>
            </Show>
            <Show when={header.cancelReason}>
              <Text id="txtOrderCancelReason" tone="muted">{`Cancel Reason: ${header.cancelReason ?? ''}`}</Text>
            </Show>
            <OrderHistoryList history={order.history} />
          </Stack>
        ) : null}
      </Show>
      <OrderCompleteModal order={completing && header ? { orderId: header.orderId, orderNumber: header.orderNumber, total: header.total, currency: header.currency } : null} pageTitle={pageTitle} onClose={() => { setCompleting(false) }} />
      <OrderExtendModal order={extending ? target : null} pageTitle={pageTitle} onClose={() => { setExtending(false) }} />
      <OrderCancelModal order={cancelling ? target : null} pageTitle={pageTitle} reasonRequired onCancelOrder={(id, values) => cancel.mutateAsync(toOrderCancelInput(id, values))} onClose={() => { setCancelling(false) }} />
    </Modal>
  )
  //#endregion
}

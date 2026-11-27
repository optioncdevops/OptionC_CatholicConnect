import { useState } from 'react'
import { Check, ClipboardCheck, Printer, Send, Undo2, X, XCircle } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, Modal, PageSpinner, SecondaryCard } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { useDelivery, useMarkOutForDelivery, usePackDelivery } from '../../hooks/useStoreDelivery'
import { deliveryActionsFor, deliveryAddressText } from '../../utils/storeDeliveryUtils'
import { STORE_ORDER_STATUS_VIEW } from '../../utils/storeOrdersUtils'
import { STORE_SALES_PATHS, moneyText } from '../../utils/storeSalesUtils'
import { STORE_PATHS } from '../../utils/virtualStoreUtils'
import { STORE_ORDER_STATUS } from '../../validators/StoreOrders.validator'
import { DeliveryFailedModal } from './DeliveryFailedModal'
import { DeliveryReturnModal } from './DeliveryReturnModal'
import { DeliveryShipModal } from './DeliveryShipModal'
import { OrderCompleteModal } from './OrderCompleteModal'
import { OrderHistoryList } from './OrderHistoryList'
import { OrderLinesTable } from './OrderLinesTable'

export interface DeliveryDetailModalProps {
  /** The delivery order to show; undefined keeps the dialog closed. */
  orderId: number | undefined
  pageTitle: string
  /** True with Read/Write on the Store Delivery feature (125): the steps are shown. */
  canWrite: boolean
  onClose: () => void
}

/**
 * One delivery order for the office: the member, the full address and phone, the carrier and tracking number, the items with the prices saved at placing, the fee and total, and the history.
 * With the right it moves the order on: Pack Order, Ship Order (carrier and tracking number), Out For Delivery, Mark Delivered (the payment form), Delivery Failed (a reason) and Return To Parish.
 */
export function DeliveryDetailModal({ orderId, pageTitle, canWrite, onClose }: DeliveryDetailModalProps) {
  //#region Hooks
  const navigate = useNavigate()
  const { data: order, isLoading, error } = useDelivery(orderId)
  const pack = usePackDelivery()
  const outForDelivery = useMarkOutForDelivery()
  //#endregion

  //#region States
  const [shipping, setShipping] = useState(false)
  const [delivering, setDelivering] = useState(false)
  const [failing, setFailing] = useState(false)
  const [returning, setReturning] = useState(false)
  //#endregion

  //#region Handlers
  const packOrder = () => {
    if (orderId === undefined) return
    pack.mutate({ orderId }, { onSuccess: (result) => { notify.result(pageTitle, result) }, onError: (e) => { notify.failure(pageTitle, e) } })
  }

  const sendOut = () => {
    if (orderId === undefined) return
    outForDelivery.mutate({ orderId }, { onSuccess: (result) => { notify.result(pageTitle, result) }, onError: (e) => { notify.failure(pageTitle, e) } })
  }

  const printReceipt = (saleId: number | null) => {
    if (saleId !== null) void navigate(STORE_SALES_PATHS.print, { state: { saleId, backTo: STORE_PATHS.list, mine: false, backTab: 'delivery' } })
  }
  //#endregion

  //#region Render
  const header = order?.header
  const actions = header && canWrite ? deliveryActionsFor(header.status) : []
  const target = header ? { orderId: header.orderId, orderNumber: header.orderNumber } : null
  return (
    <Modal
      id="dlgDeliveryDetail"
      open={orderId !== undefined}
      onClose={onClose}
      size="xl"
      title="Delivery Details"
      description={header ? `Order ${header.orderNumber}` : undefined}
      footer={(
        <Row gap={2} justify="end" wrap>
          <Show when={actions.includes('pack')}>
            <Button id="btnPackDelivery" variant="primary" startIcon={<Icon as={ClipboardCheck} />} loading={pack.isPending} onClick={packOrder}>Pack Order</Button>
          </Show>
          <Show when={actions.includes('ship')}>
            <Button id="btnShipDelivery" variant="primary" startIcon={<Icon as={Send} />} onClick={() => { setShipping(true) }}>Ship Order</Button>
          </Show>
          <Show when={actions.includes('outForDelivery')}>
            <Button id="btnOutForDelivery" variant={actions.includes('delivered') ? 'outline' : 'primary'} startIcon={<Icon as={Send} />} loading={outForDelivery.isPending} onClick={sendOut}>Out For Delivery</Button>
          </Show>
          <Show when={actions.includes('delivered')}>
            <Button id="btnMarkDelivered" variant="success" startIcon={<Icon as={Check} />} onClick={() => { setDelivering(true) }}>Mark Delivered</Button>
          </Show>
          <Show when={actions.includes('failed')}>
            <Button id="btnMarkDeliveryFailed" variant="danger" startIcon={<Icon as={XCircle} />} onClick={() => { setFailing(true) }}>Delivery Failed</Button>
          </Show>
          <Show when={actions.includes('return')}>
            <Button id="btnReturnDelivery" variant="outline" startIcon={<Icon as={Undo2} />} onClick={() => { setReturning(true) }}>Return To Parish</Button>
          </Show>
          <Show when={header?.saleId}>
            <Button id="btnPrintDeliveryReceipt" variant="outline" startIcon={<Icon as={Printer} />} onClick={() => { printReceipt(header?.saleId ?? null) }}>Print Receipt</Button>
          </Show>
          <Button id="btnCloseDeliveryDetail" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Close</Button>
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
              <Text id="txtDeliveryMember" weight="semibold">{header.memberName}</Text>
              <Text id="txtDeliveryPlaced" tone="muted">{`Placed On ${formatUtcDateTime(header.createdAt)}`}</Text>
              <Show when={header.receiptNumber}>
                <Text id="txtDeliveryReceipt" tone="muted">{`Receipt ${header.receiptNumber ?? ''}`}</Text>
              </Show>
            </Row>
            <SecondaryCard id="cardDeliveryAddress">
              <Stack gap={1}>
                <Text id="txtDeliveryAddressTitle" weight="semibold">Deliver To</Text>
                <Text id="txtDeliveryRecipient">{`${header.recipientName} - ${header.phone}`}</Text>
                <Text id="txtDeliveryAddress">{deliveryAddressText(header)}</Text>
                <Show when={header.zoneName}>
                  <Text id="txtDeliveryZone" tone="muted">{`Zone: ${header.zoneName ?? ''}`}</Text>
                </Show>
                <Show when={header.instructions}>
                  <Text id="txtDeliveryInstructions" tone="muted">{`Instructions: ${header.instructions ?? ''}`}</Text>
                </Show>
              </Stack>
            </SecondaryCard>
            <Show when={header.carrier ?? header.trackingNumber ?? header.failureReason}>
              <Stack gap={1}>
                <Show when={header.carrier}>
                  <Text id="txtDeliveryCarrierInfo">{`Carrier: ${header.carrier ?? ''}`}</Text>
                </Show>
                <Show when={header.trackingNumber}>
                  <Text id="txtDeliveryTracking">{`Tracking Number: ${header.trackingNumber ?? ''}`}</Text>
                </Show>
                <Show when={header.shippedAt}>
                  <Text id="txtDeliveryShipped" tone="muted">{`Shipped On ${formatUtcDateTime(header.shippedAt)}`}</Text>
                </Show>
                <Show when={header.deliveredAt}>
                  <Text id="txtDeliveryDelivered" tone="muted">{`Delivered On ${formatUtcDateTime(header.deliveredAt)}`}</Text>
                </Show>
                <Show when={header.failureReason}>
                  <Text id="txtDeliveryFailureReason" tone={header.status === STORE_ORDER_STATUS.deliveryFailed ? 'danger' : 'muted'}>{`${header.status === STORE_ORDER_STATUS.deliveryFailed ? 'Failure Reason' : 'Earlier Failure Reason'}: ${header.failureReason ?? ''}`}</Text>
                </Show>
              </Stack>
            </Show>
            <OrderLinesTable lines={order.lines} currency={header.currency} />
            <Stack gap={1}>
              <Text id="txtDeliverySubtotal">{`Subtotal: ${moneyText(header.subtotal, header.currency)}`}</Text>
              <Text id="txtDeliveryTax">{`Tax (${String(header.taxRate)} Percent): ${moneyText(header.taxAmount, header.currency)}`}</Text>
              <Text id="txtDeliveryFee">{`Delivery Fee: ${moneyText(header.deliveryFee, header.currency)}`}</Text>
              <Text id="txtDeliveryTotal" size="lg" weight="bold">{`Total: ${moneyText(header.total, header.currency)}`}</Text>
            </Stack>
            <Show when={header.notes}>
              <Text id="txtDeliveryNotes" tone="muted">{`Member Note: ${header.notes ?? ''}`}</Text>
            </Show>
            <OrderHistoryList history={order.history} />
          </Stack>
        ) : null}
      </Show>
      <DeliveryShipModal order={shipping ? target : null} pageTitle={pageTitle} onClose={() => { setShipping(false) }} />
      <OrderCompleteModal order={delivering && header ? { orderId: header.orderId, orderNumber: header.orderNumber, total: header.total, currency: header.currency } : null} pageTitle={pageTitle} delivery onClose={() => { setDelivering(false) }} />
      <DeliveryFailedModal order={failing ? target : null} pageTitle={pageTitle} onClose={() => { setFailing(false) }} />
      <DeliveryReturnModal order={returning && header ? { orderId: header.orderId, orderNumber: header.orderNumber, lines: order?.lines ?? [] } : null} pageTitle={pageTitle} onClose={() => { setReturning(false) }} />
    </Modal>
  )
  //#endregion
}

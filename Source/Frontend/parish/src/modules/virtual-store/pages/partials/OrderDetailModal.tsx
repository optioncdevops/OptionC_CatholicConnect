import { useState } from 'react'
import { Ban, Check, ClipboardList, Clock, History, Printer, X } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useCancelOrder, useChangeOrderStatus, useOrder } from '../../hooks/useStoreOrders'
import { STORE_FULFILMENT_LABEL, deliveryPlaceText } from '../../utils/storeDeliveryUtils'
import { canCompleteOrder, isDeliveryOrder, isOpenOrder, nextOrderSteps, STORE_ORDER_NEXT_STEPS, STORE_ORDER_PATHS, STORE_ORDER_STATUS_VIEW, toOrderCancelInput, toOrderStatusInput } from '../../utils/storeOrdersUtils'
import { STORE_ORDER_STATUS } from '../../validators/StoreOrders.validator'
import { STORE_PAYMENT_PATHS, isPaidOnline } from '../../utils/storePaymentUtils'
import { STORE_SALES_PATHS } from '../../utils/storeSalesUtils'
import { STORE_PATHS } from '../../utils/virtualStoreUtils'
import { OrderCancelModal } from './OrderCancelModal'
import { OrderCompleteModal } from './OrderCompleteModal'
import { OrderExtendModal } from './OrderExtendModal'
import { OrderHistoryList } from './OrderHistoryList'
import { OrderLinesTable } from './OrderLinesTable'
import { OrderPaymentBlock } from './OrderPaymentBlock'
import { OrderSectionCard } from './OrderSectionCard'
import { OrderSummaryStrip } from './OrderSummaryStrip'
import { OrderTotalsCards } from './OrderTotalsCards'

export interface OrderDetailModalProps {
  /** The order to show; undefined keeps the dialog closed. */
  orderId: number | undefined
  pageTitle: string
  /** True with Read/Write on the Store Orders feature (123): the steps, Complete Order and Cancel Order are shown. */
  canWrite: boolean
  onClose: () => void
}

/**
 * One order for the office: the member and how to reach them, the status and the hold time, the items with the prices saved when it was placed, the reservations and the history. With the
 * right it moves the order forward (Confirm Order, Mark Packed, Mark Ready For Pickup), hands it over once it is paid (receipt and stock) or cancels it.
 */
export function OrderDetailModal({ orderId, pageTitle, canWrite, onClose }: OrderDetailModalProps) {
  //#region Hooks
  const navigate = useNavigate()
  const { data: order, isLoading, error } = useOrder(orderId)
  const paymentsAccess = useFeatureAccess(STORE_PAYMENT_PATHS.rights)
  const returnsAccess = useFeatureAccess(STORE_SALES_PATHS.returnsRights)
  const changeStatus = useChangeOrderStatus()
  const cancel = useCancelOrder()
  //#endregion

  //#region States
  const [completing, setCompleting] = useState(false)
  const [cancelling, setCancelling] = useState(false)
  const [extending, setExtending] = useState(false)
  //#endregion

  //#region Handlers
  const step = (toStatus: number) => {
    if (orderId === undefined) return
    changeStatus.mutate(toOrderStatusInput(orderId, toStatus), { onSuccess: (result) => { notify.result(pageTitle, result) }, onError: (e) => { notify.failure(pageTitle, e) } })
  }

  const printPackingSlip = () => {
    if (orderId !== undefined) void navigate(STORE_ORDER_PATHS.packingSlip, { state: { orderId, backTo: STORE_PATHS.list, backTab: 'orders' } })
  }

  const printReceipt = (saleId: number | null) => {
    if (saleId !== null) void navigate(STORE_SALES_PATHS.print, { state: { saleId, backTo: STORE_PATHS.list, mine: false, backTab: 'orders' } })
  }
  //#endregion

  //#region Render
  const header = order?.header
  const open = header ? isOpenOrder(header.status) : false
  const delivered = header ? isDeliveryOrder(header.fulfilmentType) : false
  const paidOnline = header ? isPaidOnline(header.paymentMode, header.paymentStatus) : false
  const target = header ? { orderId: header.orderId, orderNumber: header.orderNumber } : null
  return (
    <Modal
      id="dlgOrderDetail"
      open={orderId !== undefined}
      onClose={onClose}
      size="2xl"
      title="Order Details"
      description={header ? `Order ${header.orderNumber}` : undefined}
      footer={(
        <Row gap={2} justify="end" wrap>
          <Show when={canWrite && header && !delivered}>
            {header ? STORE_ORDER_NEXT_STEPS.filter((next) => next.toStatus !== STORE_ORDER_STATUS.confirmed || header.status === STORE_ORDER_STATUS.new).map((next) => (
              <Button size="sm" key={next.toStatus} id={next.id} variant="primary" startIcon={<Icon as={Check} />} loading={changeStatus.isPending} disabled={nextOrderSteps(header.status, header.fulfilmentType)[0]?.toStatus !== next.toStatus} onClick={() => { step(next.toStatus) }}>{next.label}</Button>
            )) : null}
            {header ? <Button size="sm" id="btnCompleteOrder" variant="success" startIcon={<Icon as={Check} />} disabled={!canCompleteOrder(header.status, header.fulfilmentType)} onClick={() => { setCompleting(true) }}>Complete Order</Button> : null}
          </Show>
          <Show when={canWrite && open && header?.expiresAt !== null}>
            <Button size="sm" id="btnExtendOrder" variant="outline" startIcon={<Icon as={Clock} />} onClick={() => { setExtending(true) }}>Extend Hold</Button>
          </Show>
          <Show when={canWrite && open}>
            <Button size="sm" id="btnCancelOrder" variant="danger" startIcon={<Icon as={Ban} />} onClick={() => { setCancelling(true) }}>Cancel Order</Button>
          </Show>
          <Show when={open}>
            <Button size="sm" id="btnPrintPackingSlip" variant="outline" startIcon={<Icon as={Printer} />} onClick={printPackingSlip}>Print Packing Slip</Button>
          </Show>
          <Show when={header?.saleId}>
            <Button size="sm" id="btnPrintOrderReceipt" variant="outline" startIcon={<Icon as={Printer} />} onClick={() => { printReceipt(header?.saleId ?? null) }}>Print Receipt</Button>
          </Show>
          <Button size="sm" id="btnCloseOrderDetail" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Close</Button>
        </Row>
      )}
    >
      <Show when={isLoading}><PageSpinner /></Show>
      <Show when={error}><Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert></Show>
      <Show when={order}>
        {order && header ? (
          <Stack gap={3}>
            <OrderSummaryStrip
              statusLabel={STORE_ORDER_STATUS_VIEW[header.status]?.label ?? '-'}
              statusTone={STORE_ORDER_STATUS_VIEW[header.status]?.tone ?? 'neutral'}
              name={header.memberName}
              phone={header.memberPhone ?? header.memberEmail}
              placedOn={formatUtcDateTime(header.createdAt)}
              heldUntil={open && header.expiresAt !== null ? formatUtcDateTime(header.expiresAt) : undefined}
              receiptNumber={header.receiptNumber}
            />
            <Show when={header.isGift}>
              <Alert tone="info" title="Gift">{`For ${header.giftRecipientName ?? ''} (${header.giftRecipientEmail ?? ''}, ${header.giftRecipientPhone ?? ''})${header.giftMessage ? `: ${header.giftMessage}` : ''}`}</Alert>
            </Show>
            <Show when={delivered}>
              <Alert tone="info" title={STORE_FULFILMENT_LABEL[header.fulfilmentType]}>{`This order is delivered to ${deliveryPlaceText(header.city, header.zip)}. Open it from the Receipts grid to pack, ship and hand it over.`}</Alert>
            </Show>
            <OrderPaymentBlock header={header} pageTitle={pageTitle} canReadPayments={paymentsAccess.canRead} canRefund={paymentsAccess.canWrite && returnsAccess.canWrite} />
            <OrderSectionCard id="cardOrderItems" icon={ClipboardList} title="Order Items">
              <OrderLinesTable lines={order.lines} currency={header.currency} />
            </OrderSectionCard>
            <OrderTotalsCards subtotal={header.subtotal} deliveryFee={delivered ? header.deliveryFee : undefined} total={header.total} currency={header.currency} />
            <Show when={header.notes}>
              <Text id="txtOrderNotes" tone="muted">{`Member Note: ${header.notes ?? ''}`}</Text>
            </Show>
            <Show when={header.cancelReason}>
              <Text id="txtOrderCancelReason" tone="muted">{`Cancel Reason: ${header.cancelReason ?? ''}`}</Text>
            </Show>
            <OrderSectionCard id="cardOrderHistory" icon={History} title="History">
              <OrderHistoryList history={order.history} />
            </OrderSectionCard>
          </Stack>
        ) : null}
      </Show>
      <OrderCompleteModal order={completing && header ? { orderId: header.orderId, orderNumber: header.orderNumber, total: header.total, currency: header.currency, paidOnline } : null} pageTitle={pageTitle} onClose={() => { setCompleting(false) }} />
      <OrderExtendModal order={extending ? target : null} pageTitle={pageTitle} onClose={() => { setExtending(false) }} />
      <OrderCancelModal order={cancelling ? target : null} pageTitle={pageTitle} reasonRequired paidOnline={paidOnline} onCancelOrder={(id, values) => cancel.mutateAsync(toOrderCancelInput(id, values))} onClose={() => { setCancelling(false) }} />
    </Modal>
  )
  //#endregion
}

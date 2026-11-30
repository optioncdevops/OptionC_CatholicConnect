import { Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, SecondaryCard, Stepper } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import type { StoreMyOrderHeader } from '../../types/StoreOrders.types'
import type { StoreMyDelivery } from '../../types/StoreDelivery.types'
import { STORE_DELIVERY_PROGRESS, deliveryAddressText, deliveryProgressIndex } from '../../utils/storeDeliveryUtils'
import { STORE_ORDER_STATUS_VIEW } from '../../utils/storeOrdersUtils'
import { STORE_ORDER_STATUS } from '../../validators/StoreOrders.validator'

export interface MyDeliveryBlockProps {
  header: StoreMyOrderHeader
  /** The member's own delivery block; null when the API sent none. */
  delivery: StoreMyDelivery | null
}

/** The delivery part of My Order: the steps of the delivery, the address it goes to, the carrier and the tracking number once shipped, and the dates. The staff's own notes are never part of it. */
export function MyDeliveryBlock({ header, delivery }: MyDeliveryBlockProps) {
  //#region Render
  const current = deliveryProgressIndex(header.status)
  return (
    <SecondaryCard id="cardMyOrderDelivery">
      <Stack gap={3}>
        <Text id="txtMyOrderDeliveryTitle" weight="semibold">Delivery</Text>
        <Show when={current >= 0}>
          <Stepper steps={STORE_DELIVERY_PROGRESS.map((step) => step.label)} current={current} />
        </Show>
        <Show when={header.status === STORE_ORDER_STATUS.deliveryFailed || header.status === STORE_ORDER_STATUS.returned}>
          <Row gap={2}>
            <Badge tone={STORE_ORDER_STATUS_VIEW[header.status]?.tone ?? 'neutral'}>{STORE_ORDER_STATUS_VIEW[header.status]?.label ?? '-'}</Badge>
            <Text id="txtMyOrderDeliveryProblem" tone="muted">Please contact the parish office if you have questions about this delivery.</Text>
          </Row>
        </Show>
        <Show when={delivery}>
          {delivery ? (
            <Stack gap={1}>
              <Text id="txtMyOrderDeliveryRecipient">{`Deliver To: ${delivery.recipientName} - ${delivery.phone}`}</Text>
              <Text id="txtMyOrderDeliveryAddress">{deliveryAddressText(delivery)}</Text>
              <Show when={delivery.instructions}>
                <Text id="txtMyOrderDeliveryInstructions" tone="muted">{`Instructions: ${delivery.instructions ?? ''}`}</Text>
              </Show>
              <Show when={delivery.carrier}>
                <Text id="txtMyOrderDeliveryCarrier">{`Carrier: ${delivery.carrier ?? ''}`}</Text>
              </Show>
              <Show when={delivery.trackingNumber}>
                <Text id="txtMyOrderDeliveryTracking">{`Tracking Number: ${delivery.trackingNumber ?? ''}`}</Text>
              </Show>
              <Show when={delivery.shippedAt}>
                <Text id="txtMyOrderDeliveryShipped" tone="muted">{`Shipped On ${formatUtcDateTime(delivery.shippedAt)}`}</Text>
              </Show>
              <Show when={delivery.deliveredAt}>
                <Text id="txtMyOrderDeliveryDelivered" tone="muted">{`Delivered On ${formatUtcDateTime(delivery.deliveredAt)}`}</Text>
              </Show>
            </Stack>
          ) : null}
        </Show>
      </Stack>
    </SecondaryCard>
  )
  //#endregion
}

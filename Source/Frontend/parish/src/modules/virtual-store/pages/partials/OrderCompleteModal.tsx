import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextarea } from '@app/components/formControls'
import { Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useMarkDelivered } from '../../hooks/useStoreDelivery'
import { useCompleteOrder } from '../../hooks/useStoreOrders'
import type { StoreOrderCompleteFormValues } from '../../types/StoreOrders.types'
import { newSubmissionKey } from '../../utils/storeInventoryUtils'
import { toDeliveredInput } from '../../utils/storeDeliveryUtils'
import { toOrderCompleteInput } from '../../utils/storeOrdersUtils'
import { moneyText } from '../../utils/storeSalesUtils'
import { STORE_DELIVERED_NOTES, STORE_DELIVERY_FIELD_LIMITS } from '../../validators/StoreDelivery.validator'
import { STORE_ORDER_FIELD_LIMITS, storeOrderPaidSchema } from '../../validators/StoreOrders.validator'

export interface OrderCompleteTarget {
  orderId: number
  orderNumber: string
  total: number
  currency: string | null
  /** True when the order was paid online by card: only then can it be completed. */
  paidOnline?: boolean
}

export interface OrderCompleteModalProps {
  /** The order being handed over; null keeps the dialog closed. */
  order: OrderCompleteTarget | null
  pageTitle: string
  /** True when the order is a delivery that has arrived (Mark Delivered); false for a pickup (Complete Order). */
  delivery?: boolean
  onClose: () => void
}

interface OrderCompleteFormProps {
  order: OrderCompleteTarget
  pageTitle: string
  delivery: boolean
  onClose: () => void
}

/**
 * The hand-over of an order the member has already paid online. No payment is taken here: the dialog confirms the hand-over with an optional note, the receipt is recorded with the card
 * payment of the order and the stock is deducted once. An order that was not paid online cannot be completed. A retry of the same form carries the same key, so the order cannot be completed twice.
 */
function OrderCompleteForm({ order, pageTitle, delivery, onClose }: OrderCompleteFormProps) {
  //#region Hooks
  const complete = useCompleteOrder()
  const delivered = useMarkDelivered()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [submissionKey] = useState(newSubmissionKey)
  //#endregion

  //#region Form
  const paidOnline = order.paidOnline === true
  const schema = useMemo(() => storeOrderPaidSchema(delivery ? STORE_DELIVERED_NOTES : undefined), [delivery])
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<StoreOrderCompleteFormValues>({ resolver: zodResolver(schema), defaultValues: { notes: '', payments: [] } })
  //#endregion

  //#region Handlers
  const onValid = async (values: StoreOrderCompleteFormValues) => {
    setFormError(undefined)
    try {
      const result = delivery ? await delivered.mutateAsync(toDeliveredInput(order.orderId, values, submissionKey)) : await complete.mutateAsync(toOrderCompleteInput(order.orderId, values, submissionKey))
      notify.result(pageTitle, result)
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StoreOrderCompleteFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formOrderComplete" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <Stack gap={4}>
        <Text id="txtOrderCompleteTotal" size="lg" weight="bold">{`Total: ${moneyText(order.total, order.currency)}`}</Text>
        <Show when={paidOnline}>
          <Alert tone="success" title="Payment Received">
            <Text id="txtOrderCompletePaidOnline">This order was paid by card, so no payment is taken now. Confirming the hand-over records the receipt with the card payment and takes the items out of stock.</Text>
          </Alert>
        </Show>
        <Show when={!paidOnline}>
          <Alert tone="warning" title="Payment Not Received">
            <Text id="txtOrderCompleteNotPaid">This order has not been paid online, so it cannot be completed. Wait for the member to pay, or cancel the order.</Text>
          </Alert>
        </Show>
        <FormTextarea control={control} id="txtaOrderCompleteNotes" name="notes" label="Notes" placeholder="Enter notes" rows={2} maxLength={delivery ? STORE_DELIVERY_FIELD_LIMITS.note : STORE_ORDER_FIELD_LIMITS.completeNotes} />
      </Stack>
      <FormRequiredNote id="txtOrderCompleteRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveOrderComplete" type="submit" variant="primary" loading={isSubmitting} disabled={!paidOnline}>{delivery ? 'Mark Delivered' : 'Complete Order'}</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelOrderComplete" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** "Complete Order" or "Mark Delivered": the order was paid online and is handed over; the receipt is recorded as a sale and the stock is deducted once. */
export function OrderCompleteModal({ order, pageTitle, delivery = false, onClose }: OrderCompleteModalProps) {
  //#region Render
  return (
    <Modal id="dlgOrderComplete" open={order !== null} onClose={onClose} size="md" title={delivery ? 'Mark Delivered' : 'Complete Order'} description={order ? `Order ${order.orderNumber}` : undefined}>
      {order ? <OrderCompleteForm key={order.orderId} order={order} pageTitle={pageTitle} delivery={delivery} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}

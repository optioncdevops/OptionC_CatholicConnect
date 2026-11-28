import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage, type ApiResult } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Alert, Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import type { StoreOrderCancelFormValues } from '../../types/StoreOrders.types'
import { STORE_ORDER_FIELD_LIMITS, storeMyOrderCancelSchema, storeOrderCancelSchema } from '../../validators/StoreOrders.validator'

export interface OrderCancelModalProps {
  /** The order to cancel; null keeps the dialog closed. */
  order: { orderId: number; orderNumber: string } | null
  pageTitle: string
  /** True for the office, where the reason is required; a member may leave it empty. */
  reasonRequired: boolean
  /** True when the order was paid online: the dialog says the payment goes back to the card. */
  paidOnline?: boolean
  /** Sends the cancellation and answers the API's result. */
  onCancelOrder: (orderId: number, values: StoreOrderCancelFormValues) => Promise<ApiResult<unknown>>
  onClose: () => void
}

interface OrderCancelFormProps extends Omit<OrderCancelModalProps, 'order'> {
  orderId: number
}

/** The reason of the cancellation. A refused cancellation (for example an order already collected) stays in the form. */
function OrderCancelForm({ orderId, pageTitle, reasonRequired, paidOnline, onCancelOrder, onClose }: OrderCancelFormProps) {
  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<StoreOrderCancelFormValues>({ resolver: zodResolver(reasonRequired ? storeOrderCancelSchema : storeMyOrderCancelSchema), defaultValues: { reason: '' } })
  //#endregion

  //#region Handlers
  const onValid = async (values: StoreOrderCancelFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await onCancelOrder(orderId, values))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StoreOrderCancelFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formOrderCancel" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      {paidOnline ? <Alert tone="info" title="Refund To Card">This order was paid online. Cancelling it sends the payment back to the card.</Alert> : null}
      <FormTextField control={control} id="txtOrderCancelReason" name="reason" label="Reason" required={reasonRequired} autoFocus placeholder="Enter reason" maxLength={STORE_ORDER_FIELD_LIMITS.orderReason} autoComplete="off" />
      {reasonRequired ? <FormRequiredNote id="txtOrderCancelRequiredNote" placement="inline" /> : null}
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveOrderCancel" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelOrderCancel" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** "Cancel Order": the stock held for the order is released at once. The member's reason is optional, the office's is required. */
export function OrderCancelModal({ order, pageTitle, reasonRequired, paidOnline, onCancelOrder, onClose }: OrderCancelModalProps) {
  //#region Render
  return (
    <Modal id="dlgOrderCancel" open={order !== null} onClose={onClose} title="Cancel Order" description={order ? `Order ${order.orderNumber}` : undefined}>
      {order ? <OrderCancelForm key={order.orderId} orderId={order.orderId} pageTitle={pageTitle} reasonRequired={reasonRequired} paidOnline={paidOnline} onCancelOrder={onCancelOrder} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}

import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useExtendOrder } from '../../hooks/useStoreOrders'
import type { StoreOrderExtendFormValues } from '../../types/StoreOrders.types'
import { toOrderExtendInput } from '../../utils/storeOrdersUtils'
import { STORE_ORDER_FIELD_LIMITS, storeOrderExtendSchema } from '../../validators/StoreOrders.validator'

export interface OrderExtendModalProps {
  /** The order whose hold is extended; null keeps the dialog closed. */
  order: { orderId: number; orderNumber: string } | null
  pageTitle: string
  onClose: () => void
}

interface OrderExtendFormProps extends Omit<OrderExtendModalProps, 'order'> {
  orderId: number
}

/** The hours to add to the hold. A refused extension (for example an order already collected or cancelled) stays in the form with the API's message. */
function OrderExtendForm({ orderId, pageTitle, onClose }: OrderExtendFormProps) {
  //#region Hooks
  const extend = useExtendOrder()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<StoreOrderExtendFormValues>({ resolver: zodResolver(storeOrderExtendSchema), defaultValues: { hours: '24' } })
  //#endregion

  //#region Handlers
  const onValid = async (values: StoreOrderExtendFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await extend.mutateAsync(toOrderExtendInput(orderId, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StoreOrderExtendFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formOrderExtend" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormTextField control={control} id="txtOrderExtendHours" name="hours" label="Hours To Add" required autoFocus placeholder="Enter hours" maxLength={STORE_ORDER_FIELD_LIMITS.hoursDigits} inputFormat="digits" autoComplete="off" />
      <FormRequiredNote id="txtOrderExtendRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveOrderExtend" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelOrderExtend" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** "Extend Hold": adds hours to the time the stock of an open order is held (1 to 720 hours). */
export function OrderExtendModal({ order, pageTitle, onClose }: OrderExtendModalProps) {
  //#region Render
  return (
    <Modal id="dlgOrderExtend" open={order !== null} onClose={onClose} title="Extend Hold" description={order ? `Order ${order.orderNumber}` : undefined}>
      {order ? <OrderExtendForm key={order.orderId} orderId={order.orderId} pageTitle={pageTitle} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}

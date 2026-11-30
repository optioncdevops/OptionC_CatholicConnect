import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useMarkDeliveryFailed } from '../../hooks/useStoreDelivery'
import type { StoreDeliveryFailedFormValues } from '../../types/StoreDelivery.types'
import { emptyStoreDeliveryFailed, toDeliveryFailedInput } from '../../utils/storeDeliveryUtils'
import { STORE_DELIVERY_FIELD_LIMITS, storeDeliveryFailedSchema } from '../../validators/StoreDelivery.validator'

export interface DeliveryFailedModalProps {
  /** The order whose delivery failed; null keeps the dialog closed. */
  order: { orderId: number; orderNumber: string } | null
  pageTitle: string
  onClose: () => void
}

interface DeliveryFailedFormProps {
  orderId: number
  pageTitle: string
  onClose: () => void
}

/** The reason the delivery failed (required; staff only, the member never reads it). */
function DeliveryFailedForm({ orderId, pageTitle, onClose }: DeliveryFailedFormProps) {
  //#region Hooks
  const failed = useMarkDeliveryFailed()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<StoreDeliveryFailedFormValues>({ resolver: zodResolver(storeDeliveryFailedSchema), defaultValues: emptyStoreDeliveryFailed() })
  //#endregion

  //#region Handlers
  const onValid = async (values: StoreDeliveryFailedFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await failed.mutateAsync(toDeliveryFailedInput(orderId, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StoreDeliveryFailedFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formDeliveryFailed" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormTextField control={control} id="txtDeliveryFailedReason" name="reason" label="Reason" required autoFocus placeholder="Enter reason" maxLength={STORE_DELIVERY_FIELD_LIMITS.reason} autoComplete="off" />
      <FormRequiredNote id="txtDeliveryFailedRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveDeliveryFailed" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelDeliveryFailed" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** "Delivery Failed": the order can then go out again or be returned to the parish. */
export function DeliveryFailedModal({ order, pageTitle, onClose }: DeliveryFailedModalProps) {
  //#region Render
  return (
    <Modal id="dlgDeliveryFailed" open={order !== null} onClose={onClose} title="Delivery Failed" description={order ? `Order ${order.orderNumber}` : undefined}>
      {order ? <DeliveryFailedForm key={order.orderId} orderId={order.orderId} pageTitle={pageTitle} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}

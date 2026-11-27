import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextField, FormTextarea } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useShipDelivery } from '../../hooks/useStoreDelivery'
import type { StoreDeliveryShipFormValues } from '../../types/StoreDelivery.types'
import { emptyStoreDeliveryShip, toDeliveryShipInput } from '../../utils/storeDeliveryUtils'
import { STORE_DELIVERY_FIELD_LIMITS, storeDeliveryShipSchema } from '../../validators/StoreDelivery.validator'

export interface DeliveryShipModalProps {
  /** The order to ship; null keeps the dialog closed. */
  order: { orderId: number; orderNumber: string } | null
  pageTitle: string
  onClose: () => void
}

interface DeliveryShipFormProps {
  orderId: number
  pageTitle: string
  onClose: () => void
}

/** The carrier (required), the tracking number and a note. A refused step (for example not enough stock) stays in the form. */
function DeliveryShipForm({ orderId, pageTitle, onClose }: DeliveryShipFormProps) {
  //#region Hooks
  const ship = useShipDelivery()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<StoreDeliveryShipFormValues>({ resolver: zodResolver(storeDeliveryShipSchema), defaultValues: emptyStoreDeliveryShip() })
  //#endregion

  //#region Handlers
  const onValid = async (values: StoreDeliveryShipFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await ship.mutateAsync(toDeliveryShipInput(orderId, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StoreDeliveryShipFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formDeliveryShip" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormTextField control={control} id="txtDeliveryCarrier" name="carrier" label="Carrier" required autoFocus placeholder="Enter carrier" maxLength={STORE_DELIVERY_FIELD_LIMITS.carrier} autoComplete="off" />
      <FormTextField control={control} id="txtDeliveryTrackingNumber" name="trackingNumber" label="Tracking Number" placeholder="Enter tracking number" maxLength={STORE_DELIVERY_FIELD_LIMITS.trackingNumber} autoComplete="off" />
      <FormTextarea control={control} id="txtaDeliveryShipNote" name="note" label="Note" placeholder="Enter note" rows={2} maxLength={STORE_DELIVERY_FIELD_LIMITS.note} />
      <FormRequiredNote id="txtDeliveryShipRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveDeliveryShip" type="submit" variant="primary" loading={isSubmitting}>Ship Order</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelDeliveryShip" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** "Ship Order": the stock is deducted when the order is shipped; the carrier and the tracking number are shown to the member. */
export function DeliveryShipModal({ order, pageTitle, onClose }: DeliveryShipModalProps) {
  //#region Render
  return (
    <Modal id="dlgDeliveryShip" open={order !== null} onClose={onClose} title="Ship Order" description={order ? `Order ${order.orderNumber}` : undefined}>
      {order ? <DeliveryShipForm key={order.orderId} orderId={order.orderId} pageTitle={pageTitle} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}

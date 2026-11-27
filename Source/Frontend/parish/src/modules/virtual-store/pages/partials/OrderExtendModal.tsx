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
import { emptyStoreExtendForm, toOrderExtendInput } from '../../utils/storeOrdersUtils'
import { STORE_ORDER_FIELD_LIMITS, storeOrderExtendSchema } from '../../validators/StoreOrders.validator'

export interface OrderExtendModalProps {
  /** The order whose hold is extended; null keeps the dialog closed. */
  order: { orderId: number; orderNumber: string } | null
  pageTitle: string
  onClose: () => void
}

interface OrderExtendFormProps {
  orderId: number
  pageTitle: string
  onClose: () => void
}

/** The hours added to the hold. */
function OrderExtendForm({ orderId, pageTitle, onClose }: OrderExtendFormProps) {
  //#region Hooks
  const extend = useExtendOrder()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<StoreOrderExtendFormValues>({ resolver: zodResolver(storeOrderExtendSchema), defaultValues: emptyStoreExtendForm() })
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
      <FormTextField control={control} id="txtOrderExtendHours" name="hours" label="Hours" required autoFocus placeholder="Enter hours to add" inputFormat="digits" maxLength={STORE_ORDER_FIELD_LIMITS.hoursDigits} hint="Added to the time the stock is held for this order." autoComplete="off" />
      <FormRequiredNote id="txtOrderExtendRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSaveOrderExtend" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelOrderExtend" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** "Extend Hold": the office gives a member more time to collect an open order. */
export function OrderExtendModal({ order, pageTitle, onClose }: OrderExtendModalProps) {
  //#region Render
  return (
    <Modal id="dlgOrderExtend" open={order !== null} onClose={onClose} title="Extend Hold" description={order ? `Order ${order.orderNumber}` : undefined}>
      {order ? <OrderExtendForm key={order.orderId} orderId={order.orderId} pageTitle={pageTitle} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}

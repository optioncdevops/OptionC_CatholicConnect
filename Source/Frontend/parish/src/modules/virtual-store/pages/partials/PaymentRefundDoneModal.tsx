import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useMarkRefundDone } from '../../hooks/useStorePayment'
import { emptyStorePaymentRefundDoneForm, toRefundDoneInput } from '../../utils/storePaymentUtils'
import type { StorePaymentRefundDoneFormValues } from '../../types/StorePayment.types'
import { STORE_PAYMENT_FIELD_LIMITS, storePaymentRefundDoneSchema } from '../../validators/StorePayment.validator'

export interface PaymentRefundDoneModalProps {
  /** The refund that was paid back by hand; null keeps the dialog closed. */
  refund: { refundId: number; refundNumber: string } | null
  pageTitle: string
  onClose: () => void
}

interface PaymentRefundDoneFormProps extends Omit<PaymentRefundDoneModalProps, 'refund'> {
  refundId: number
}

/** The reference of the refund as the payment provider admin shows it. A card number is refused. */
function PaymentRefundDoneForm({ refundId, pageTitle, onClose }: PaymentRefundDoneFormProps) {
  //#region Hooks
  const markDone = useMarkRefundDone()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<StorePaymentRefundDoneFormValues>({ resolver: zodResolver(storePaymentRefundDoneSchema), defaultValues: emptyStorePaymentRefundDoneForm() })
  //#endregion

  //#region Handlers
  const onValid = async (values: StorePaymentRefundDoneFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await markDone.mutateAsync(toRefundDoneInput(refundId, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StorePaymentRefundDoneFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formPaymentRefundDone" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormTextField control={control} id="txtPaymentRefundReference" name="gatewayRefundReference" label="Refund Reference" required autoFocus placeholder="Enter refund reference" hint="The reference shown by the payment provider after you refunded the payment there. Never a card number." maxLength={STORE_PAYMENT_FIELD_LIMITS.gatewayReference} autoComplete="off" />
      <FormRequiredNote id="txtPaymentRefundDoneRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSavePaymentRefundDone" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelPaymentRefundDone" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** "Mark Refund Done": the office refunded the payment by hand in the provider admin and records its reference. */
export function PaymentRefundDoneModal({ refund, pageTitle, onClose }: PaymentRefundDoneModalProps) {
  //#region Render
  return (
    <Modal id="dlgPaymentRefundDone" open={refund !== null} onClose={onClose} title="Mark Refund Done" description={refund ? `Refund ${refund.refundNumber}` : undefined}>
      {refund ? <PaymentRefundDoneForm key={refund.refundId} refundId={refund.refundId} pageTitle={pageTitle} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}

import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormTextField } from '@app/components/formControls'
import { Stack, Text } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useRequestRefund } from '../../hooks/useStorePayment'
import { newSubmissionKey } from '../../utils/storeInventoryUtils'
import { emptyStorePaymentRefundForm, toRefundRequestInput } from '../../utils/storePaymentUtils'
import { moneyText } from '../../utils/storeSalesUtils'
import type { StorePaymentRefundFormValues } from '../../types/StorePayment.types'
import { STORE_PAYMENT_FIELD_LIMITS, storePaymentRefundSchema } from '../../validators/StorePayment.validator'

export interface PaymentRefundTarget {
  orderId: number
  orderNumber: string
  /** What is left to refund of the payment. */
  refundableAmount: number
  currency: string | null
}

export interface PaymentRefundModalProps {
  /** The cancelled paid order to refund; null keeps the dialog closed. */
  target: PaymentRefundTarget | null
  pageTitle: string
  onClose: () => void
}

interface PaymentRefundFormProps extends Omit<PaymentRefundModalProps, 'target'> {
  target: PaymentRefundTarget
}

/** The refund of a cancelled paid order: an amount (empty refunds what is left) and a reason. A retry of the same form carries the same key, so the refund cannot be requested twice. */
function PaymentRefundForm({ target, pageTitle, onClose }: PaymentRefundFormProps) {
  //#region Hooks
  const request = useRequestRefund()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [submissionKey] = useState(newSubmissionKey)
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<StorePaymentRefundFormValues>({ resolver: zodResolver(storePaymentRefundSchema), defaultValues: emptyStorePaymentRefundForm() })
  //#endregion

  //#region Handlers
  const onValid = async (values: StorePaymentRefundFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await request.mutateAsync(toRefundRequestInput(target.orderId, values, submissionKey)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<StorePaymentRefundFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formPaymentRefund" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <Stack gap={3}>
        <Text id="txtPaymentRefundLeft" tone="muted">{`Left To Refund: ${moneyText(target.refundableAmount, target.currency)}`}</Text>
        <FormTextField control={control} id="txtPaymentRefundAmount" name="amount" label="Refund Amount" autoFocus placeholder="Enter refund amount" hint="Leave empty to refund what is left." inputMode="decimal" maxLength={STORE_PAYMENT_FIELD_LIMITS.refundAmountText} autoComplete="off" />
        <FormTextField control={control} id="txtPaymentRefundReason" name="reason" label="Reason" required placeholder="Enter reason" maxLength={STORE_PAYMENT_FIELD_LIMITS.refundReason} autoComplete="off" />
      </Stack>
      <FormRequiredNote id="txtPaymentRefundRequiredNote" placement="inline" />
      <FormActions variant="inline">
        <Button startIcon={<Icon as={Save} />} id="btnSavePaymentRefund" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelPaymentRefund" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** "Request Refund": the money goes back to the card of the payment through the gateway (Admin and Pastor); a gateway without a refund call leaves it for a manual refund. */
export function PaymentRefundModal({ target, pageTitle, onClose }: PaymentRefundModalProps) {
  //#region Render
  return (
    <Modal id="dlgPaymentRefund" open={target !== null} onClose={onClose} title="Request Refund" description={target ? `Order ${target.orderNumber}` : undefined}>
      {target ? <PaymentRefundForm key={target.orderId} target={target} pageTitle={pageTitle} onClose={onClose} /> : null}
    </Modal>
  )
  //#endregion
}

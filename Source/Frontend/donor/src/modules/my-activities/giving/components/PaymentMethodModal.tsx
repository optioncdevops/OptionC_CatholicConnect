import { useMemo, useState } from 'react'
import { CreditCard, Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote } from '@app/components/form'
import { FormRadioGroup, FormSelect, FormTextField } from '@app/components/formControls'
import { Fact, Show } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import type { PaymentMethodFields, PaymentMethodFormValues, PaymentMethodSubmitResult } from '../types/PaymentMethod.types'
import {
  ACH_HOLDER_OPTIONS, CARD_TYPE_OPTIONS, EXPIRY_MONTH_OPTIONS, METHOD_TYPE_OPTIONS, emptyPaymentMethodForm, expiryYearOptions, toPaymentMethodFields, withoutSecretFields,
} from '../utils/paymentMethodUtils'
import { METHOD_TYPE_IDS, PAYMENT_METHOD_LIMITS, cardNumberLength, paymentMethodSchema } from '../validators/PaymentMethod.validator'

interface PaymentMethodModalProps {
  open: boolean
  /** The title of the page that opened the dialog (the toast title). */
  pageTitle: string
  /** Receives the typed details: My Payment Methods saves them, Make Donation keeps them for the donation. A refusal keeps the dialog open. */
  onSubmit: (fields: PaymentMethodFields) => Promise<PaymentMethodSubmitResult>
  onClose: () => void
}

/** The fields of the dialog; mounted only while it is open, so every opening starts empty and closing drops what was typed. */
function PaymentMethodForm({ pageTitle, onSubmit, onClose }: Omit<PaymentMethodModalProps, 'open'>) {
  //#region States
  const [formError, setFormError] = useState<string>()
  const [failedReason, setFailedReason] = useState<string | null>(null)
  const today = todayIsoDate()
  //#endregion

  //#region Form
  const schema = useMemo(() => paymentMethodSchema(today), [today])
  const yearOptions = useMemo(() => expiryYearOptions(today), [today])
  const { control, handleSubmit, getValues, reset, formState: { isSubmitting } } = useForm<PaymentMethodFormValues>({ resolver: zodResolver(schema), defaultValues: emptyPaymentMethodForm() })
  const methodType = useWatch({ control, name: 'methodType' })
  const cardType = useWatch({ control, name: 'cardType' })
  const isCard = methodType === METHOD_TYPE_IDS.card
  const holderPrefix = isCard ? 'Card Holder' : 'Account Holder'
  //#endregion

  //#region Handlers
  const handleValid = async (values: PaymentMethodFormValues) => {
    setFormError(undefined)
    setFailedReason(null)
    const fields = toPaymentMethodFields(values)
    // The numbers and the CVV are wiped from the form whatever the answer: they are typed again for a new try.
    reset(withoutSecretFields(getValues()))
    const result = await onSubmit(fields)
    if (result.saved) return
    setFormError(result.message)
    setFailedReason(result.failedReason)
  }

  const handleInvalid = (errors: FieldErrors<PaymentMethodFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formPaymentMethod" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtPaymentMethodRequiredNote" placement="inline" />
      <FormRadioGroup id="rdoPaymentType" control={control} name="methodType" legend="Payment Type" required inline options={[...METHOD_TYPE_OPTIONS]} />
      <FormGrid cols={2}>
        <FormTextField
          id="txtHolderFirstName"
          control={control}
          name="holderFirstName"
          label={`${holderPrefix} First Name`}
          required
          autoFocus
          autoComplete={isCard ? 'cc-given-name' : 'given-name'}
          maxLength={PAYMENT_METHOD_LIMITS.holderName}
          placeholder={isCard ? 'Enter card holder first name' : 'Enter account holder first name'}
        />
        <FormTextField
          id="txtHolderLastName"
          control={control}
          name="holderLastName"
          label={`${holderPrefix} Last Name`}
          required
          autoComplete={isCard ? 'cc-family-name' : 'family-name'}
          maxLength={PAYMENT_METHOD_LIMITS.holderName}
          placeholder={isCard ? 'Enter card holder last name' : 'Enter account holder last name'}
        />
      </FormGrid>
      <Show when={isCard}>
        <FormGrid cols={2}>
          <FormSelect id="ddlCardType" control={control} name="cardType" label="Card Type" required placeholder="Select card type" options={[...CARD_TYPE_OPTIONS]} clearable={false} searchable={false} />
          <FormTextField
            id="txtCardNumber"
            control={control}
            name="cardNumber"
            label="Card Number"
            required
            inputFormat="digits"
            autoComplete="cc-number"
            maxLength={cardType === '' ? PAYMENT_METHOD_LIMITS.cardNumber : cardNumberLength(cardType)}
            startIcon={<Icon as={CreditCard} />}
            placeholder="Enter card number"
          />
          <FormSelect id="ddlExpiryMonth" control={control} name="expirationMonth" label="Expiry Month" required placeholder="Select expiry month" options={[...EXPIRY_MONTH_OPTIONS]} clearable={false} searchable={false} />
          <FormSelect id="ddlExpiryYear" control={control} name="expirationYear" label="Expiry Year" required placeholder="Select expiry year" options={yearOptions} clearable={false} searchable={false} />
          <FormTextField id="txtCvv" control={control} name="cvv" label="CVV" required inputFormat="digits" autoComplete="cc-csc" maxLength={PAYMENT_METHOD_LIMITS.cvvMax} placeholder="Enter CVV" />
        </FormGrid>
      </Show>
      <Show when={!isCard}>
        <FormGrid cols={2}>
          <FormSelect id="ddlAccountHolderType" control={control} name="achHolderType" label="Account Holder Type" required placeholder="Select account holder type" options={[...ACH_HOLDER_OPTIONS]} clearable={false} searchable={false} />
          <FormTextField
            id="txtRoutingNumber"
            control={control}
            name="routingNumber"
            label="Routing Number"
            required
            inputFormat="digits"
            autoComplete="off"
            maxLength={PAYMENT_METHOD_LIMITS.routingNumber}
            placeholder="Enter routing number"
          />
          <FormTextField
            id="txtAccountNumber"
            control={control}
            name="accountNumber"
            label="Account Number"
            required
            inputFormat="digits"
            autoComplete="off"
            maxLength={PAYMENT_METHOD_LIMITS.accountNumberMax}
            hint="Checking accounts only."
            placeholder="Enter account number"
          />
        </FormGrid>
      </Show>
      <Show when={failedReason}>
        <Fact id="txtPaymentMethodFailedReason" label="Failed Reason" value={failedReason} />
      </Show>
      <FormActions variant="inline">
        <Button id="btnSavePaymentMethod" type="submit" variant="primary" startIcon={<Icon as={Save} />} loading={isSubmitting}>Save</Button>
        <Button id="btnCancelPaymentMethod" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/**
 * Add Payment Method (MattMoney's own form): Payment Type Credit Card or eCheck; a card asks the holder's names, Card Type, Card Number, Expiry
 * Month and Year and CVV, an eCheck (a checking account) the holder's names, Account Holder Type, Routing Number and Account Number. The rules
 * are a preview of the API's; the numbers are never stored in the browser and are wiped from the form after every submit. Used by My Payment
 * Methods (saved at once) and Make Donation (sent with the donation).
 */
export function PaymentMethodModal({ open, pageTitle, onSubmit, onClose }: PaymentMethodModalProps) {
  return (
    <Modal id="dlgPaymentMethod" open={open} onClose={onClose} title="Add Payment Method" size="lg">
      {open && <PaymentMethodForm pageTitle={pageTitle} onSubmit={onSubmit} onClose={onClose} />}
    </Modal>
  )
}

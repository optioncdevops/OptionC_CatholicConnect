import { useMemo, useState } from 'react'
import { CreditCard, Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage, type ApiResult } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRadioGroup, FormRequiredNote, FormSelect, FormTextField } from '@app/components/formControls'
import { Fact, Show } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { usePayOrder } from '../../hooks/useStorePayment'
import type { StorePaymentStatus } from '../../types/StorePayment.types'
import type { StorePayMethodFormValues } from '../../types/StorePayMethod.types'
import { STORE_ACH_HOLDER_OPTIONS, STORE_CARD_TYPE_OPTIONS, STORE_EXPIRY_MONTH_OPTIONS, STORE_METHOD_TYPE_OPTIONS, emptyStorePayForm, storeExpiryYearOptions, toStorePayOrderInput, withoutStoreSecretFields } from '../../utils/storePayMethodUtils'
import { STORE_METHOD_TYPE_IDS, STORE_PAY_LIMITS, storeCardNumberLength, storePaySchema } from '../../validators/StorePayMethod.validator'

export interface StorePayModalProps {
  /** Whether the dialog is open. */
  open: boolean
  /** The order to pay: the API takes its stored total, never an amount from the browser. */
  orderId: number
  /** The title of the page the toast and the form error are shown under. */
  pageTitle: string
  /** The total of the order as text, shown to the member (the API charges its own stored value); omitted when the caller does not have it. */
  totalText?: string
  onClose: () => void
  /** Called with the API's answer once the payment was accepted (paid, or a bank debit that is being processed). */
  onPaid: (result: ApiResult<StorePaymentStatus>) => void
}

/** The fields of the dialog; mounted only while it is open, so every opening starts empty and closing drops what was typed. */
function StorePayForm({ orderId, pageTitle, totalText, onClose, onPaid }: Omit<StorePayModalProps, 'open'>) {
  //#region Hooks
  const pay = usePayOrder()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const today = todayIsoDate()
  //#endregion

  //#region Form
  const schema = useMemo(() => storePaySchema(today), [today])
  const yearOptions = useMemo(() => storeExpiryYearOptions(today), [today])
  const { control, handleSubmit, getValues, reset } = useForm<StorePayMethodFormValues>({ resolver: zodResolver(schema), defaultValues: emptyStorePayForm() })
  const methodType = useWatch({ control, name: 'methodType' })
  const cardType = useWatch({ control, name: 'cardType' })
  const isCard = methodType === STORE_METHOD_TYPE_IDS.card
  const holderPrefix = isCard ? 'Card Holder' : 'Account Holder'
  //#endregion

  //#region Handlers
  const handleValid = async (values: StorePayMethodFormValues) => {
    setFormError(undefined)
    const input = toStorePayOrderInput(orderId, values)
    // The numbers and the CVV are wiped from the form whatever the answer: they are typed again for a new try.
    reset(withoutStoreSecretFields(getValues()))
    try {
      onPaid(await pay.mutateAsync(input))
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<StorePayMethodFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Form id="formStorePay" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <Show when={totalText !== undefined}>
        <Fact id="txtStorePayAmount" label="Amount Due" value={totalText} />
      </Show>
      <FormRequiredNote id="txtStorePayRequiredNote" placement="inline" />
      <FormRadioGroup id="rdoStorePayType" control={control} name="methodType" legend="Payment Type" required inline options={[...STORE_METHOD_TYPE_OPTIONS]} />
      <FormGrid cols={2}>
        <FormTextField
          id="txtStoreHolderFirstName"
          control={control}
          name="holderFirstName"
          label={`${holderPrefix} First Name`}
          required
          autoFocus
          autoComplete={isCard ? 'cc-given-name' : 'given-name'}
          maxLength={STORE_PAY_LIMITS.holderName}
          placeholder={isCard ? 'Enter card holder first name' : 'Enter account holder first name'}
        />
        <FormTextField
          id="txtStoreHolderLastName"
          control={control}
          name="holderLastName"
          label={`${holderPrefix} Last Name`}
          required
          autoComplete={isCard ? 'cc-family-name' : 'family-name'}
          maxLength={STORE_PAY_LIMITS.holderName}
          placeholder={isCard ? 'Enter card holder last name' : 'Enter account holder last name'}
        />
      </FormGrid>
      <Show when={isCard}>
        <FormGrid cols={2}>
          <FormSelect id="ddlStoreCardType" control={control} name="cardType" label="Card Type" required searchable={false} clearable={false} placeholder="Select card type" options={[...STORE_CARD_TYPE_OPTIONS]} />
          <FormTextField
            id="txtStoreCardNumber"
            control={control}
            name="cardNumber"
            label="Card Number"
            required
            inputFormat="digits"
            autoComplete="cc-number"
            maxLength={cardType === '' ? STORE_PAY_LIMITS.cardNumber : storeCardNumberLength(cardType)}
            startIcon={<Icon as={CreditCard} />}
            placeholder="Enter card number"
          />
          <FormSelect id="ddlStoreExpiryMonth" control={control} name="expirationMonth" label="Expiry Month" required searchable={false} clearable={false} placeholder="Select expiry month" options={[...STORE_EXPIRY_MONTH_OPTIONS]} />
          <FormSelect id="ddlStoreExpiryYear" control={control} name="expirationYear" label="Expiry Year" required searchable={false} clearable={false} placeholder="Select expiry year" options={yearOptions} />
          <FormTextField id="txtStoreCvv" control={control} name="cvv" label="CVV" required inputFormat="digits" autoComplete="cc-csc" maxLength={STORE_PAY_LIMITS.cvvMax} placeholder="Enter CVV" />
        </FormGrid>
      </Show>
      <Show when={!isCard}>
        <FormGrid cols={2}>
          <FormSelect id="ddlStoreAccountHolderType" control={control} name="achHolderType" label="Account Holder Type" required searchable={false} clearable={false} placeholder="Select account holder type" options={[...STORE_ACH_HOLDER_OPTIONS]} />
          <FormTextField
            id="txtStoreRoutingNumber"
            control={control}
            name="routingNumber"
            label="Routing Number"
            required
            inputFormat="digits"
            autoComplete="off"
            maxLength={STORE_PAY_LIMITS.routingNumber}
            placeholder="Enter routing number"
          />
          <FormTextField
            id="txtStoreAccountNumber"
            control={control}
            name="accountNumber"
            label="Account Number"
            required
            inputFormat="digits"
            autoComplete="off"
            maxLength={STORE_PAY_LIMITS.accountNumberMax}
            hint="Checking accounts only."
            placeholder="Enter account number"
          />
        </FormGrid>
      </Show>
      <FormActions variant="inline">
        <Button id="btnStorePay" type="submit" variant="primary" startIcon={<Icon as={Save} />} loading={pay.isPending}>Save</Button>
        <Button id="btnCancelStorePay" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/**
 * The payment dialog of the Virtual Store (the model of the booking payment of Event, MattMoney's own rules): Payment Type Credit Card or eCheck; a card asks the holder's names, Card
 * Type, Card Number, Expiry Month and Year and CVV, an eCheck (a checking account) the holder's names, Account Holder Type, Routing Number and Account Number. The rules are a preview of
 * the API's; the numbers are never stored in the browser and are wiped from the form after every submit. The API stores the account at MattMoney and charges the stored order total; a
 * refusal stays in the dialog.
 */
export function StorePayModal({ open, orderId, pageTitle, totalText, onClose, onPaid }: StorePayModalProps) {
  return (
    <Modal id="dlgStorePay" open={open} onClose={onClose} title="Pay For Your Order" size="lg">
      {open && <StorePayForm orderId={orderId} pageTitle={pageTitle} totalText={totalText} onClose={onClose} onPaid={onPaid} />}
    </Modal>
  )
}

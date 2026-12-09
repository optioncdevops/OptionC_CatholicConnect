import { CreditCard, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useState } from 'react'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormNativeSelect, FormRequiredNote, FormTextField, TextField } from '@app/components/form'
import { Row } from '@app/components/layout'
import { Alert, Button, Icon, Modal } from '@app/components/ui'
import { formatMoney } from '@app/utilities/format'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { usePayBooking } from '../../hooks/useBookings'
import type { CardPaymentFormValues } from '../../types/Booking.types'
import { cardTypeText, emptyCardPayment, toCardPaymentInput, toExpiryMonthOptions, toExpiryYearOptions } from '../../utils/bookingUtils'
import { PAYMENT_FIELD_LIMITS, cardPaymentSchema } from '../../validators/Booking.validator'

export interface CardPaymentModalProps {
  /** The booking to pay. */
  bookingId: number
  /** The total of the booking, shown in the dialog. */
  totalAmount: number
  /** The title of the page: the title of every toast (rule F-11). */
  pageTitle: string
  /** Called after the API accepted the payment, when the dialog has shown its message. */
  onPaid: () => void
  onClose: () => void
}

/**
 * "Pay For Your Booking" as a dialog: the card number, expiry, security code and holder name, with the card type read from the number. The card goes
 * to the API in one call and is never logged or stored here; the dialog is mounted only while open, so closing it clears the form. A refusal shows the
 * API's message in the dialog and keeps it open; a success shows the message in a toast and closes it.
 */
export function CardPaymentModal({ bookingId, totalAmount, pageTitle, onPaid, onClose }: CardPaymentModalProps) {
  //#region Hooks
  const pay = usePayBooking()
  const { control, handleSubmit } = useForm<CardPaymentFormValues>({ resolver: zodResolver(cardPaymentSchema), defaultValues: emptyCardPayment() })
  const cardNumber = useWatch({ control, name: 'cardNumber' })
  //#endregion

  //#region States
  const [failure, setFailure] = useState('')
  //#endregion

  //#region Handlers
  const onValid = (values: CardPaymentFormValues) => {
    setFailure('')
    pay.mutate(
      { id: bookingId, input: toCardPaymentInput(values) },
      {
        onSuccess: (result) => {
          notify.result(pageTitle, result)
          onPaid()
        },
        onError: (e) => { setFailure(errorMessage(e)) },
      },
    )
  }

  const onInvalid = (errors: FieldErrors<CardPaymentFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgCardPayment" open onClose={onClose} title="Pay For Your Booking" description={`Total ${formatMoney(totalAmount)}`} size="xl">
      <Form id="formCardPayment" onSubmit={(e) => { e.stopPropagation(); void handleSubmit(onValid, onInvalid)(e) }}>
        {failure && <Alert tone="danger" title="Payment Not Completed">{failure}</Alert>}
        <Row justify="end">
          <FormRequiredNote id="txtCardPaymentRequiredNote" placement="inline" />
        </Row>
        <FormGrid cols={2}>
          <FormTextField control={control} id="txtCardNumber" name="cardNumber" label="Card Number" required autoFocus inputMode="numeric" autoComplete="cc-number" placeholder="Enter card number" maxLength={PAYMENT_FIELD_LIMITS.numberTyped} />
          <TextField id="txtCardType" label="Card Type" value={cardTypeText(cardNumber)} readOnly placeholder="Detected from the card number" />
          <FormNativeSelect control={control} id="ddlCardExpiryMonth" name="expirationMonth" label="Expiry Month" required placeholder="Select month" options={toExpiryMonthOptions()} />
          <FormNativeSelect control={control} id="ddlCardExpiryYear" name="expirationYear" label="Expiry Year" required placeholder="Select year" options={toExpiryYearOptions()} />
          <FormTextField control={control} id="txtCardCvv" name="cvv" label="CVV" required type="password" inputMode="numeric" autoComplete="cc-csc" placeholder="Enter security code" maxLength={PAYMENT_FIELD_LIMITS.cvvAmex} inputFormat="digits" />
          <FormTextField control={control} id="txtCardHolderFirstName" name="holderFirstName" label="Card Holder First Name" required autoComplete="cc-given-name" placeholder="Enter first name" maxLength={PAYMENT_FIELD_LIMITS.name} />
          <FormTextField control={control} id="txtCardHolderLastName" name="holderLastName" label="Card Holder Last Name" required autoComplete="cc-family-name" placeholder="Enter last name" maxLength={PAYMENT_FIELD_LIMITS.name} />
        </FormGrid>
        <FormActions variant="centered">
          <Button startIcon={<Icon as={CreditCard} />} id="btnPayBooking" type="submit" variant="primary" loading={pay.isPending}>Pay {formatMoney(totalAmount)}</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelPayment" variant="outline" disabled={pay.isPending} onClick={onClose}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}

import type { Option } from '@app/components/formControls'
import { ApiError } from '@app/config/httpClient'
import { monthName } from '@app/utilities/dateFormat'
import { idToText, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { PaymentChoice, PaymentMethod, PaymentMethodFields, PaymentMethodFormValues } from '../types/PaymentMethod.types'
import { ACH_HOLDER_IDS, CARD_TYPE_IDS, METHOD_TYPE_IDS, PAYMENT_METHOD_LIMITS, firstExpiryYear } from '../validators/PaymentMethod.validator'

/** The path of My Payment Methods (the Donor menu path 316, seeded by the database). */
export const PAYMENT_METHOD_PATHS = Object.freeze({ list: '/payment-methods' } as const)

/** The value of the "Add New Card / eCheck" choice of Make Donation's Payment Method. */
export const NEW_PAYMENT_CHOICE = 'new'

/** No payment (an edit of a schedule that is not paid now). */
export const NO_PAYMENT: PaymentChoice = Object.freeze({ paymentMethodId: null, newPaymentMethod: null })

/** Payment Type. */
export const METHOD_TYPE_OPTIONS: readonly Option[] = Object.freeze([
  { value: METHOD_TYPE_IDS.card, label: 'Credit Card' },
  { value: METHOD_TYPE_IDS.eCheck, label: 'eCheck' },
])

/** Card Type (MattMoney's codes). */
export const CARD_TYPE_OPTIONS: readonly Option[] = Object.freeze([
  { value: CARD_TYPE_IDS.amex, label: 'American Express' },
  { value: CARD_TYPE_IDS.discover, label: 'Discover' },
  { value: CARD_TYPE_IDS.masterCard, label: 'MasterCard' },
  { value: CARD_TYPE_IDS.visa, label: 'Visa' },
])

/** Account Holder Type (a checking account; MattMoney's codes). */
export const ACH_HOLDER_OPTIONS: readonly Option[] = Object.freeze([
  { value: ACH_HOLDER_IDS.personal, label: 'Personal' },
  { value: ACH_HOLDER_IDS.business, label: 'Business' },
])

/** Expiry Month: January to December (the value is the month number). */
export const EXPIRY_MONTH_OPTIONS: readonly Option[] = Object.freeze(
  Array.from({ length: PAYMENT_METHOD_LIMITS.monthMax }, (_, index) => ({ value: String(index + 1), label: monthName(index + 1) })),
)

/** Expiry Year: the current year to 2099. */
export const expiryYearOptions = (today: string): Option[] => {
  const first = firstExpiryYear(today)
  return Array.from({ length: Math.max(PAYMENT_METHOD_LIMITS.expirationYearMax - first + 1, 0) }, (_, index) => ({ value: String(first + index), label: String(first + index) }))
}

/** An empty add form: a credit card, nothing typed. */
export const emptyPaymentMethodForm = (): PaymentMethodFormValues => ({
  methodType: METHOD_TYPE_IDS.card,
  holderFirstName: '',
  holderLastName: '',
  cardType: '',
  cardNumber: '',
  expirationMonth: '',
  expirationYear: '',
  cvv: '',
  achHolderType: ACH_HOLDER_IDS.personal,
  routingNumber: '',
  accountNumber: '',
})

/** The form values with the card and bank numbers and the CVV wiped (after every submit). */
export const withoutSecretFields = (values: PaymentMethodFormValues): PaymentMethodFormValues => ({ ...values, cardNumber: '', cvv: '', routingNumber: '', accountNumber: '' })

/** The details of the form as the API takes them: only the fields of the chosen type, the names trimmed. */
export const toPaymentMethodFields = (values: PaymentMethodFormValues): PaymentMethodFields => {
  const isCard = values.methodType === METHOD_TYPE_IDS.card
  return {
    methodType: isCard ? 1 : 2,
    holderFirstName: values.holderFirstName.trim(),
    holderLastName: values.holderLastName.trim(),
    cardType: isCard ? toPositiveInt(values.cardType) ?? null : null,
    cardNumber: isCard ? values.cardNumber : null,
    expirationMonth: isCard ? toPositiveInt(values.expirationMonth) ?? null : null,
    expirationYear: isCard ? toPositiveInt(values.expirationYear) ?? null : null,
    cvv: isCard ? values.cvv : null,
    achHolderType: isCard ? null : toNumberOrUndefined(values.achHolderType) ?? null,
    routingNumber: isCard ? null : values.routingNumber,
    accountNumber: isCard ? null : values.accountNumber,
  }
}

/** The label of a card type code, or `-`. */
const cardTypeLabel = (cardType: number | null): string => CARD_TYPE_OPTIONS.find((option) => option.value === idToText(cardType))?.label ?? '-'

/** True for a bank account (eCheck). */
export const isECheck = (method: Pick<PaymentMethod, 'methodType'> | Pick<PaymentMethodFields, 'methodType'>): boolean => method.methodType === 2

/** "Visa | XXXX-1111" or "eCheck | XXXX-6789" (MattMoney's own list). */
export const accountLabel = (method: Pick<PaymentMethod, 'methodType' | 'cardType' | 'last4'>): string =>
  `${isECheck(method) ? 'eCheck' : cardTypeLabel(method.cardType)} | XXXX-${method.last4 || '----'}`

/** The account label of details typed now (the last four digits of the number). */
export const newAccountLabel = (fields: PaymentMethodFields): string =>
  accountLabel({ methodType: fields.methodType, cardType: fields.cardType, last4: (isECheck(fields) ? fields.accountNumber : fields.cardNumber)?.slice(-4) ?? '' })

/** "Credit Card", or "Personal Checking" / "Business Checking" for an eCheck. */
export const accountTypeLabel = (method: Pick<PaymentMethod, 'methodType' | 'achHolderType'>): string =>
  (isECheck(method) ? `${method.achHolderType === 1 ? 'Business' : 'Personal'} Checking` : 'Credit Card')

/** The holder's full name. */
export const holderName = (method: Pick<PaymentMethod, 'holderFirstName' | 'holderLastName'>): string =>
  `${method.holderFirstName} ${method.holderLastName}`.trim() || '-'

/** The Payment Method choices of Make Donation: the saved methods (Primary marked) and "Add New Card / eCheck". */
export const paymentChoiceOptions = (methods: readonly PaymentMethod[], newLabel: string | undefined): Option[] => [
  ...methods.map((method) => ({ value: idToText(method.paymentMethodId), label: `${accountLabel(method)} - ${holderName(method)}`, description: method.isPrimary ? 'Primary' : undefined })),
  { value: NEW_PAYMENT_CHOICE, label: newLabel ? `New: ${newLabel}` : 'Add New Card / eCheck' },
]

/** The `payment` of a donation from the chosen option: a saved method, or the new details typed in the dialog. */
export const toPaymentChoice = (choice: string, newMethod: PaymentMethodFields | null): PaymentChoice => {
  if (choice === NEW_PAYMENT_CHOICE) return { paymentMethodId: null, newPaymentMethod: newMethod }
  const paymentMethodId = toPositiveInt(choice)
  return paymentMethodId ? { paymentMethodId, newPaymentMethod: null } : NO_PAYMENT
}

/** MattMoney's reason carried by a refused call (`resultData.failedReason` of a 422), or `undefined`. */
export const failedReasonFromError = (error: unknown): string | undefined => {
  if (!(error instanceof ApiError) || typeof error.body !== 'object' || error.body === null || !('resultData' in error.body)) return undefined
  const data = error.body.resultData
  return typeof data === 'object' && data !== null && 'failedReason' in data && typeof data.failedReason === 'string' && data.failedReason !== '' ? data.failedReason : undefined
}

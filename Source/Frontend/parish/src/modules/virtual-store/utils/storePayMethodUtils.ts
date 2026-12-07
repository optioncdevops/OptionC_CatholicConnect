import type { Option } from '@app/components/formControls'
import { monthName } from '@app/utilities/dateFormat'
import { toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { StorePayOrderInput, StorePayMethodFormValues } from '../types/StorePayMethod.types'
import { STORE_ACH_HOLDER_IDS, STORE_CARD_TYPE_IDS, STORE_METHOD_TYPE_IDS, STORE_PAY_LIMITS, storeFirstExpiryYear } from '../validators/StorePayMethod.validator'

/** Payment Type. */
export const STORE_METHOD_TYPE_OPTIONS: readonly Option[] = Object.freeze([
  { value: STORE_METHOD_TYPE_IDS.card, label: 'Credit Card' },
  { value: STORE_METHOD_TYPE_IDS.eCheck, label: 'eCheck' },
])

/** Card Type (MattMoney's codes). */
export const STORE_CARD_TYPE_OPTIONS: readonly Option[] = Object.freeze([
  { value: STORE_CARD_TYPE_IDS.amex, label: 'American Express' },
  { value: STORE_CARD_TYPE_IDS.discover, label: 'Discover' },
  { value: STORE_CARD_TYPE_IDS.masterCard, label: 'MasterCard' },
  { value: STORE_CARD_TYPE_IDS.visa, label: 'Visa' },
])

/** Account Holder Type (a checking account; MattMoney's codes). */
export const STORE_ACH_HOLDER_OPTIONS: readonly Option[] = Object.freeze([
  { value: STORE_ACH_HOLDER_IDS.personal, label: 'Personal' },
  { value: STORE_ACH_HOLDER_IDS.business, label: 'Business' },
])

/** Expiry Month: January to December (the value is the month number). */
export const STORE_EXPIRY_MONTH_OPTIONS: readonly Option[] = Object.freeze(
  Array.from({ length: STORE_PAY_LIMITS.monthMax }, (_, index) => ({ value: String(index + 1), label: monthName(index + 1) })),
)

/** Expiry Year: the current year to 2099. */
export const storeExpiryYearOptions = (today: string): Option[] => {
  const first = storeFirstExpiryYear(today)
  return Array.from({ length: Math.max(STORE_PAY_LIMITS.expirationYearMax - first + 1, 0) }, (_, index) => ({ value: String(first + index), label: String(first + index) }))
}

/** An empty payment form: a credit card, nothing typed. */
export const emptyStorePayForm = (): StorePayMethodFormValues => ({
  methodType: STORE_METHOD_TYPE_IDS.card,
  holderFirstName: '',
  holderLastName: '',
  cardType: '',
  cardNumber: '',
  expirationMonth: '',
  expirationYear: '',
  cvv: '',
  achHolderType: STORE_ACH_HOLDER_IDS.personal,
  routingNumber: '',
  accountNumber: '',
})

/** The form values with the card and bank numbers and the CVV wiped (after every submit: they are typed again for a new try). */
export const withoutStoreSecretFields = (values: StorePayMethodFormValues): StorePayMethodFormValues => ({ ...values, cardNumber: '', cvv: '', routingNumber: '', accountNumber: '' })

/** The body of `PayOrder` from the form: only the fields of the chosen type, the names trimmed. */
export const toStorePayOrderInput = (orderId: number, values: StorePayMethodFormValues): StorePayOrderInput => {
  const isCard = values.methodType === STORE_METHOD_TYPE_IDS.card
  return {
    orderId,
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

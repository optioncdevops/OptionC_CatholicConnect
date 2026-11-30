import { z } from 'zod'
import { isoYear } from '@app/utilities/dateFormat'
import { toPositiveInt } from '@app/utilities/valueConvert'

/**
 * The limits of a new card or bank account: the Donor API's `PaymentLimits` and `PaymentMethodFieldsValidator` (holder names 32 letters,
 * card number 15 digits for American Express and 16 for the others, CVV 3 or 4 digits, expiry year up to 2099, routing number 9 digits,
 * account number 7 to 17 digits, checking accounts only). The API validator is authoritative.
 */
export const PAYMENT_METHOD_LIMITS = Object.freeze({
  holderName: 32,
  cardNumberAmex: 15,
  cardNumber: 16,
  cvvMin: 3,
  cvvMax: 4,
  monthMax: 12,
  expirationYearMax: 2099,
  routingNumber: 9,
  accountNumberMin: 7,
  accountNumberMax: 17,
} as const)

/** Payment Type (as text): 1 Credit Card, 2 eCheck. */
export const METHOD_TYPE_IDS = Object.freeze({ card: '1', eCheck: '2' } as const)

/** Card Type (as text): 1 American Express, 2 Discover, 3 MasterCard, 4 Visa. */
export const CARD_TYPE_IDS = Object.freeze({ amex: '1', discover: '2', masterCard: '3', visa: '4' } as const)

/** Account Holder Type (as text): 0 Personal, 1 Business. */
export const ACH_HOLDER_IDS = Object.freeze({ personal: '0', business: '1' } as const)

/** The texts of the add form: the API's own texts where it has one, Title Case sentences that name the field. */
export const PAYMENT_METHOD_MESSAGES = Object.freeze({
  methodTypeInvalid: 'Select A Valid Payment Method Type.',
  holderFirstNameRequired: 'Holder First Name Is Required.',
  holderLastNameRequired: 'Holder Last Name Is Required.',
  holderNameInvalid: `Holder Name Must Be At Most ${String(PAYMENT_METHOD_LIMITS.holderName)} Letters.`,
  cardTypeRequired: 'Card Type Is Required.',
  cardNumberRequired: 'Card Number Is Required.',
  cardNumberInvalid: 'Enter A Valid Card Number.',
  cardNumberTypeMismatch: 'The Card Number Does Not Match The Card Type.',
  expiryMonthRequired: 'Expiry Month Is Required.',
  expiryYearRequired: 'Expiry Year Is Required.',
  expiryInvalid: 'Enter A Valid Expiry Date.',
  cardExpired: 'The Card Has Expired.',
  cvvRequired: 'CVV Is Required.',
  cvvInvalid: 'CVV Must Be 3 Or 4 Digits.',
  achHolderTypeRequired: 'Account Holder Type Is Required.',
  routingNumberRequired: 'Routing Number Is Required.',
  routingNumberInvalid: `Routing Number Must Be ${String(PAYMENT_METHOD_LIMITS.routingNumber)} Digits.`,
  accountNumberRequired: 'Account Number Is Required.',
  accountNumberInvalid: `Account Number Must Be ${String(PAYMENT_METHOD_LIMITS.accountNumberMin)} To ${String(PAYMENT_METHOD_LIMITS.accountNumberMax)} Digits.`,
} as const)

/** A holder name: letters, spaces, apostrophes and hyphens (the API's `HolderNamePattern`). */
const HOLDER_NAME_PATTERN = /^[\p{L}' -]+$/u

/** Digits only. */
const DIGITS_PATTERN = /^\d+$/

/** The length of a card number of the type: 15 for American Express, 16 for the others. */
export const cardNumberLength = (cardType: string): number =>
  (cardType === CARD_TYPE_IDS.amex ? PAYMENT_METHOD_LIMITS.cardNumberAmex : PAYMENT_METHOD_LIMITS.cardNumber)

/** True when the first digits fit the card type: American Express 34 / 37, Visa 4, MasterCard 51-55 or 2221-2720, Discover 6011, 65 or 644-649. */
export const cardNumberMatchesType = (cardType: string, number: string): boolean => {
  const first = (length: number): number => toPositiveInt(number.slice(0, length)) ?? 0
  if (cardType === CARD_TYPE_IDS.amex) return number.startsWith('34') || number.startsWith('37')
  if (cardType === CARD_TYPE_IDS.visa) return number.startsWith('4')
  if (cardType === CARD_TYPE_IDS.masterCard) return (first(2) >= 51 && first(2) <= 55) || (first(4) >= 2221 && first(4) <= 2720)
  if (cardType === CARD_TYPE_IDS.discover) return number.startsWith('6011') || number.startsWith('65') || (first(3) >= 644 && first(3) <= 649)
  return false
}

/** The Luhn check of a card number (digits only). */
export const passesLuhn = (number: string): boolean => {
  let sum = 0
  for (let index = 0; index < number.length; index += 1) {
    const digit = number.charCodeAt(number.length - 1 - index) - 48
    const doubled = digit * 2
    sum += index % 2 === 1 ? (doubled > 9 ? doubled - 9 : doubled) : digit
  }
  return sum % 10 === 0
}

/** The current year and month of `today` (`yyyy-MM-dd`). */
const yearAndMonth = (today: string): { year: number; month: number } => ({ year: isoYear(today) ?? 0, month: toPositiveInt(today.slice(5, 7)) ?? 0 })

/** The first year a card may expire in (the year of `today`, `yyyy-MM-dd`). */
export const firstExpiryYear = (today: string): number => yearAndMonth(today).year

/**
 * The schema of the add form (a preview of the API's `PaymentMethodFieldsValidator`, same texts): the holder names for both types; for a card
 * the type, a number of the type's length, prefix and Luhn check, an expiry month and year not before the current month, and the CVV; for an
 * eCheck the holder type, the routing number and the account number. `today` is `yyyy-MM-dd`.
 */
export const paymentMethodSchema = (today: string) =>
  z
    .object({
      methodType: z.string(),
      holderFirstName: z.string(),
      holderLastName: z.string(),
      cardType: z.string(),
      cardNumber: z.string(),
      expirationMonth: z.string(),
      expirationYear: z.string(),
      cvv: z.string(),
      achHolderType: z.string(),
      routingNumber: z.string(),
      accountNumber: z.string(),
    })
    .superRefine((values, ctx) => {
      const issue = (path: string, message: string) => { ctx.addIssue({ code: 'custom', path: [path], message }) }
      const holderName = (path: string, value: string, required: string) => {
        const name = value.trim()
        if (name === '') issue(path, required)
        else if (name.length > PAYMENT_METHOD_LIMITS.holderName || !HOLDER_NAME_PATTERN.test(name)) issue(path, PAYMENT_METHOD_MESSAGES.holderNameInvalid)
      }

      if (values.methodType !== METHOD_TYPE_IDS.card && values.methodType !== METHOD_TYPE_IDS.eCheck) {
        issue('methodType', PAYMENT_METHOD_MESSAGES.methodTypeInvalid)
        return
      }
      holderName('holderFirstName', values.holderFirstName, PAYMENT_METHOD_MESSAGES.holderFirstNameRequired)
      holderName('holderLastName', values.holderLastName, PAYMENT_METHOD_MESSAGES.holderLastNameRequired)

      if (values.methodType === METHOD_TYPE_IDS.card) {
        if (values.cardType === '') issue('cardType', PAYMENT_METHOD_MESSAGES.cardTypeRequired)
        if (values.cardNumber === '') issue('cardNumber', PAYMENT_METHOD_MESSAGES.cardNumberRequired)
        else if (!DIGITS_PATTERN.test(values.cardNumber) || (values.cardType !== '' && values.cardNumber.length !== cardNumberLength(values.cardType))) issue('cardNumber', PAYMENT_METHOD_MESSAGES.cardNumberInvalid)
        else if (values.cardType !== '' && !cardNumberMatchesType(values.cardType, values.cardNumber)) issue('cardNumber', PAYMENT_METHOD_MESSAGES.cardNumberTypeMismatch)
        else if (!passesLuhn(values.cardNumber)) issue('cardNumber', PAYMENT_METHOD_MESSAGES.cardNumberInvalid)

        const month = toPositiveInt(values.expirationMonth)
        const year = toPositiveInt(values.expirationYear)
        const now = yearAndMonth(today)
        if (values.expirationMonth === '') issue('expirationMonth', PAYMENT_METHOD_MESSAGES.expiryMonthRequired)
        else if (month === undefined || month > PAYMENT_METHOD_LIMITS.monthMax) issue('expirationMonth', PAYMENT_METHOD_MESSAGES.expiryInvalid)
        if (values.expirationYear === '') issue('expirationYear', PAYMENT_METHOD_MESSAGES.expiryYearRequired)
        else if (year === undefined || year > PAYMENT_METHOD_LIMITS.expirationYearMax) issue('expirationYear', PAYMENT_METHOD_MESSAGES.expiryInvalid)
        else if (month !== undefined && month <= PAYMENT_METHOD_LIMITS.monthMax && year * PAYMENT_METHOD_LIMITS.monthMax + month < now.year * PAYMENT_METHOD_LIMITS.monthMax + now.month) {
          issue('expirationYear', PAYMENT_METHOD_MESSAGES.cardExpired)
        }

        if (values.cvv === '') issue('cvv', PAYMENT_METHOD_MESSAGES.cvvRequired)
        else if (!DIGITS_PATTERN.test(values.cvv) || values.cvv.length < PAYMENT_METHOD_LIMITS.cvvMin || values.cvv.length > PAYMENT_METHOD_LIMITS.cvvMax) issue('cvv', PAYMENT_METHOD_MESSAGES.cvvInvalid)
        return
      }

      if (values.achHolderType !== ACH_HOLDER_IDS.personal && values.achHolderType !== ACH_HOLDER_IDS.business) issue('achHolderType', PAYMENT_METHOD_MESSAGES.achHolderTypeRequired)
      if (values.routingNumber === '') issue('routingNumber', PAYMENT_METHOD_MESSAGES.routingNumberRequired)
      else if (!DIGITS_PATTERN.test(values.routingNumber) || values.routingNumber.length !== PAYMENT_METHOD_LIMITS.routingNumber) issue('routingNumber', PAYMENT_METHOD_MESSAGES.routingNumberInvalid)
      if (values.accountNumber === '') issue('accountNumber', PAYMENT_METHOD_MESSAGES.accountNumberRequired)
      else if (!DIGITS_PATTERN.test(values.accountNumber) || values.accountNumber.length < PAYMENT_METHOD_LIMITS.accountNumberMin || values.accountNumber.length > PAYMENT_METHOD_LIMITS.accountNumberMax) {
        issue('accountNumber', PAYMENT_METHOD_MESSAGES.accountNumberInvalid)
      }
    })

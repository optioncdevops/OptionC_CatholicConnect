import { z } from 'zod'
import { isoYear } from '@app/utilities/dateFormat'
import { toPositiveInt } from '@app/utilities/valueConvert'

/**
 * The limits of a card or bank account: the Parish API's `StorePaymentLimits` and `StorePayMethodDTOValidator` (MattMoney's own rules, the holder names 32 letters,
 * card number 15 digits for American Express and 16 for the others, CVV 3 or 4 digits, expiry year up to 2099, routing number 9 digits,
 * account number 7 to 17 digits, checking accounts only). The API validator is authoritative.
 */
export const STORE_PAY_LIMITS = Object.freeze({
  holderName: 32,
  cardNumberAmex: 15,
  cardNumber: 16,
  /** The longest text of the card number box: 19 digits with a separator after each group of four. */
  cardNumberText: 23,
  cvvMin: 3,
  cvvMax: 4,
  monthMax: 12,
  expirationYearMax: 2099,
  routingNumber: 9,
  accountNumberMin: 7,
  accountNumberMax: 17,
} as const)

/** Payment Type (as text): 1 Credit Card, 2 eCheck. */
export const STORE_METHOD_TYPE_IDS = Object.freeze({ card: '1', eCheck: '2' } as const)

/** Card Type (as text): 1 American Express, 2 Discover, 3 MasterCard, 4 Visa. */
export const STORE_CARD_TYPE_IDS = Object.freeze({ amex: '1', discover: '2', masterCard: '3', visa: '4' } as const)

/** Account Holder Type (as text): 0 Personal, 1 Business. */
export const STORE_ACH_HOLDER_IDS = Object.freeze({ personal: '0', business: '1' } as const)

/** The texts of the payment form: the API's own texts where it has one, Title Case sentences that name the field. */
export const STORE_PAY_MESSAGES = Object.freeze({
  methodTypeInvalid: 'Select A Valid Payment Method Type.',
  holderFirstNameRequired: 'Holder First Name Is Required.',
  holderLastNameRequired: 'Holder Last Name Is Required.',
  holderNameInvalid: `Enter A Name Of Up To ${String(STORE_PAY_LIMITS.holderName)} Characters With Letters, Spaces, Apostrophes And Hyphens Only. Numbers Are Not Allowed.`,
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
  routingNumberInvalid: `Routing Number Must Be ${String(STORE_PAY_LIMITS.routingNumber)} Digits.`,
  accountNumberRequired: 'Account Number Is Required.',
  accountNumberInvalid: `Account Number Must Be ${String(STORE_PAY_LIMITS.accountNumberMin)} To ${String(STORE_PAY_LIMITS.accountNumberMax)} Digits.`,
} as const)

/** A holder name: letters, spaces, apostrophes and hyphens (the API's `HolderNamePattern`). */
const HOLDER_NAME_PATTERN = /^[\p{L}' -]+$/u

/** Digits only. */
const DIGITS_PATTERN = /^\d+$/

/** A card number as typed (digits, with spaces or dashes between the groups, like 3700-000000-00002) reduced to its digits. */
export const storeCardDigits = (value: string): string => value.replace(/[\s-]/g, '')

/** The length of a card number of the type: 15 for American Express, 16 for the others. */
export const storeCardNumberLength = (cardType: string): number =>
  (cardType === STORE_CARD_TYPE_IDS.amex ? STORE_PAY_LIMITS.cardNumberAmex : STORE_PAY_LIMITS.cardNumber)

/** True when the first digits fit the card type: American Express 34 / 37, Visa 4, MasterCard 51-55 or 2221-2720, Discover 6011, 65 or 644-649. */
export const storeCardNumberMatchesType = (cardType: string, number: string): boolean => {
  const first = (length: number): number => toPositiveInt(number.slice(0, length)) ?? 0
  if (cardType === STORE_CARD_TYPE_IDS.amex) return number.startsWith('34') || number.startsWith('37')
  if (cardType === STORE_CARD_TYPE_IDS.visa) return number.startsWith('4')
  if (cardType === STORE_CARD_TYPE_IDS.masterCard) return (first(2) >= 51 && first(2) <= 55) || (first(4) >= 2221 && first(4) <= 2720)
  if (cardType === STORE_CARD_TYPE_IDS.discover) return number.startsWith('6011') || number.startsWith('65') || (first(3) >= 644 && first(3) <= 649)
  return false
}

/** The card type read from the first digits of the number (the member does not choose it): '1' American Express, '2' Discover, '3' MasterCard, '4' Visa, or '' when the digits fit none. */
export const storeCardTypeOf = (number: string): string => {
  for (const type of Object.values(STORE_CARD_TYPE_IDS)) if (storeCardNumberMatchesType(type, number)) return type
  return ''
}

/** The Luhn check of a card number (digits only). */
export const storePassesLuhn = (number: string): boolean => {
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
export const storeFirstExpiryYear = (today: string): number => yearAndMonth(today).year

/**
 * The schema of the payment form (a preview of the API's `StorePayMethodDTOValidator`, same texts): the holder names for both types; for a card
 * the type, a number of the type's length, prefix and Luhn check, an expiry month and year not before the current month, and the CVV; for an
 * eCheck the holder type, the routing number and the account number. `today` is `yyyy-MM-dd`.
 */
export const storePaySchema = (today: string) =>
  z
    .object({
      methodType: z.string(),
      holderFirstName: z.string(),
      holderLastName: z.string(),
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
        else if (name.length > STORE_PAY_LIMITS.holderName || !HOLDER_NAME_PATTERN.test(name)) issue(path, STORE_PAY_MESSAGES.holderNameInvalid)
      }

      if (values.methodType !== STORE_METHOD_TYPE_IDS.card && values.methodType !== STORE_METHOD_TYPE_IDS.eCheck) {
        issue('methodType', STORE_PAY_MESSAGES.methodTypeInvalid)
        return
      }
      holderName('holderFirstName', values.holderFirstName, STORE_PAY_MESSAGES.holderFirstNameRequired)
      holderName('holderLastName', values.holderLastName, STORE_PAY_MESSAGES.holderLastNameRequired)

      if (values.methodType === STORE_METHOD_TYPE_IDS.card) {
        if (values.cardNumber === '') issue('cardNumber', STORE_PAY_MESSAGES.cardNumberRequired)
        else if (!DIGITS_PATTERN.test(storeCardDigits(values.cardNumber)) || storeCardDigits(values.cardNumber).length !== storeCardNumberLength(storeCardTypeOf(storeCardDigits(values.cardNumber)))) issue('cardNumber', STORE_PAY_MESSAGES.cardNumberInvalid)
        else if (storeCardTypeOf(storeCardDigits(values.cardNumber)) === '') issue('cardNumber', STORE_PAY_MESSAGES.cardNumberTypeMismatch)
        else if (!storePassesLuhn(storeCardDigits(values.cardNumber))) issue('cardNumber', STORE_PAY_MESSAGES.cardNumberInvalid)

        const month = toPositiveInt(values.expirationMonth)
        const year = toPositiveInt(values.expirationYear)
        const now = yearAndMonth(today)
        if (values.expirationMonth === '') issue('expirationMonth', STORE_PAY_MESSAGES.expiryMonthRequired)
        else if (month === undefined || month > STORE_PAY_LIMITS.monthMax) issue('expirationMonth', STORE_PAY_MESSAGES.expiryInvalid)
        if (values.expirationYear === '') issue('expirationYear', STORE_PAY_MESSAGES.expiryYearRequired)
        else if (year === undefined || year > STORE_PAY_LIMITS.expirationYearMax) issue('expirationYear', STORE_PAY_MESSAGES.expiryInvalid)
        else if (month !== undefined && month <= STORE_PAY_LIMITS.monthMax && year * STORE_PAY_LIMITS.monthMax + month < now.year * STORE_PAY_LIMITS.monthMax + now.month) {
          issue('expirationYear', STORE_PAY_MESSAGES.cardExpired)
        }

        if (values.cvv === '') issue('cvv', STORE_PAY_MESSAGES.cvvRequired)
        else if (!DIGITS_PATTERN.test(values.cvv) || values.cvv.length < STORE_PAY_LIMITS.cvvMin || values.cvv.length > STORE_PAY_LIMITS.cvvMax) issue('cvv', STORE_PAY_MESSAGES.cvvInvalid)
        return
      }

      if (values.achHolderType !== STORE_ACH_HOLDER_IDS.personal && values.achHolderType !== STORE_ACH_HOLDER_IDS.business) issue('achHolderType', STORE_PAY_MESSAGES.achHolderTypeRequired)
      if (values.routingNumber === '') issue('routingNumber', STORE_PAY_MESSAGES.routingNumberRequired)
      else if (!DIGITS_PATTERN.test(values.routingNumber) || values.routingNumber.length !== STORE_PAY_LIMITS.routingNumber) issue('routingNumber', STORE_PAY_MESSAGES.routingNumberInvalid)
      if (values.accountNumber === '') issue('accountNumber', STORE_PAY_MESSAGES.accountNumberRequired)
      else if (!DIGITS_PATTERN.test(values.accountNumber) || values.accountNumber.length < STORE_PAY_LIMITS.accountNumberMin || values.accountNumber.length > STORE_PAY_LIMITS.accountNumberMax) {
        issue('accountNumber', STORE_PAY_MESSAGES.accountNumberInvalid)
      }
    })

import type { WishlistEntry } from '../types/Wishlist.types'

/**
 * The limits of My Wishlist: the API's `WishlistPayLineDTOValidator` (`GivingLimits`: amount 1.00 to 999,999.99 with two decimals;
 * `WishlistLimits`: at most 50 rows paid at once). The amount field takes 10 characters (legacy maxlength). The API validator is authoritative.
 */
export const WISHLIST_FIELD_LIMITS = Object.freeze({
  amountMin: 1,
  amountMax: 999_999.99,
  amountLength: 10,
  payRowsMax: 50,
} as const)

/** Donate As (as text): 1 Individual, 2 Group. */
export const DONATE_AS_IDS = Object.freeze({ individual: '1', group: '2' } as const)

/** The texts of My Wishlist: the API's own texts, Title Case sentences that name the field. */
export const WISHLIST_MESSAGES = Object.freeze({
  amountRange: 'Amount Must Be Between 1.00 And 999,999.99.',
  amountDecimals: 'Amount Can Have At Most Two Decimals.',
  groupRequired: 'Group Is Required.',
  payRowsRange: `Select Between 1 And ${String(WISHLIST_FIELD_LIMITS.payRowsMax)} Events To Pay.`,
  /** Legacy confirmation of Remove ("Are you sure to remove the event?"). */
  removeQuestion: 'Are you sure to remove this Event from your wishlist?',
  /** The API's text when the event's organisation cannot take payments (the note above the grid, as the legacy note). */
  paymentNotAvailable: 'Online Payment Is Not Available For This Organization.',
  /** Legacy Donate As Group without groups. */
  noGroups: 'You Do Not Have Any Groups.',
} as const)

/** True when the amount has at most two decimals. */
const hasTwoDecimalsAtMost = (value: number): boolean => Math.abs(value * 100 - Math.round(value * 100)) < 1e-6

/**
 * The problem of a row the donor typed an amount on (a preview of the API rules with the same texts), or `undefined`. `amount` is the typed
 * amount as a number (`undefined` when it is not one).
 */
export const wishlistEntryError = (entry: WishlistEntry, amount: number | undefined): string | undefined => {
  if (amount === undefined || amount < WISHLIST_FIELD_LIMITS.amountMin || amount > WISHLIST_FIELD_LIMITS.amountMax) return `${entry.eventName}: ${WISHLIST_MESSAGES.amountRange}`
  if (!hasTwoDecimalsAtMost(amount)) return `${entry.eventName}: ${WISHLIST_MESSAGES.amountDecimals}`
  if (entry.donorTypeId === DONATE_AS_IDS.group && entry.groupId === '') return `${entry.eventName}: ${WISHLIST_MESSAGES.groupRequired}`
  return undefined
}

/** True when the number of rows to pay is allowed (1 to 50). */
export const isPayRowCountValid = (count: number): boolean => count >= 1 && count <= WISHLIST_FIELD_LIMITS.payRowsMax

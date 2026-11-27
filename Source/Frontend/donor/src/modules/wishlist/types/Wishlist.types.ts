import type { PagedResult, PageQuery } from '@app/api/unwrapEnvelope'

//#region API rows

/** One row of My Wishlist (`Wishlist/GetList`): the event, its organisation, Goal and Raised, and whether it can be paid now. */
export interface WishlistItem {
  wishlistId: number
  eventId: number
  eventName: string
  description: string
  organizationId: number
  organizationName: string
  goalAmount: number
  raisedAmount: number
  canPay: boolean
}

/** One of the caller's joined groups (Donate As Group). */
export interface WishlistGroup {
  groupId: number
  groupName: string
  isFamilyGroup: boolean
}

/** A page of My Wishlist with the caller's joined groups. */
export interface WishlistPage extends PagedResult<WishlistItem> {
  groups: WishlistGroup[]
}

/** The query of `Wishlist/GetList`: paging, search (event or organisation name), sort `added` / `event` / `organization`. */
export type WishlistQuery = PageQuery

/** The answer of `Wishlist/GetCount`. */
export interface WishlistCount {
  wishlistCount: number
}

/** The answer of `Wishlist/Add` and `Wishlist/Remove`. */
export interface WishlistSaved {
  outcome: number
  wishlistId: number
  eventId: number
}

//#endregion

//#region Pay

/** One row of the body of `Wishlist/Pay`: the event, the amount, Donate As and the group. */
export interface WishlistPayLine {
  eventId: number
  amount: number
  donorTypeId: 1 | 2
  groupId: number | null
}

/** The body of `Wishlist/Pay`. */
export interface WishlistPayInput {
  lines: WishlistPayLine[]
}

/** One row of the Payment Statement Summary (the API's answer of Pay). */
export interface WishlistPaymentRow {
  eventId: number
  eventName: string
  organizationName: string
  amount: number
  donationId: number
  paymentStatusId: number
  providerReference: string | null
  paymentDetails: string
}

/** The answer of `Wishlist/Pay`: one summary row per row paid and the total. */
export interface WishlistPayResult {
  rows: WishlistPaymentRow[]
  totalAmount: number
}

/** What the Payment Statement Summary dialog shows: the API's message and its summary. */
export interface WishlistPaymentOutcome {
  message: string
  result: WishlistPayResult
}

//#endregion

//#region Page values

/** The values the donor types on one row (kept by event across the pages of the grid). */
export interface WishlistEntry {
  eventId: number
  eventName: string
  /** The amount as typed (empty = not paid). */
  amount: string
  donorTypeId: string
  groupId: string
}

/** A row of the wishlist table: the item with what the donor typed for it, so the columns stay the same while he types (a new column set would re-create the inputs and lose the focus). */
export interface WishlistRow extends WishlistItem {
  entry: WishlistEntry
}

//#endregion

//#region Payment account

/** The answer of `PaymentAccount/StartSetup`: the MattMoney page to open (full page), or `null` when none is needed. */
export interface PaymentAccountSetup {
  redirectUrl: string | null
}

//#endregion

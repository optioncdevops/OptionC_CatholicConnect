import type { PageQuery } from '@app/api/unwrapEnvelope'
import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/form'
import { ApiError } from '@app/config/httpClient'
import { formatMoney } from '@app/utilities/money'
import { idToText, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { WishlistEntry, WishlistGroup, WishlistItem, WishlistPayInput, WishlistPayResult } from '../types/Wishlist.types'
import { DONATE_AS_IDS } from '../validators/Wishlist.validator'

/** The path of My Wishlist (the Donor menu path 311, seeded by the database). */
export const WISHLIST_PATHS = Object.freeze({ list: '/wishlist', eventDetails: '/event-details' } as const)

/** Donate As (legacy Individual / Group). */
export const DONATE_AS_OPTIONS: readonly Option[] = Object.freeze([
  { value: DONATE_AS_IDS.individual, label: 'Individual' },
  { value: DONATE_AS_IDS.group, label: 'Group' },
])

/** The joined groups under "Family Groups" and "Friends Groups" (legacy optgroups), each in the API's order. */
export const groupOptions = (groups: readonly WishlistGroup[]): Option[] => [
  ...groups.filter((group) => group.isFamilyGroup).map((group) => ({ value: idToText(group.groupId), label: group.groupName, group: 'Family Groups' })),
  ...groups.filter((group) => !group.isFamilyGroup).map((group) => ({ value: idToText(group.groupId), label: group.groupName, group: 'Friends Groups' })),
]

/** The paging, sort and search of the grid as the API takes them (page numbers from 1; no search when blank). */
export const toPageQuery = (state: TableState): PageQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: state.search || undefined,
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** "Name (Id)", as the legacy grid shows an organisation. */
export const organizationLabel = (row: WishlistItem): string => `${row.organizationName || '-'} (${idToText(row.organizationId)})`

/** "Goal: $x - Raised: $y" under the description (legacy). */
export const goalRaisedLabel = (row: WishlistItem): string => `Goal: ${formatMoney(row.goalAmount)} - Raised: ${formatMoney(row.raisedAmount)}`

/** The values of a row the donor has not touched yet: no amount, Individual. */
export const emptyEntry = (row: WishlistItem): WishlistEntry => ({ eventId: row.eventId, eventName: row.eventName, amount: '', donorTypeId: DONATE_AS_IDS.individual, groupId: '' })

/** The amount typed on a row, as a number (`undefined` when blank or not a number). */
export const entryAmount = (entry: WishlistEntry): number | undefined => toNumberOrUndefined(entry.amount)

/** The rows the donor typed an amount above 0 on (the rows to pay). */
export const entriesToPay = (entries: Readonly<Record<number, WishlistEntry>>): WishlistEntry[] =>
  Object.values(entries).filter((entry) => (entryAmount(entry) ?? 0) > 0)

/** The total of the amounts typed (legacy total under the grid). */
export const entriesTotal = (entries: Readonly<Record<number, WishlistEntry>>): number =>
  entriesToPay(entries).reduce((sum, entry) => sum + (entryAmount(entry) ?? 0), 0)

/** The body of `Wishlist/Pay`: one line per row to pay, the group only for Donate As Group. */
export const toPayInput = (entries: readonly WishlistEntry[]): WishlistPayInput => ({
  lines: entries.map((entry) => {
    const isGroup = entry.donorTypeId === DONATE_AS_IDS.group
    return { eventId: entry.eventId, amount: entryAmount(entry) ?? 0, donorTypeId: isGroup ? 2 : 1, groupId: isGroup ? toPositiveInt(entry.groupId) ?? null : null }
  }),
})

/** The labels of the payment statuses (`Donor.PaymentStatus`; 7 is "Pending"). */
const PAYMENT_STATUS_LABELS: Readonly<Record<number, string>> = Object.freeze({
  0: 'New', 1: 'Processing', 2: 'Rejected', 3: 'Funded', 4: 'Cancelled', 5: 'Reversal', 6: 'Disputed', 7: 'Pending',
})

/** The label of a payment status code, or `-`. */
export const paymentStatusLabel = (statusId: number): string => PAYMENT_STATUS_LABELS[statusId] ?? '-'

/** The summary carried by a refused payment (every row rejected answers 422 with the summary), or `undefined`. */
export const payResultFromError = (error: unknown): WishlistPayResult | undefined => {
  if (!(error instanceof ApiError) || typeof error.body !== 'object' || error.body === null || !('resultData' in error.body)) return undefined
  const data = error.body.resultData
  return typeof data === 'object' && data !== null && 'rows' in data && Array.isArray(data.rows) ? (data as WishlistPayResult) : undefined
}

/** Opens the MattMoney page in this tab (a full-page redirect, contract 2: the page returns to `/payment-return`). */
export const openPaymentPage = (url: string): void => { window.location.assign(url) }

/** The organisation the account set-up opens with: the first row that can take payments, else the signed-in organisation. */
export const accountSetupOrganization = (items: readonly WishlistItem[], sessionOrganizationId: number | undefined): number | undefined =>
  items.find((item) => item.canPay)?.organizationId ?? sessionOrganizationId

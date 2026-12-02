import type { PageQuery } from '@app/api/unwrapEnvelope'
import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/formControls'
import type { BadgeTone } from '@app/components/ui'
import { ApiError } from '@app/config/httpClient'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  Cheque, DonationEventOption, DonationFilterValues, DonationListFilter, DonationRow, DonorDonationsRouteState, DonorTypeId, InHandCategory, InHandDonation, InHandDonor,
  InHandEvent, InHandEventItem, InHandFormValues, InHandGroup, InHandInput, InHandLineFormValues, OnlineDonation, OnlineHistoryQuery,
} from '../types/Donation.types'
import { DONATION_TYPE_IDS, DONOR_TYPE_IDS, isGivenLine } from '../validators/Donation.validator'

/** The paths of the donation screens: the list (menu 206), the in-hand form (menu 207) and the single donor view (the donor id in `location.state`). */
export const DONATION_PATHS = Object.freeze({
  list: '/donations',
  inHand: '/in-hand',
  donor: '/donations/donor',
} as const)

/** The label shown for an organisation donation (no event). */
export const ORGANIZATION_LABEL = 'Organization'

/** The value of the "Organization" entry of the Events/Organization filter (`eventId` 0 = organisation donations only). */
const ORGANIZATION_EVENT_VALUE = '0'

//#region Options

/** The event statuses (1 Planning, 2 Active, 3 Completed, 4 Suspended), the shown status of the event. */
export const EVENT_STATUS_OPTIONS: readonly Option[] = Object.freeze([
  { value: '1', label: 'Planning' },
  { value: '2', label: 'Active' },
  { value: '3', label: 'Completed' },
  { value: '4', label: 'Suspended' },
])

export const DONOR_TYPE_OPTIONS: readonly Option[] = Object.freeze([
  { value: DONOR_TYPE_IDS.individual, label: 'Individual' },
  { value: DONOR_TYPE_IDS.group, label: 'Group' },
])

export const DONATION_FROM_OPTIONS: readonly Option[] = Object.freeze([
  { value: 'existing', label: 'Existing Donor' },
  { value: 'new', label: 'New Donor' },
])

export const DONATION_TYPE_OPTIONS: readonly Option[] = Object.freeze([
  { value: DONATION_TYPE_IDS.cash, label: 'Cash' },
  { value: DONATION_TYPE_IDS.gift, label: 'Gift' },
  { value: DONATION_TYPE_IDS.check, label: 'Check' },
])

/** The Donation For options; "Event" only when the organisation has a fund-raising event (legacy). */
export const donationForOptions = (hasEvents: boolean): Option[] => [
  ...(hasEvents ? [{ value: 'event', label: 'Event' }] : []),
  { value: 'organization', label: ORGANIZATION_LABEL },
]

export const donorOptions = (donors: readonly InHandDonor[]): Option[] => donors.map((donor) => ({ value: idToText(donor.userId), label: donor.name || donor.email }))

/** The groups under "Family Groups" and "Friends Groups" (legacy optgroups), each in the API's order. */
export const groupOptions = (groups: readonly InHandGroup[]): Option[] => [
  ...groups.filter((group) => group.isFamilyGroup).map((group) => ({ value: idToText(group.groupId), label: group.groupName, group: 'Family Groups' })),
  ...groups.filter((group) => !group.isFamilyGroup).map((group) => ({ value: idToText(group.groupId), label: group.groupName, group: 'Friends Groups' })),
]

export const eventOptions = (events: readonly (InHandEvent | DonationEventOption)[]): Option[] => events.map((event) => ({ value: idToText(event.eventId), label: event.eventName }))

export const categoryOptions = (categories: readonly InHandCategory[]): Option[] => categories.map((category) => ({ value: idToText(category.categoryId), label: category.categoryName }))

/** The Events/Organization filter: "Organization" (organisation donations only) and then the events; the placeholder is "All Events/Organization". */
export const eventFilterOptions = (events: readonly DonationEventOption[]): Option[] => [{ value: ORGANIZATION_EVENT_VALUE, label: ORGANIZATION_LABEL }, ...eventOptions(events)]

//#endregion

//#region Lists

/** The paged query of a server-bound table (rule F-14). */
export const toPageQuery = (state: TableState): PageQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: state.search || undefined,
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The filters a list opens with: every status, individual donors, everyone, every event, the dates of `today` (legacy defaults). */
export const defaultFilterValues = (today: string): DonationFilterValues => ({
  eventStatusId: '', donorTypeId: DONOR_TYPE_IDS.individual, donorId: '', groupId: '', eventId: '', dateFrom: today, dateTo: today,
})

export const toDonorTypeId = (text: string): DonorTypeId => (text === DONOR_TYPE_IDS.group ? 2 : 1)

/** The filters of the list as the API's query (`''` = All; the event `'0'` = organisation donations only). */
export const toListFilter = (values: DonationFilterValues): DonationListFilter => {
  const donorTypeId = toDonorTypeId(values.donorTypeId)
  return {
    donorTypeId,
    donatedBy: toPositiveInt(donorTypeId === 2 ? values.groupId : values.donorId),
    eventId: values.eventId === ORGANIZATION_EVENT_VALUE ? 0 : toPositiveInt(values.eventId),
    eventStatusId: toPositiveInt(values.eventStatusId),
    dateFrom: emptyToUndefined(values.dateFrom),
    dateTo: emptyToUndefined(values.dateTo),
  }
}

/** The Donation History query of an Online Cash row: its donor (and group for the Group type), its event (0 for the organisation) and the list's dates. */
export const toHistoryQuery = (row: OnlineDonation, filter: DonationListFilter): OnlineHistoryQuery => ({
  donorTypeId: filter.donorTypeId,
  donorId: row.donorId,
  groupId: filter.donorTypeId === 2 ? row.groupId ?? undefined : undefined,
  eventId: row.isOrgDonation ? 0 : row.eventId,
  dateFrom: filter.dateFrom,
  dateTo: filter.dateTo,
})

/** The event of an Online Cash row: "Organization" for an organisation donation. */
export const onlineEventName = (row: OnlineDonation): string => (row.isOrgDonation ? ORGANIZATION_LABEL : row.eventName || '-')

/** The event of an in-hand row or a cheque, or its category for an organisation donation. */
export const eventOrCategory = (row: Pick<InHandDonation | Cheque, 'isOrgDonation' | 'eventName' | 'categoryName'>): string =>
  (row.isOrgDonation ? row.categoryName : row.eventName) || '-'

export const yesNo = (value: boolean): string => (value ? 'Yes' : 'No')

/** A text cell: `-` when empty. */
export const orDash = (value: string | number | null | undefined): string => (value === null || value === undefined || value === '' ? '-' : String(value))

/** The stable row key of an Online Cash row (a donor, group and event sum). */
export const onlineRowKey = (row: OnlineDonation): string => `${idToText(row.groupId)}-${String(row.donorId)}-${String(row.eventId)}-${row.isOrgDonation ? 'O' : 'E'}`

/** The stable row key of an in-hand row (a donation and its line). */
export const inHandRowKey = (row: InHandDonation): string => `${String(row.inHandId)}-${idToText(row.lineId)}`

/** The stable row key of a donation of the single donor view (its source, record and line). */
export const donationRowKey = (row: DonationRow): string => `${String(row.sourceId)}-${String(row.recordId)}-${idToText(row.lineId)}`

/** The cheque statuses (0 Submitted, 1 Approved, 2 Rejected): the label and badge tone. */
const CHEQUE_STATUSES: readonly { id: number; label: string; tone: BadgeTone }[] = Object.freeze([
  { id: 0, label: 'Submitted', tone: 'warning' },
  { id: 1, label: 'Approved', tone: 'success' },
  { id: 2, label: 'Rejected', tone: 'danger' },
])

export const chequeStatusLabel = (statusId: number): string => CHEQUE_STATUSES.find((status) => status.id === statusId)?.label ?? '-'
export const chequeStatusTone = (statusId: number): BadgeTone => CHEQUE_STATUSES.find((status) => status.id === statusId)?.tone ?? 'neutral'

/** Only a Submitted cheque can be approved or rejected (the API refuses any other). */
export const canChangeCheque = (cheque: Cheque): boolean => cheque.statusId === 0

/** The donor the single donor view was opened for, from `location.state`; `undefined` when the state is missing or holds no id. */
export const donorIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('donorId' in state)) return undefined
  const { donorId } = state as DonorDonationsRouteState
  return typeof donorId === 'number' && donorId > 0 ? donorId : undefined
}

//#endregion

//#region In hand

/** A new in-hand form: an existing individual donor, for an event (the organisation when it has no event), cash. */
export const emptyInHand = (hasEvents: boolean): InHandFormValues => ({
  donationFrom: 'existing', donorTypeId: DONOR_TYPE_IDS.individual, donorId: '', groupId: '', memberId: '', firstName: '', lastName: '', email: '', phoneNumber: '',
  donationFor: hasEvents ? 'event' : 'organization', eventId: '', categoryId: '', donationTypeId: DONATION_TYPE_IDS.cash, amount: undefined, chequeNumber: '',
  accountNumber: '', chequeDate: '', giftType: '', giftQuantity: undefined, lines: [], description: '',
})

/** The In Kind Gifts rows of an event's offered items, nothing typed yet. */
export const toLineFormValues = (items: readonly InHandEventItem[]): InHandLineFormValues[] =>
  items.map((item) => ({ itemId: item.itemId, itemName: item.itemName, requiredQuantity: item.requiredQuantity, quantity: undefined, estimatedAmount: undefined }))

/** True when the gift of this form is given per offered item of the event. */
export const isInKindGift = (values: Pick<InHandFormValues, 'donationTypeId' | 'donationFor' | 'lines'>): boolean =>
  values.donationTypeId === DONATION_TYPE_IDS.gift && values.donationFor === 'event' && values.lines.length > 0

/**
 * The body of `InHand/Create` from the form: only the fields of the chosen path are filled (an existing donor's ids or a new donor's details;
 * the event or the category; the amount, the check details, the gift type and quantity, or the in-kind lines that were given a quantity, by item id).
 */
export const toInHandInput = (values: InHandFormValues): InHandInput => {
  const isNewDonor = values.donationFrom === 'new'
  const donorTypeId = isNewDonor ? 1 : toDonorTypeId(values.donorTypeId)
  const isOrgDonation = values.donationFor === 'organization'
  const isCheck = values.donationTypeId === DONATION_TYPE_IDS.check
  const isGift = values.donationTypeId === DONATION_TYPE_IDS.gift
  const inKind = isInKindGift(values)
  return {
    isNewDonor,
    donorTypeId,
    donorId: isNewDonor ? null : toPositiveInt(donorTypeId === 2 ? values.memberId : values.donorId) ?? null,
    groupId: !isNewDonor && donorTypeId === 2 ? toPositiveInt(values.groupId) ?? null : null,
    firstName: isNewDonor ? values.firstName.trim() : '',
    lastName: isNewDonor ? values.lastName.trim() : '',
    email: isNewDonor ? values.email.trim() : '',
    phoneNumber: isNewDonor ? values.phoneNumber : '',
    isOrgDonation,
    eventId: isOrgDonation ? null : toPositiveInt(values.eventId) ?? null,
    categoryId: isOrgDonation ? toPositiveInt(values.categoryId) ?? null : null,
    donationTypeId: toPositiveInt(values.donationTypeId) ?? 0,
    amount: inKind ? 0 : values.amount ?? 0,
    chequeNumber: isCheck ? values.chequeNumber.trim() : '',
    accountNumber: isCheck ? values.accountNumber.trim() : '',
    chequeDate: isCheck ? emptyToUndefined(values.chequeDate) ?? null : null,
    giftType: isGift && !inKind ? values.giftType.trim() : '',
    giftQuantity: isGift && !inKind ? values.giftQuantity ?? null : null,
    lines: inKind
      ? values.lines.filter(isGivenLine).map((line) => ({ itemId: line.itemId, quantity: line.quantity ?? 0, estimatedAmount: line.estimatedAmount ?? 0 }))
      : [],
    description: values.description.trim(),
  }
}

//#endregion

/** The labels of the payment statuses (`Donor.PaymentStatus`; 7 is "Pending"). */
const PAYMENT_STATUS_LABELS: Readonly<Record<number, string>> = Object.freeze({
  0: 'New', 1: 'Processing', 2: 'Rejected', 3: 'Funded', 4: 'Cancelled', 5: 'Reversal', 6: 'Disputed', 7: 'Pending',
})

/** The label of a payment status code, or `-`. */
export const paymentStatusLabel = (statusId: number): string => PAYMENT_STATUS_LABELS[statusId] ?? '-'

/** The label of a payment method type: 1 Credit Card, 2 eCheck. */
export const methodTypeLabel = (methodType: number): string => (methodType === 2 ? 'eCheck' : methodType === 1 ? 'Credit Card' : '-')

/** MattMoney's message carried by a refused void or refund (`resultData.providerMessage` of a 422), or `undefined`. */
export const providerMessageFromError = (error: unknown): string | undefined => {
  if (!(error instanceof ApiError) || typeof error.body !== 'object' || error.body === null || !('resultData' in error.body)) return undefined
  const data = error.body.resultData
  return typeof data === 'object' && data !== null && 'providerMessage' in data && typeof data.providerMessage === 'string' && data.providerMessage !== '' ? data.providerMessage : undefined
}

import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'

//#region Lists

/** The donor types of a pledge (1 Individual, 2 Group). */
export type DonorTypeId = 1 | 2

/** The kind of a pledge row: 1 an item pledge (`commitmentId` set), 2 a money pledge (`donationId` set, gift "Cash", an amount). */
export type PledgeKindId = 1 | 2

/** The filters of the Pledges tab (`Pledge/GetList`): the event (empty = all) and the donor type (the legacy list showed one type). */
export interface PledgeListFilter {
  eventId?: number
  donorTypeId: DonorTypeId
}

/** The query of the Pledges tab; `sortBy` `event` (default) / `donor` / `date`; `search` is ignored. */
export type PledgeListQuery = PageQuery & PledgeListFilter

/** A row of the Pledges tab: an open item pledge or a money pledge of the organisation's events; `donorName` "Last, First". */
export interface Pledge {
  kindId: PledgeKindId
  commitmentId: number
  donationId: number
  eventId: number
  eventName: string
  donorTypeId: DonorTypeId
  donorId: number
  donorName: string
  groupId: number | null
  groupName: string | null
  itemId: number | null
  giftName: string
  committedQuantity: number | null
  committedOn: string | null
  amount: number | null
}

/** The query of the Pledge Status tab (`Pledge/GetStatus`): the event (empty = all); sorted by event and item name. */
export type PledgeStatusQuery = PageQuery & { eventId?: number }

/** One item of the organisation's events with at least one pledge or receipt; `yetToReceive` never below 0. */
export interface PledgeStatus {
  eventId: number
  eventName: string
  itemId: number
  itemName: string
  requiredQuantity: number
  committedQuantity: number
  receivedQuantity: number
  yetToReceive: number
}

export type PledgePage = PagedResult<Pledge>
export type PledgeStatusPage = PagedResult<PledgeStatus>

/** An event of the filter (`Event/GetPicker?includeDeleted=true`). */
export interface PledgeEventOption {
  eventId: number
  eventName: string
}

//#endregion

//#region Confirmation

/** The pledge the Confirm Donation page was opened for (`location.state`). */
export interface PledgeConfirmRouteState {
  donorId: number
  eventId: number
  donorTypeId: DonorTypeId
}

/** The donor block of Confirm Donation; no state or country when none is stored. */
export interface PledgeDonor {
  userId: number
  firstName: string
  lastName: string
  email: string
  phoneNumber: string | null
  physicalAddress1: string | null
  physicalAddress2: string | null
  physicalCity: string | null
  physicalStateName: string | null
  physicalZipCode: string | null
  physicalCountryName: string | null
  hasPhoto: boolean
  groupName: string | null
}

/** The event block of Confirm Donation; `organizationName` "{name} ({id})", times `HH:mm:ss`. */
export interface PledgeEvent {
  eventId: number
  eventName: string
  organizationName: string
  startDate: string
  startTime: string | null
  endDate: string
  endTime: string | null
  location: string | null
  statusId: number
}

/** An open pledge of the donor on the event. */
export interface PledgeToConfirm {
  commitmentId: number
  itemId: number
  itemName: string
  requiredQuantity: number
  committedQuantity: number
  committedOn: string | null
  groupId: number | null
  groupName: string | null
}

/** An Admin of the organisation who can be named as the receiver. */
export interface PledgeReceiver {
  userId: number
  name: string
}

/** `Pledge/GetConfirmation`: the donor, the event, its images, the donor's open pledges of the type and the receivers. */
export interface PledgeConfirmation {
  donor: PledgeDonor
  event: PledgeEvent
  imageIds: number[]
  pledges: PledgeToConfirm[]
  receivers: PledgeReceiver[]
}

/** One line of `Pledge/Confirm`: a receipt of the pledge. */
export interface PledgeConfirmLineInput {
  commitmentId: number
  quantity: number
  estimatedAmount: number
  receivedBy: number
}

/** The body of `Pledge/Confirm`: only the pledges given a received quantity. */
export interface PledgeConfirmInput {
  eventId: number
  lines: PledgeConfirmLineInput[]
}

/** The answer of `Pledge/Confirm`. */
export interface PledgeConfirmed {
  outcome: number
  eventId: number
  receiptCount: number
  closedCount: number
}

/** A row of the Confirm Donation grid: a pledge with what the Admin types (the receiver as select text). */
export interface PledgeConfirmLineFormValues {
  commitmentId: number
  itemName: string
  requiredQuantity: number
  committedQuantity: number
  committedOn: string | null
  quantity: number | undefined
  estimatedAmount: number | undefined
  receivedBy: string
}

export interface PledgeConfirmFormValues {
  lines: PledgeConfirmLineFormValues[]
}

//#endregion

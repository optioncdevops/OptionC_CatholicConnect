import type { PageQuery, PagedResult } from '@app/api/unwrapEnvelope'

//#region My Commitments

/** The kind of a pledge row: 1 an item pledge (`commitmentId` set), 2 a money pledge (`donationId` set, gift "Cash", an amount). */
export type CommitmentKindId = 1 | 2

/** The donor types of a pledge (1 Individual, 2 Group). */
export type DonorTypeId = 1 | 2

/** The query of My Commitments (`Commitment/GetMine`): the paged query; `sortBy` `date` (default, newest first) / `event`; `search` is ignored. */
export type CommitmentListQuery = PageQuery

/** A row of My Commitments: an open item pledge of the caller (any organisation) or a money pledge (One Time (Schedule), not paid). */
export interface Commitment {
  kindId: CommitmentKindId
  commitmentId: number
  donationId: number
  eventId: number
  eventName: string
  organizationName: string
  donorTypeId: DonorTypeId
  groupId: number | null
  groupName: string | null
  itemId: number | null
  giftName: string
  committedQuantity: number | null
  committedOn: string | null
  amount: number | null
}

export type CommitmentPage = PagedResult<Commitment>

/** The pledge to delete: exactly one of the two ids (`Commitment/DeleteMine`). */
export type CommitmentDeleteTarget = { commitmentId: number } | { donationId: number }

//#endregion

//#region Pledge form

/** A fund-raising event of the caller's organisations (`Commitment/GetEventPicker`), newest start first. */
export interface CommitmentEventOption {
  eventId: number
  eventName: string
  organizationId: number
  organizationName: string
  startDate: string
  endDate: string
  statusId: number
}

/** The event block of the pledge form. */
export interface PledgeFormEvent {
  eventId: number
  eventName: string
  organizationId: number
  organizationName: string
  startDate: string
  endDate: string
  location: string | null
  statusId: number
}

/** An offered item of the event with its receipts and the caller's open pledge of it (the pledge fields null when there is none). */
export interface PledgeFormItem {
  itemId: number
  itemName: string
  requiredQuantity: number
  purpose: string | null
  dateFrom: string | null
  dateTo: string | null
  raisedQuantity: number
  donatedQuantity: number
  commitmentId: number | null
  committedQuantity: number | null
  committedOn: string | null
  donorTypeId: DonorTypeId | null
  groupId: number | null
}

/** A group the caller joined. */
export interface PledgeFormGroup {
  groupId: number
  groupName: string
  isFamilyGroup: boolean
}

/** `Commitment/GetPledgeForm?eventId=`: the event, its offered items and the caller's joined groups. */
export interface PledgeForm {
  event: PledgeFormEvent
  items: PledgeFormItem[]
  groups: PledgeFormGroup[]
}

/** One line of `Commitment/SavePledges`: quantity 0 removes the caller's open pledge of the item; `committedOn` `yyyy-MM-dd`, null when 0. */
export interface PledgeLineInput {
  itemId: number
  quantity: number
  committedOn: string | null
}

/** The body of `Commitment/SavePledges` (the donor is the caller). */
export interface PledgeInput {
  eventId: number
  donorTypeId: DonorTypeId
  groupId: number | null
  lines: PledgeLineInput[]
}

/** The answer of `Commitment/SavePledges`. */
export interface PledgeSaved {
  outcome: number
  eventId: number
  savedCount: number
  removedCount: number
}

/** A row of the pledge form: an offered item with what the caller types (quantity empty = 0; date `yyyy-MM-dd`). */
export interface PledgeLineFormValues {
  itemId: number
  itemName: string
  requiredQuantity: number
  raisedQuantity: number
  donatedQuantity: number
  quantity: number | undefined
  committedOn: string
}

/** The values of the pledge form: the donor type `'1'` / `'2'`, the group id as select text. */
export interface PledgeFormValues {
  donorTypeId: string
  groupId: string
  lines: PledgeLineFormValues[]
}

/** The `location.state` of the pledge page when opened from the Edit of a My Commitments row. */
export interface PledgeRouteState {
  eventId: number
}

//#endregion

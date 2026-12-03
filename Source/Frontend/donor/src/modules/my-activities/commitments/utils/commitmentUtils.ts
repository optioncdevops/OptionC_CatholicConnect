import type { PageQuery } from '@app/api/unwrapEnvelope'
import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/formControls'
import { isoDatePart } from '@app/utilities/dateFormat'
import { idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  Commitment, CommitmentDeleteTarget, CommitmentEventOption, PledgeForm, PledgeFormGroup, PledgeFormValues, PledgeInput, PledgeRouteState,
} from '../types/Commitment.types'
import { DONOR_TYPE_IDS, isPledgedLine } from '../validators/Commitment.validator'

/**
 * The paths of the commitment screens: My Commitments (menu 312), the pledge page (the event id in `location.state` when editing) and Make
 * Donation, where a money pledge is edited (`{ donationId }` in `location.state`).
 */
export const COMMITMENT_PATHS = Object.freeze({
  list: '/my-commitments',
  pledge: '/my-commitments/pledge',
  donation: '/donation',
} as const)

/** The kinds of a pledge row: an item pledge and a money pledge. */
export const COMMITMENT_KIND_IDS = Object.freeze({ item: 1, money: 2 } as const)

/** The Committed As options (legacy "Committed As Individual / Group"). */
export const DONOR_TYPE_OPTIONS: readonly Option[] = Object.freeze([
  { value: DONOR_TYPE_IDS.individual, label: 'Individual' },
  { value: DONOR_TYPE_IDS.group, label: 'Group' },
])

/** The paged query of a server-bound table (rule F-14). */
export const toPageQuery = (state: TableState): PageQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: state.search || undefined,
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** A text cell: `-` when empty. */
export const orDash = (value: string | number | null | undefined): string => (value === null || value === undefined || value === '' ? '-' : String(value))

/** The stable row key of a My Commitments row (its kind and its pledge or donation id). */
export const commitmentRowKey = (row: Commitment): string =>
  `${String(row.kindId)}-${String(row.kindId === COMMITMENT_KIND_IDS.item ? row.commitmentId : row.donationId)}`

export const isItemPledge = (row: Commitment): boolean => row.kindId === COMMITMENT_KIND_IDS.item

/** The id to delete a row by: the commitment of an item pledge, the donation of a money pledge. */
export const toDeleteTarget = (row: Commitment): CommitmentDeleteTarget =>
  (isItemPledge(row) ? { commitmentId: row.commitmentId } : { donationId: row.donationId })

/** The event picker: "Event Name - Organization Name", newest start first (the API's order). */
export const eventPickerOptions = (events: readonly CommitmentEventOption[]): Option[] =>
  events.map((event) => ({ value: idToText(event.eventId), label: event.organizationName ? `${event.eventName} - ${event.organizationName}` : event.eventName }))

/** The groups under "Family Groups" and "Friends Groups", each in the API's order. */
export const groupOptions = (groups: readonly PledgeFormGroup[]): Option[] => [
  ...groups.filter((group) => group.isFamilyGroup).map((group) => ({ value: idToText(group.groupId), label: group.groupName, group: 'Family Groups' })),
  ...groups.filter((group) => !group.isFamilyGroup).map((group) => ({ value: idToText(group.groupId), label: group.groupName, group: 'Friends Groups' })),
]

/** The event the pledge page was opened for, from `location.state`; `undefined` when the state is missing or holds no id. */
export const eventIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('eventId' in state)) return undefined
  const { eventId } = state as PledgeRouteState
  return typeof eventId === 'number' && eventId > 0 ? eventId : undefined
}

/** An empty pledge form (before an event is loaded). */
export const emptyPledgeForm = (): PledgeFormValues => ({ donorTypeId: DONOR_TYPE_IDS.individual, groupId: '', lines: [] })

/**
 * The pledge form of an event, prefilled from the caller's open pledges: each item's quantity and date, and the donor type and group of the
 * first open pledge (Individual when there is none).
 */
export const toPledgeFormValues = (form: PledgeForm): PledgeFormValues => {
  const open = form.items.find((item) => item.commitmentId !== null)
  const isGroup = open?.donorTypeId === 2
  return {
    donorTypeId: isGroup ? DONOR_TYPE_IDS.group : DONOR_TYPE_IDS.individual,
    groupId: isGroup ? idToText(open?.groupId) : '',
    lines: form.items.map((item) => ({
      itemId: item.itemId,
      itemName: item.itemName,
      requiredQuantity: item.requiredQuantity,
      raisedQuantity: item.raisedQuantity,
      donatedQuantity: item.donatedQuantity,
      quantity: item.committedQuantity ?? undefined,
      committedOn: isoDatePart(item.committedOn),
    })),
  }
}

/** The body of `Commitment/SavePledges`: a line for every shown item (an empty quantity is 0, which removes the open pledge; no date then). */
export const toPledgeInput = (eventId: number, values: PledgeFormValues): PledgeInput => {
  const isGroup = values.donorTypeId === DONOR_TYPE_IDS.group
  return {
    eventId,
    donorTypeId: isGroup ? 2 : 1,
    groupId: isGroup ? toPositiveInt(values.groupId) ?? null : null,
    lines: values.lines.map((line) => (isPledgedLine(line)
      ? { itemId: line.itemId, quantity: line.quantity ?? 0, committedOn: line.committedOn }
      : { itemId: line.itemId, quantity: 0, committedOn: null })),
  }
}

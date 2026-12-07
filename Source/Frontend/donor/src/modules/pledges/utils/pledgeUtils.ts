import type { PageQuery } from '@app/api/unwrapEnvelope'
import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/formControls'
import { formatDate } from '@app/utilities/dateFormat'
import { idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  Pledge, PledgeConfirmFormValues, PledgeConfirmInput, PledgeConfirmRouteState, PledgeConfirmation, PledgeEventOption, PledgeListFilter, PledgeReceiver, PledgeStatus,
} from '../types/Pledge.types'
import { DONOR_TYPE_IDS, isReceivedLine } from '../validators/Pledge.validator'

/** The paths of the pledge screens: the list (menu 210) and Confirm Donation (the pledge in `location.state`). */
export const PLEDGE_PATHS = Object.freeze({
  list: '/pledges',
  confirm: '/pledges/confirm',
} as const)

/** The kinds of a pledge row: an item pledge and a money pledge. */
export const PLEDGE_KIND_IDS = Object.freeze({ item: 1, money: 2 } as const)

export const DONOR_TYPE_OPTIONS: readonly Option[] = Object.freeze([
  { value: DONOR_TYPE_IDS.individual, label: 'Individual' },
  { value: DONOR_TYPE_IDS.group, label: 'Group' },
])

/** The event statuses (1 Planning, 2 Active, 3 Completed, 4 Suspended), the shown status of the event. */
const EVENT_STATUSES: readonly { id: number; label: string }[] = Object.freeze([
  { id: 1, label: 'Planning' },
  { id: 2, label: 'Active' },
  { id: 3, label: 'Completed' },
  { id: 4, label: 'Suspended' },
])

export const eventStatusLabel = (statusId: number): string => EVENT_STATUSES.find((status) => status.id === statusId)?.label ?? '-'

/** The events of the filter (the placeholder is "All"). */
export const eventOptions = (events: readonly PledgeEventOption[]): Option[] => events.map((event) => ({ value: idToText(event.eventId), label: event.eventName }))

/** The paged query of a server-bound table (rule F-14). */
export const toPageQuery = (state: TableState): PageQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: state.search || undefined,
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The filters of the Pledges tab from the filter controls (`''` = all events). */
export const toListFilter = (eventId: string, donorTypeId: string): PledgeListFilter => ({
  eventId: toPositiveInt(eventId),
  donorTypeId: donorTypeId === DONOR_TYPE_IDS.group ? 2 : 1,
})

/** A text cell: `-` when empty. */
export const orDash = (value: string | number | null | undefined): string => (value === null || value === undefined || value === '' ? '-' : String(value))

export const isItemPledge = (row: Pledge): boolean => row.kindId === PLEDGE_KIND_IDS.item

/** The In Kind / One-Time cells: "Yes" or "No". */
export const yesNo = (value: boolean): string => (value ? 'Yes' : 'No')

/** The stable row key of a Pledges row (its kind and its pledge or donation id). */
export const pledgeRowKey = (row: Pledge): string => `${String(row.kindId)}-${String(isItemPledge(row) ? row.commitmentId : row.donationId)}`

/** The stable row key of a Pledge Status row (its event and item). */
export const pledgeStatusRowKey = (row: PledgeStatus): string => `${String(row.eventId)}-${String(row.itemId)}`

/** The `location.state` of Confirm Donation for a row of the Pledges tab. */
export const toConfirmRouteState = (row: Pledge): PledgeConfirmRouteState => ({ donorId: row.donorId, eventId: row.eventId, donorTypeId: row.donorTypeId })

/** The pledge Confirm Donation was opened for, from `location.state`; `undefined` when the state is missing or incomplete. */
export const confirmStateFromRoute = (state: unknown): PledgeConfirmRouteState | undefined => {
  if (typeof state !== 'object' || state === null) return undefined
  const { donorId, eventId, donorTypeId } = state as Partial<PledgeConfirmRouteState>
  if (typeof donorId !== 'number' || donorId <= 0 || typeof eventId !== 'number' || eventId <= 0) return undefined
  if (donorTypeId !== 1 && donorTypeId !== 2) return undefined
  return { donorId, eventId, donorTypeId }
}

/** Matches the `HH:mm` start of an API time (`14:30:00`). */
const TIME_START = /^(\d{2}:\d{2})/

/** A date and its time as one text (`06 Nov 2026 14:30`); the date alone when there is no time. */
export const dateWithTime = (date: string | null | undefined, time: string | null | undefined): string => {
  const shown = formatDate(date)
  const hhmm = TIME_START.exec(time?.trim() ?? '')?.[1]
  return hhmm && shown !== '-' ? `${shown} ${hhmm}` : shown
}

export const receiverOptions = (receivers: readonly PledgeReceiver[]): Option[] => receivers.map((receiver) => ({ value: idToText(receiver.userId), label: receiver.name }))

/** The Confirm Donation rows: every open pledge, nothing received yet, the signed-in Admin as the receiver when he is one of `receivers`. */
export const toConfirmFormValues = (confirmation: PledgeConfirmation, signedInUserId: string | undefined): PledgeConfirmFormValues => {
  const me = confirmation.receivers.find((receiver) => idToText(receiver.userId) === signedInUserId)
  const receivedBy = idToText(me?.userId)
  return {
    lines: confirmation.pledges.map((pledge) => ({
      commitmentId: pledge.commitmentId,
      itemName: pledge.itemName,
      requiredQuantity: pledge.requiredQuantity,
      committedQuantity: pledge.committedQuantity,
      committedOn: pledge.committedOn,
      quantity: undefined,
      estimatedAmount: undefined,
      receivedBy,
    })),
  }
}

/** The body of `Pledge/Confirm`: only the rows given a received quantity (an empty estimate is 0). */
export const toConfirmInput = (eventId: number, values: PledgeConfirmFormValues): PledgeConfirmInput => ({
  eventId,
  lines: values.lines.filter(isReceivedLine).map((line) => ({
    commitmentId: line.commitmentId,
    quantity: line.quantity ?? 0,
    estimatedAmount: line.estimatedAmount ?? 0,
    receivedBy: toPositiveInt(line.receivedBy) ?? 0,
  })),
})

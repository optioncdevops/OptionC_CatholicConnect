import type { PageQuery } from '@app/api/unwrapEnvelope'
import type { TableState } from '@app/components/dataTable'
import type { Option } from '@app/components/form'
import type { BadgeTone } from '@app/components/ui'
import { isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  EventDetail, EventFormValues, EventInput, EventItem, EventItemFormValues, EventItemInput, EventRouteState, EventUpdateInput,
} from '../types/Event.types'

/** The paths of the event screens (the menu path `/events`, add and edit; the id of an edit travels in `location.state`, rule F-22). */
export const EVENT_PATHS = Object.freeze({
  list: '/events',
  add: '/events/add',
  edit: '/events/edit',
} as const)

/** The event statuses (`Donor.Event.StatusId`): the label and the badge tone of each. */
const EVENT_STATUSES: readonly { id: number; label: string; tone: BadgeTone }[] = Object.freeze([
  { id: 1, label: 'Planning', tone: 'info' },
  { id: 2, label: 'Active', tone: 'success' },
  { id: 3, label: 'Completed', tone: 'neutral' },
  { id: 4, label: 'Suspended', tone: 'warning' },
])

/** The Status options of the form and of the list filter (the id as text). */
export const EVENT_STATUS_OPTIONS: readonly Option[] = Object.freeze(EVENT_STATUSES.map((status) => ({ value: idToText(status.id), label: status.label })))

/** The status a new event starts with (Planning). */
const DEFAULT_STATUS_ID = '1'

export const eventStatusLabel = (statusId: number): string => EVENT_STATUSES.find((status) => status.id === statusId)?.label ?? '-'
export const eventStatusTone = (statusId: number): BadgeTone => EVENT_STATUSES.find((status) => status.id === statusId)?.tone ?? 'neutral'

/** The paged query of a server-bound table (rule F-14). */
export const toPageQuery = (state: TableState): PageQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: state.search || undefined,
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The event an edit was opened for, from `location.state`; `undefined` when the state is missing or holds no id. */
export const eventIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  const { id } = state as EventRouteState
  return typeof id === 'number' && id > 0 ? id : undefined
}

/** The status filter of the list as the API's `statusId` (empty = every status). */
export const statusFilterToId = (text: string): number | undefined => toPositiveInt(text)

/** Matches the `HH:mm` start of an API time (`14:30:00`). */
const TIME_START = /^(\d{2}:\d{2})/

/** The `HH:mm` value of a time input from an API time `HH:mm:ss` (`''` when there is none). */
const toFormTime = (value: string | null | undefined): string => TIME_START.exec(value?.trim() ?? '')?.[1] ?? ''

/** The API time `HH:mm:ss` from the value of a time input (`HH:mm`, or `HH:mm:ss` when the browser shows seconds). */
const toApiTime = (value: string): string => (/^\d{2}:\d{2}$/.test(value) ? `${value}:00` : value)

/** The row key of a saved item (`Item12`). */
const savedItemKey = (itemId: number): string => `Item${idToText(itemId)}`

/** A new item row; `sequence` numbers the rows added on this page (`New1`, `New2`, ...), so the row and control ids stay stable. */
export const newItemRow = (sequence: number): EventItemFormValues => ({
  rowKey: `New${String(sequence)}`,
  itemId: null,
  itemName: '',
  requiredQuantity: undefined,
  purpose: '',
  dateFrom: '',
  dateTo: '',
  isActive: true,
})

const toItemFormValues = (item: EventItem): EventItemFormValues => ({
  rowKey: savedItemKey(item.itemId),
  itemId: item.itemId,
  itemName: item.itemName,
  requiredQuantity: item.requiredQuantity,
  purpose: item.purpose ?? '',
  dateFrom: isoDatePart(item.dateFrom),
  dateTo: isoDatePart(item.dateTo),
  isActive: item.isActive,
})

/** A new form: starting today, Planning, not fund-raising, no items. */
export const emptyEvent = (today: string): EventFormValues => ({
  eventName: '', description: '', startDate: today, startTime: '', endDate: today, endTime: '', location: '', statusId: DEFAULT_STATUS_ID,
  isFundRaising: false, targetAmount: undefined, isGlobalShare: false, items: [],
})

/** Fills the edit form from the API record (the stored status, dates `yyyy-MM-dd`, times `HH:mm`). */
export const toFormValues = (event: EventDetail): EventFormValues => ({
  eventName: event.eventName,
  description: event.description,
  startDate: isoDatePart(event.startDate),
  startTime: toFormTime(event.startTime),
  endDate: isoDatePart(event.endDate),
  endTime: toFormTime(event.endTime),
  location: event.location,
  statusId: idToText(event.statusId),
  isFundRaising: event.isFundRaising,
  targetAmount: event.isFundRaising ? event.targetAmount : undefined,
  isGlobalShare: event.isGlobalShare,
  items: event.items.map(toItemFormValues),
})

const toItemInput = (item: EventItemFormValues): EventItemInput => ({
  itemId: item.itemId,
  itemName: item.itemName.trim(),
  requiredQuantity: item.requiredQuantity ?? 0,
  purpose: item.purpose.trim(),
  dateFrom: emptyToUndefined(item.dateFrom) ?? null,
  dateTo: emptyToUndefined(item.dateTo) ?? null,
  isActive: item.isActive,
})

/** The body of an add (the item rows without `itemId`; the target amount 0 when the event is not fund-raising). */
export const toCreateInput = (values: EventFormValues): EventInput => ({
  eventName: values.eventName.trim(),
  description: values.description.trim(),
  startDate: values.startDate,
  startTime: toApiTime(values.startTime),
  endDate: values.endDate,
  endTime: toApiTime(values.endTime),
  location: values.location.trim(),
  isFundRaising: values.isFundRaising,
  targetAmount: values.isFundRaising ? values.targetAmount ?? 0 : 0,
  statusId: toPositiveInt(values.statusId) ?? 0,
  isGlobalShare: values.isGlobalShare,
  items: values.items.map(toItemInput),
})

/** The body of an update: the whole item list (a saved row keeps its `itemId`, a removed row is left out). */
export const toUpdateInput = (eventId: number, values: EventFormValues): EventUpdateInput => ({ ...toCreateInput(values), eventId })

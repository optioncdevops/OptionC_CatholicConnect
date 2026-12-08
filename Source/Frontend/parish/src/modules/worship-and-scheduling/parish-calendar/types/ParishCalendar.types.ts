/** One category of the calendar (`CalendarCategoryResult`, Parish.CalendarCategory, script 753): its name and the colour tone of its entries. */
export interface CalendarCategory {
  id: number
  name: string
  tone: string
  /** The category is filled from the Activities page only (script 754): the calendar shows and filters it, Add Item does not offer it. */
  isFromActivities: boolean
}

/**
 * Where an entry of the calendar comes from (`ParishCalendarSource`): 1 an item added on this page, 2 an activity, 3 a meeting, 4 a worship service,
 * 5 a choir rehearsal, 6 a mass of the mass schedule, 7 a liturgy reading.
 */
export type ParishCalendarSource = 1 | 2 | 3 | 4 | 5 | 6 | 7

/**
 * One entry of the calendar (`ParishCalendarEntryResult`): a calendar item, or an activity, meeting, worship service, rehearsal, mass or reading of the
 * parish on its day. A recurring item comes once per day it falls on; an entry over several days has its first and last day.
 */
export interface ParishCalendarEntry {
  sourceKind: ParishCalendarSource
  sourceId: number
  categoryId: number
  title: string
  startDate: string
  endDate: string
  /** `HH:mm:ss`, `null` for an all-day entry. */
  startTime: string | null
  endTime: string | null
  location: string | null
  coordinator: string | null
  /** The group the entry belongs to (the council, ministry, association, community, base community or program; the church of a mass). */
  groupName: string | null
  notes: string | null
  /** The status (1 Planned to 6 Canceled), `null` when the source has none. */
  status: number | null
}

/** One calendar item as the edit form reads it (`CalendarItemResult`). */
export interface CalendarItem {
  id: number
  categoryId: number
  categoryName: string
  title: string
  description: string | null
  location: string | null
  coordinator: string | null
  targetAudience: string | null
  isAllDay: boolean
  startsAt: string
  endsAt: string
  /** 0 once, 1 daily, 2 weekly, 3 monthly, 4 yearly (`CalendarRecurrence`). */
  recurrence: number
  recursUntil: string | null
  reminderMinutes: number | null
  status: number
}

/** The JSON body of an add (`CalendarItemDTO`); the parish and the audit columns come from the token. */
export interface CalendarItemInput {
  categoryId: number | undefined
  title: string
  description: string | undefined
  location: string | undefined
  coordinator: string | undefined
  targetAudience: string | undefined
  isAllDay: boolean
  startsAt: string
  endsAt: string
  recurrence: number
  recursUntil: string | undefined
  reminderMinutes: number | undefined
  status: number
}

/** The JSON body of an update (`CalendarItemUpdateDTO`). */
export interface CalendarItemUpdateInput extends CalendarItemInput {
  id: number
}

/** The values of the calendar item form: ids, numbers and dates as the texts of their inputs. */
export interface CalendarItemFormValues {
  categoryId: string
  title: string
  description: string
  location: string
  coordinator: string
  targetAudience: string
  isAllDay: boolean
  startDate: string
  startTime: string
  endDate: string
  endTime: string
  recurrence: string
  recursUntil: string
  reminderMinutes: string
  status: string
}

/** The views of the calendar page. */
export type ParishCalendarView = 'month' | 'list'

/** One line of the details dialog: the stable id, the label and the text. */
export interface CalendarDetailLine {
  id: string
  label: string
  value: string
}

/** One reading of the liturgy calendar (`LiturgyReadingResult`, the readings of the Acutis portal, P46), shown in the details of a reading entry. */
export interface LiturgyReading {
  id: number
  liturgyDate: string
  title: string
  firstReading: string | null
  psalms: string | null
  secondReading: string | null
  alleluia: string | null
  gospel: string | null
  dayOfSpecial: string | null
  notes: string | null
}

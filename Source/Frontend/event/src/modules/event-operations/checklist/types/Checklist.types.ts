import type { PageQuery } from '@app/api/unwrapEnvelope'

/** One task of the checklist of an event (`ChecklistTaskResult`). */
export interface ChecklistTask {
  id: number
  title: string
  dueDate: string | null
  categoryId: number | null
  categoryName: string | null
  assignedContactId: number | null
  assignedUserId: number | null
  assignedName: string | null
  isCompleted: boolean
  completedAt: string | null
  isImportant: boolean
  /** 0 Not Started, 1 In Progress, 2 On Hold (Completed is the Done flag, not a status). */
  taskStatus: number
  /** The place of a pending task in the order. */
  sortOrder: number
  createdByName: string | null
  createdAt: string
}

/** The event header every Checklist answer carries (`ChecklistHeaderResult`). */
export interface ChecklistHeader {
  eventName: string
  /** True when the event is Completed: every write is refused (409), the page is read only. */
  isCompleted: boolean
  /** False when the Checklist module is switched off in the Event Settings of the event: every write is refused (409). */
  isModuleEnabled: boolean
  /** The first day of the event in its time zone, the earliest due date. */
  eventStartDate: string
  /** The last day of the event in its time zone, the latest due date. */
  eventEndDate: string
}

/** The whole checklist of an event, at most 500 tasks: the pending ones in their order, then the completed ones newest first (`Checklist/GetTasks`). */
export interface ChecklistList extends ChecklistHeader {
  pendingCount: number
  completedCount: number
  items: ChecklistTask[]
}

/** A category or a user for a select (`EventLookupResult`). */
export interface ChecklistLookup {
  id: number
  name: string
}

/** The task form (`Checklist/GetTaskById`): the header, the task (`null` for the blank form), the task categories and the active users of the parish. */
export interface ChecklistForm extends ChecklistHeader {
  task: ChecklistTask | null
  categories: ChecklistLookup[]
  contacts: ChecklistLookup[]
  users: ChecklistLookup[]
}

/** The body of `Checklist/SaveTask` and `Checklist/UpdateTask`; the event and the task ids travel in the query string. */
export interface ChecklistTaskInput {
  title: string
  dueDate: string | null
  categoryId: number | null
  assignedContactId: number | null
  assignedUserId: number | null
  isCompleted: boolean
  /** 0 Not Started, 1 In Progress, 2 On Hold. */
  taskStatus: number
}

/** The body of `Checklist/SetTaskStatus`: Completed is not a status. */
export interface ChecklistStatusInput {
  taskStatus: number
}

/** The body of `Checklist/SaveTaskOrder`: every pending task of the event in the new order. */
export interface ChecklistOrderInput {
  ids: number[]
}

/** The values of the task form: the category and the assignee are the text of a select (`null` while none is chosen), an empty date is `''`. */
export interface ChecklistFormValues {
  title: string
  dueDate: string
  categoryId: string | null
  /** The assignee as the text of one select: `c:` plus the contact id, `u:` plus the user id, `null` while none is chosen. */
  assignee: string | null
  /** The status as the text of a select: `0`, `1` or `2`. */
  taskStatus: string
  isCompleted: boolean
}

/** An event of the picker (`Event/GetEvents`, all tabs): the id, the name, the start date and the phase are read. */
export interface ChecklistEventPick {
  id: number
  name: string
  startDate: string
  /** Ongoing, Upcoming or Past, computed by the API from the dates. */
  phase: string
}

/** The query of the event picker: every event (tab 0), searched by the start of the name, sorted by name. */
export interface ChecklistEventPickQuery extends PageQuery {
  tab: 0
}

/** Which tasks the list shows: every task, the pending ones in their order, or the completed ones. */
export type ChecklistFilter = 'all' | 'pending' | 'completed'

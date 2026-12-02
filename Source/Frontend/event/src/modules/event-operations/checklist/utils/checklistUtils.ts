import type { Option } from '@app/components/form'
import { isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  ChecklistEventPick,
  ChecklistEventPickQuery,
  ChecklistFilter,
  ChecklistFormValues,
  ChecklistLookup,
  ChecklistTask,
  ChecklistTaskInput,
} from '../types/Checklist.types'
import { eventPickLabel } from '@modules/event-context'

/** The page size of the server search of the event picker. */
export const CHECKLIST_PICK_PAGE_SIZE = 25

/** The id of the event in the address (`?eventId=12`), or `undefined` when there is none or it is not a positive whole number. */
export const eventIdFromQuery = (value: string | null): number | undefined => toPositiveInt(value)

/** The query of the event picker: every event, searched by the start of the typed name, the first page, by name. */
export const toChecklistEventPickQuery = (search: string): ChecklistEventPickQuery => ({
  tab: 0,
  pageNumber: 1,
  pageSize: CHECKLIST_PICK_PAGE_SIZE,
  search: emptyToUndefined(search),
  sortBy: 'name',
  sortDescending: false,
})

/** The events of the search as the options of a select (the id as text). */
export const toChecklistEventOptions = (items: readonly ChecklistEventPick[] | undefined): Option[] => (items ?? []).map((item) => ({ value: idToText(item.id), label: eventPickLabel(item) }))

/** The categories or the users of the form as the options of a select (the id as text). */
export const toLookupOptions = (items: readonly ChecklistLookup[] | undefined): Option[] => (items ?? []).map((item) => ({ value: idToText(item.id), label: item.name }))

/** The prefixes of the one Assigned To select: a contact of the event or a user of the organization (the two id spaces differ). */
const CONTACT_PREFIX = 'c:'
const USER_PREFIX = 'u:'

/** The id in an assignee value (`c:5` / `u:7`) when it starts with `prefix`, else `null`. */
const assigneeId = (value: string | null, prefix: string): string | null => (value?.startsWith(prefix) ? value.slice(prefix.length) : null)

/** The assignee of a task as the value of the select: the contact, else the user, else `null`. */
const assigneeValue = (task: ChecklistTask): string | null =>
  task.assignedContactId !== null ? `${CONTACT_PREFIX}${idToText(task.assignedContactId)}` : task.assignedUserId !== null ? `${USER_PREFIX}${idToText(task.assignedUserId)}` : null

/** The contacts and the users of the form as the options of the Assigned To select; the label names the kind ("Mary Jones (Contact)", "John Doe (User)"). */
export const toAssigneeOptions = (contacts: readonly ChecklistLookup[] | undefined, users: readonly ChecklistLookup[] | undefined): Option[] => [
  ...(contacts ?? []).map((item) => ({ value: `${CONTACT_PREFIX}${idToText(item.id)}`, label: `${item.name} (Contact)` })),
  ...(users ?? []).map((item) => ({ value: `${USER_PREFIX}${idToText(item.id)}`, label: `${item.name} (User)` })),
]

/** The one placeholder of an empty table cell (the same text the shared date formatter returns for an empty date). */
export const EMPTY_CELL = '-'

/** The statuses of a task, as the options of a select. Completed is not one of them: the Done checkbox completes a task. */
export const TASK_STATUS_OPTIONS: Option[] = [
  { value: '0', label: 'Not Started' },
  { value: '1', label: 'In Progress' },
  { value: '2', label: 'On Hold' },
]

/** The options of the filter above the list. */
export const CHECKLIST_FILTER_OPTIONS: Option<ChecklistFilter>[] = [
  { value: 'all', label: 'All Tasks' },
  { value: 'pending', label: 'Pending' },
  { value: 'completed', label: 'Completed' },
]

/** The filter named in a select value; All Tasks when the value is not one of them. */
export const filterFromValue = (value: string): ChecklistFilter => (value === 'pending' || value === 'completed' ? value : 'all')

/** The pending tasks of a checklist, in the order the API sent them. */
export const pendingTasks = (items: readonly ChecklistTask[]): ChecklistTask[] => items.filter((task) => !task.isCompleted)

/** The completed tasks of a checklist, in the order the API sent them (newest first). */
export const completedTasks = (items: readonly ChecklistTask[]): ChecklistTask[] => items.filter((task) => task.isCompleted)

/**
 * The pending tasks in the order the person arranged (`ids`, `null` while nothing was moved). A task that is not in `ids` (added or reopened since)
 * goes last, an id that is no longer pending is left out.
 */
export const applyOrder = (tasks: readonly ChecklistTask[], ids: readonly number[] | null): ChecklistTask[] => {
  if (ids === null) return [...tasks]
  const byId = new Map(tasks.map((task) => [task.id, task]))
  const ordered = ids.flatMap((id) => byId.get(id) ?? [])
  const known = new Set(ids)
  return [...ordered, ...tasks.filter((task) => !known.has(task.id))]
}

/** The ids with the task `id` moved one place up (`-1`) or down (`1`); the same order when it cannot move. */
export const moveId = (ids: readonly number[], id: number, step: -1 | 1): number[] => {
  const from = ids.indexOf(id)
  const to = from + step
  if (from < 0 || to < 0 || to >= ids.length) return [...ids]
  const next = [...ids]
  const moved = next[from]
  const other = next[to]
  if (moved === undefined || other === undefined) return next
  next[from] = other
  next[to] = moved
  return next
}

/** The ids of the tasks, for the save of the order. */
export const toTaskIds = (tasks: readonly ChecklistTask[]): number[] => tasks.map((task) => task.id)

/** The due date of a task as the `yyyy-MM-dd` text of the date input; `''` when it has none. */
export const dueDateValue = (task: ChecklistTask | null): string => isoDatePart(task?.dueDate)

/** A new task form: nothing typed, pending. */
export const emptyTask = (): ChecklistFormValues => ({ title: '', dueDate: '', categoryId: null, assignee: null, taskStatus: '0', isCompleted: false })

/** Fills the edit form from the API task. */
export const toFormValues = (task: ChecklistTask): ChecklistFormValues => ({
  title: task.title,
  dueDate: dueDateValue(task),
  categoryId: idToText(task.categoryId) || null,
  assignee: assigneeValue(task),
  taskStatus: String(task.taskStatus),
  isCompleted: task.isCompleted,
})

/** The body of an add or an update of a task. */
export const toInput = (values: ChecklistFormValues): ChecklistTaskInput => ({
  title: values.title.trim(),
  dueDate: emptyToUndefined(values.dueDate) ?? null,
  categoryId: toPositiveInt(values.categoryId) ?? null,
  assignedContactId: toPositiveInt(assigneeId(values.assignee, CONTACT_PREFIX)) ?? null,
  assignedUserId: toPositiveInt(assigneeId(values.assignee, USER_PREFIX)) ?? null,
  isCompleted: values.isCompleted,
  taskStatus: Number(values.taskStatus),
})

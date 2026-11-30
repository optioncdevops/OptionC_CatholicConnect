import { z } from 'zod'
import { isoDatePart, todayIsoDate } from '@app/utilities/dateFormat'

/** The column sizes of Event.ChecklistTask (`ChecklistLimits` of the Event API); the API validator is authoritative. */
export const CHECKLIST_FIELD_LIMITS = Object.freeze({
  title: 200,
  tasksMax: 500,
} as const)

/** The texts of the form rules: the same as the API validator (`ChecklistTaskDTOValidator`) and its result codes. */
export const CHECKLIST_MESSAGES = Object.freeze({
  titleRequired: 'Task Name Is Required And Must Be At Most 200 Characters.',
  dueDateFormat: 'Due Date Must Be A Valid Date.',
  dueDateRange: 'The Due Date Must Be Between Today And The End Of The Event.',
} as const)

const DATE_PATTERN = /^\d{4}-\d{2}-\d{2}$/

/** The problem of a task name typed in the quick add box, or `undefined` when it is acceptable. */
export const validateTaskTitle = (title: string): string | undefined => {
  const text = title.trim()
  return text.length < 1 || text.length > CHECKLIST_FIELD_LIMITS.title ? CHECKLIST_MESSAGES.titleRequired : undefined
}

/**
 * Form rules of the task form, a preview of the API validator with the same texts: the name, and the due date, which is not after the last day of the
 * event and, when set or changed, not before today (`originalDueDate` is the stored date of an edit, `''` for an add). The API also checks the
 * category, the assignee, the name already used in the event and the limit of 500 tasks.
 */
export const taskSchema = (eventEndDate: string, originalDueDate: string) =>
  z
    .object({
      title: z.string().trim().min(1, CHECKLIST_MESSAGES.titleRequired).max(CHECKLIST_FIELD_LIMITS.title, CHECKLIST_MESSAGES.titleRequired),
      dueDate: z.string().refine((value) => value === '' || DATE_PATTERN.test(value), CHECKLIST_MESSAGES.dueDateFormat),
      categoryId: z.string().nullable(),
      assignedUserId: z.string().nullable(),
      isCompleted: z.boolean(),
    })
    .superRefine((v, ctx) => {
      if (!DATE_PATTERN.test(v.dueDate)) return
      const last = isoDatePart(eventEndDate)
      const changed = v.dueDate !== originalDueDate
      if ((last !== '' && v.dueDate > last) || (changed && v.dueDate < todayIsoDate())) {
        ctx.addIssue({ code: 'custom', path: ['dueDate'], message: CHECKLIST_MESSAGES.dueDateRange })
      }
    })

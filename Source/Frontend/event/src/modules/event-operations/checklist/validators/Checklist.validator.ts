import { z } from 'zod'
import { isoDatePart } from '@app/utilities/dateFormat'

/** The column sizes of Event.ChecklistTask (`ChecklistLimits` of the Event API); the API validator is authoritative. */
export const CHECKLIST_FIELD_LIMITS = Object.freeze({
  title: 200,
  tasksMax: 500,
} as const)

/** The texts of the form rules: the same as the API validator (`ChecklistTaskDTOValidator`) and its result codes. */
export const CHECKLIST_MESSAGES = Object.freeze({
  titleRequired: 'Task Name Is Required And Must Be At Most 200 Characters.',
  dueDateFormat: 'Due Date Must Be A Valid Date.',
  dueDateRange: 'The Due Date Must Be Between The Start And End Dates Of The Event.',
} as const)

const DATE_PATTERN = /^\d{4}-\d{2}-\d{2}$/

/**
 * Form rules of the task form, a preview of the API validator with the same texts: the name, and the due date, which lies from the first day to the last day of the
 * event when it is set or changed (`originalDueDate` is the stored date of an edit, `''` for an add). The API also checks the
 * category, the assignee, the name already used in the event and the limit of 500 tasks.
 */
export const taskSchema = (eventStartDate: string, eventEndDate: string, originalDueDate: string) =>
  z
    .object({
      title: z.string().trim().min(1, CHECKLIST_MESSAGES.titleRequired).max(CHECKLIST_FIELD_LIMITS.title, CHECKLIST_MESSAGES.titleRequired),
      dueDate: z.string().refine((value) => value === '' || DATE_PATTERN.test(value), CHECKLIST_MESSAGES.dueDateFormat),
      categoryId: z.string().nullable(),
      assignedContactId: z.string().nullable(),
      taskStatus: z.string(),
      isCompleted: z.boolean(),
    })
    .superRefine((v, ctx) => {
      if (!DATE_PATTERN.test(v.dueDate)) return
      const first = isoDatePart(eventStartDate)
      const last = isoDatePart(eventEndDate)
      const changed = v.dueDate !== originalDueDate
      if (changed && ((first !== '' && v.dueDate < first) || (last !== '' && v.dueDate > last))) {
        ctx.addIssue({ code: 'custom', path: ['dueDate'], message: CHECKLIST_MESSAGES.dueDateRange })
      }
    })

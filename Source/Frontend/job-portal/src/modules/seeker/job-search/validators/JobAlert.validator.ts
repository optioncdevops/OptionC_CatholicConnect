import { z } from 'zod'
import { toPositiveInt } from '@app/utilities/valueConvert'

/**
 * The limits of a job alert (PHASE.md JP6 D6-2, D6-3; `JobAlertLimits` of the API and the columns of `JobPortal.JobAlert`): the name and the search
 * (nvarchar(100)), the alerts per seeker and the multi-select filters (as Find Jobs). The API validator is authoritative.
 */
export const JOB_ALERT_LIMITS = Object.freeze({ name: 100, search: 100, alertsMax: 10, employmentTypesMax: 6, workplaceTypesMax: 3 } as const)

/** The frequencies of an alert (`frequency`): 1 Daily, 2 Weekly. */
export const JOB_ALERT_FREQUENCY = Object.freeze({ daily: 1, weekly: 2 } as const)

/** The Frequency choices of the alert form. */
export const JOB_ALERT_FREQUENCY_OPTIONS = Object.freeze([
  { value: String(JOB_ALERT_FREQUENCY.daily), label: 'Daily' },
  { value: String(JOB_ALERT_FREQUENCY.weekly), label: 'Weekly' },
] as const)

/** The texts of the alert form (sentence case, the texts of the API catalog for the same rules, backend rule 0.27). */
export const JOB_ALERT_MESSAGES = Object.freeze({
  nameRequired: 'Alert name is required.',
  nameTooLong: `Alert name must be at most ${String(JOB_ALERT_LIMITS.name)} characters.`,
  frequencyInvalid: 'Frequency must be Daily or Weekly.',
  searchTooLong: `Keywords must be at most ${String(JOB_ALERT_LIMITS.search)} characters.`,
  categoryInvalid: 'Category is not valid.',
  employmentTypesInvalid: 'Employment Type is not valid.',
  workplaceTypesInvalid: 'Workplace Type is not valid.',
  hiringKindInvalid: 'Hiring For is not valid.',
  dioceseInvalid: 'Diocese is not valid.',
  employmentTypesTooMany: `Choose at most ${String(JOB_ALERT_LIMITS.employmentTypesMax)} employment types.`,
  workplaceTypesTooMany: `Choose at most ${String(JOB_ALERT_LIMITS.workplaceTypesMax)} workplace types.`,
} as const)

/** The help texts of the alert pages (body text, sentence case). */
export const JOB_ALERT_HINTS = Object.freeze({
  list: `An alert looks for new jobs that match its filters and tells you in Notices. You can have up to ${String(JOB_ALERT_LIMITS.alertsMax)} alerts.`,
  full: `You have ${String(JOB_ALERT_LIMITS.alertsMax)} alerts, the most you can have. Delete one to add another.`,
  form: 'Leave a filter empty to include every job. An alert only looks for jobs posted after it is saved.',
  alertJobs: 'The jobs this alert has found that you can still see, newest first. Up to 100 jobs are sent per run; Show In Find Jobs lists every match.',
} as const)

/** The words of the status column and of an alert without filters (Title Case, F-12). */
export const JOB_ALERT_STATUS_LABELS = Object.freeze({ active: 'Active', paused: 'Paused', pausedBySystem: 'Paused: Could Not Be Run', noFilters: 'Every New Job' } as const)

/** True when every value is the id of a record and none is chosen twice. */
const idsOk = (items: string[]): boolean => items.every((item) => toPositiveInt(item) !== undefined) && new Set(items).size === items.length

/** An optional single id: empty or a positive whole number; `message` names the field. */
const optionalId = (message: string) => z.string().refine((value) => value === '' || toPositiveInt(value) !== undefined, message)

/** The alert form (a preview of the API validator): a name of 1 to 100, Daily or Weekly, keywords up to 100, the filters from the lists. */
export const jobAlertSchema = z.object({
  name: z.string().trim().min(1, JOB_ALERT_MESSAGES.nameRequired).max(JOB_ALERT_LIMITS.name, JOB_ALERT_MESSAGES.nameTooLong),
  frequency: z.string().refine((value) => JOB_ALERT_FREQUENCY_OPTIONS.some((option) => option.value === value), JOB_ALERT_MESSAGES.frequencyInvalid),
  search: z.string().trim().max(JOB_ALERT_LIMITS.search, JOB_ALERT_MESSAGES.searchTooLong),
  categoryId: optionalId(JOB_ALERT_MESSAGES.categoryInvalid),
  employmentTypeIds: z.array(z.string()).max(JOB_ALERT_LIMITS.employmentTypesMax, JOB_ALERT_MESSAGES.employmentTypesTooMany).refine(idsOk, JOB_ALERT_MESSAGES.employmentTypesInvalid),
  workplaceTypeIds: z.array(z.string()).max(JOB_ALERT_LIMITS.workplaceTypesMax, JOB_ALERT_MESSAGES.workplaceTypesTooMany).refine(idsOk, JOB_ALERT_MESSAGES.workplaceTypesInvalid),
  hiringKind: optionalId(JOB_ALERT_MESSAGES.hiringKindInvalid),
  dioceseId: optionalId(JOB_ALERT_MESSAGES.dioceseInvalid),
})

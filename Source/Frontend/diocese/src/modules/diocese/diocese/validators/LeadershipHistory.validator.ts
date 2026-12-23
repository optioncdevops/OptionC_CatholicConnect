import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'
import { containsHtmlTag, isNameText } from '@app/utilities/textRules'

/*
 * Form rules of the leadership history dialog: a preview of the API validator (authoritative). The limits are the sizes of the leadership history columns.
 */

/** Sizes of the leadership history columns (the person name and the notes). */
export const LEADERSHIP_FIELD_LIMITS = Object.freeze({
  name: 200,
  notes: 500,
} as const)

/** The earliest date a holder can have joined or left an office. */
export const LEADERSHIP_MIN_DATE = '1500-01-01'

/** The texts of the leadership history rules: sentence-case sentences that name the field. */
export const LEADERSHIP_MESSAGES = Object.freeze({
  roleRequired: 'Role is required.',
  nameRequired: 'Name is required.',
  nameTooLong: 'Name is too long.',
  nameInvalid: 'Name must start with a letter and contain only letters, spaces, periods, apostrophes and hyphens.',
  joinedOnRequired: 'Joined on date is required.',
  joinedOnFuture: 'Joined on date cannot be in the future.',
  joinedOnTooOld: 'Joined on date cannot be before 01/01/1500.',
  endedOnRequired: 'Ended on date is required.',
  endedOnFuture: 'Ended on date cannot be in the future.',
  endedOnTooOld: 'Ended on date cannot be before 01/01/1500.',
  endedOnBeforeJoined: 'Ended on date cannot be before the joined on date.',
  notesTooLong: 'Notes are too long.',
  notesHtml: 'Notes must not contain HTML tags.',
} as const)

/** Which row the dialog works on: a new past holder, an existing past holder, or the current holder (name and end date are fixed). */
export type LeadershipDialogMode = 'add' | 'past' | 'current'

/** The message a date breaks (future or before 1500), or an empty text when it is fine; an empty date passes. */
export const leadershipDateError = (value: string, futureMessage: string, tooOldMessage: string): string => {
  if (value === '') return ''
  if (isFutureIsoDate(value)) return futureMessage
  return value < LEADERSHIP_MIN_DATE ? tooOldMessage : ''
}

/** The date rule of an optional Joined On on the diocese details form (the office holder changed): not in the future, not before 1500. */
export const joinedOnError = (value: string): string => leadershipDateError(value, LEADERSHIP_MESSAGES.joinedOnFuture, LEADERSHIP_MESSAGES.joinedOnTooOld)

/** The schema of the leadership history dialog for one mode (every field is text; `toLeadershipInput` of the module turns it into the API body). */
export const leadershipSchema = (mode: LeadershipDialogMode) =>
  z
    .object({
      roleKind: z.string(),
      personName: z.string(),
      startDate: z.string(),
      endDate: z.string(),
      notes: z.string().trim().max(LEADERSHIP_FIELD_LIMITS.notes, LEADERSHIP_MESSAGES.notesTooLong).refine((value) => !containsHtmlTag(value), LEADERSHIP_MESSAGES.notesHtml),
    })
    .superRefine((v, ctx) => {
      const report = (path: keyof typeof v, message: string) => { ctx.addIssue({ code: 'custom', path: [path], message }) }
      if (mode === 'add' && v.roleKind === '') report('roleKind', LEADERSHIP_MESSAGES.roleRequired)
      if (mode !== 'current') {
        const name = v.personName.trim()
        if (name === '') report('personName', LEADERSHIP_MESSAGES.nameRequired)
        else if (name.length > LEADERSHIP_FIELD_LIMITS.name) report('personName', LEADERSHIP_MESSAGES.nameTooLong)
        else if (!isNameText(name)) report('personName', LEADERSHIP_MESSAGES.nameInvalid)
      }
      if (v.startDate === '' && mode !== 'current') report('startDate', LEADERSHIP_MESSAGES.joinedOnRequired)
      const startError = joinedOnError(v.startDate)
      if (startError !== '') report('startDate', startError)
      if (mode === 'current') return
      if (v.endDate === '') {
        report('endDate', LEADERSHIP_MESSAGES.endedOnRequired)
        return
      }
      const endError = leadershipDateError(v.endDate, LEADERSHIP_MESSAGES.endedOnFuture, LEADERSHIP_MESSAGES.endedOnTooOld)
      if (endError !== '') report('endDate', endError)
      else if (v.startDate !== '' && v.endDate < v.startDate) report('endDate', LEADERSHIP_MESSAGES.endedOnBeforeJoined)
    })

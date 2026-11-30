import { z } from 'zod'

/**
 * The column sizes of Parish.Meeting and Parish.MeetingActionItem (script 086) and the rules of the API validators (`MeetingLimits`, `MeetingBaseDTOValidator`);
 * the API is authoritative. The agenda, the proceedings and the remarks are nvarchar(max) columns bounded by the request rule.
 */
export const MEETING_FIELD_LIMITS = Object.freeze({ name: 100, venue: 100, attendeesDigits: 4, text: 20000, actionItem: 100, actionItemsMax: 50 } as const)

/** The attachment rules of the API (`MeetingAttachmentDTOValidator`, the legacy form): PDF files only, each at most 3 MB, at most 5 per meeting. */
export const MEETING_FILE_LIMITS = Object.freeze({ maxSizeMb: 3, extensions: ['pdf'], maxCount: 5 } as const)

/** The texts of the form rules (the same as the API validators, `ParishMessages`). */
export const MEETING_MESSAGES = Object.freeze({
  nameRequired: 'Meeting Name Is Required.',
  nameTooLong: 'Meeting Name Must Be 100 Characters Or Fewer.',
  venueTooLong: 'Venue Must Be 100 Characters Or Fewer.',
  attendeesRequired: 'Attendees Is Required.',
  attendeesInvalid: 'Attendees Must Be A Number From 0 To 9999.',
  startRequired: 'Start Date And Time Is Required.',
  endRequired: 'End Date And Time Is Required.',
  endBeforeStart: 'End Date And Time Cannot Be Before The Start Date And Time.',
  agendaTooLong: 'Agenda Must Be 20000 Characters Or Fewer.',
  proceedingsTooLong: 'Proceedings Must Be 20000 Characters Or Fewer.',
  remarksTooLong: 'Remarks Must Be 20000 Characters Or Fewer.',
  actionItemsTooMany: 'At Most 50 Action Items Can Be Added.',
  actionItemRequired: 'Action Item Is Required.',
  actionItemTooLong: 'Action Item Must Be 100 Characters Or Fewer.',
  responsibleRequired: 'Responsible Person Is Required.',
  deadlineRequired: 'Deadline Is Required.',
  beforeEstablishment: 'The Meeting Cannot Start Before The Establishment Date.',
  attachmentsTooMany: 'A Meeting Can Have At Most 5 PDF Files.',
} as const)

const WHOLE = /^\d{1,4}$/

const text = (max: number, message: string) => z.string().trim().max(max, message)

/** The schema of one action item row (the legacy "Please fill the all fields" rule, with the API texts). */
export const actionItemRowSchema = () =>
  z.object({
    item: text(MEETING_FIELD_LIMITS.actionItem, MEETING_MESSAGES.actionItemTooLong).min(1, MEETING_MESSAGES.actionItemRequired),
    responsibleMinistryMemberId: z.string().min(1, MEETING_MESSAGES.responsibleRequired),
    responsibleName: z.string(),
    deadline: z.string().min(1, MEETING_MESSAGES.deadlineRequired),
  })

/**
 * The schema of the meeting form: a preview of the API validator with the same texts; `establishedOn` (`yyyy-MM-dd`) is the ministry's date the start cannot
 * precede. The server checks again, and also that each responsible person is an active member of the ministry and that the name is free in the ministry.
 */
export const meetingSchema = (establishedOn: string) =>
  z
    .object({
      name: text(MEETING_FIELD_LIMITS.name, MEETING_MESSAGES.nameTooLong).min(1, MEETING_MESSAGES.nameRequired),
      venue: text(MEETING_FIELD_LIMITS.venue, MEETING_MESSAGES.venueTooLong),
      attendees: z.string().trim().min(1, MEETING_MESSAGES.attendeesRequired).refine((value) => WHOLE.test(value), MEETING_MESSAGES.attendeesInvalid),
      startsAt: z.string().min(1, MEETING_MESSAGES.startRequired),
      endsAt: z.string().min(1, MEETING_MESSAGES.endRequired),
      agenda: text(MEETING_FIELD_LIMITS.text, MEETING_MESSAGES.agendaTooLong),
      proceedings: text(MEETING_FIELD_LIMITS.text, MEETING_MESSAGES.proceedingsTooLong),
      remarks: text(MEETING_FIELD_LIMITS.text, MEETING_MESSAGES.remarksTooLong),
      actionItems: z.array(actionItemRowSchema()).max(MEETING_FIELD_LIMITS.actionItemsMax, MEETING_MESSAGES.actionItemsTooMany),
    })
    .superRefine((v, ctx) => {
      if (establishedOn !== '' && v.startsAt !== '' && v.startsAt.slice(0, establishedOn.length) < establishedOn) {
        ctx.addIssue({ code: 'custom', path: ['startsAt'], message: MEETING_MESSAGES.beforeEstablishment })
      }
      if (v.startsAt !== '' && v.endsAt !== '' && v.endsAt < v.startsAt) {
        ctx.addIssue({ code: 'custom', path: ['endsAt'], message: MEETING_MESSAGES.endBeforeStart })
      }
    })

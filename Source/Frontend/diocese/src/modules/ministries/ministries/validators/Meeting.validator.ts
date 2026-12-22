import { z } from 'zod'
import { hasMarkup } from '@app/utilities/richText'
import { isFutureIsoDate } from '@app/utilities/dateFormat'

/*
 * Form rules of the minutes of meeting screens (the Minutes Of Meeting tab of a council, commission, association or community): a preview of the API validators
 * (`MeetingBaseDTOValidator`, `MeetingActionItemDTOValidator`, `MeetingAttachmentDTOValidator`, authoritative) with the same limits (`MeetingLimits` and the
 * Diocese.MinutesOfMeeting column sizes). The legacy form took the attachments as any file; they are PDF files now. Whether the name is already used in the body, whether a
 * responsible person is an active member and whether the body is active is decided by the server.
 */

/** Column sizes of Diocese.MinutesOfMeeting and Diocese.MeetingActionItem, the item count of one save, and the rows of the responsible-person search. */
export const MEETING_FIELD_LIMITS = Object.freeze({
  name: 100,
  venue: 100,
  attendeesMax: 9999,
  text: 4000,
  item: 100,
  maxActionItems: 50,
  searchRows: 50,
} as const)

/** The attachment rules: PDF files only, at most 3,000,000 bytes each and at most 5 per meeting (the server checks the file's first bytes as well). */
export const MEETING_FILE_LIMITS = Object.freeze({ maxSizeMb: 3, maxBytes: 3000000, extensions: ['pdf'], maxFiles: 5 } as const)

/** The texts of the form rules: Title Case sentences that name the field, the same as the server's where it has one. */
export const MEETING_MESSAGES = Object.freeze({
  nameHasMarkup: 'Meeting Name Cannot Contain HTML Tags.',
  nameRequired: 'Meeting Name Is Required.',
  nameTooLong: 'Meeting Name Is Too Long.',
  venueTooLong: 'Venue Is Too Long.',
  attendeesRequired: 'Attendees Is Required.',
  attendeesInvalid: 'Attendees Must Be Between 0 And 9,999.',
  startRequired: 'Start Date And Time Are Required.',
  startInFuture: 'Start Date And Time Cannot Be In The Future.',
  startBeforeEstablished: 'Meeting Cannot Start Before The Establishment Date.',
  endRequired: 'End Date And Time Are Required.',
  endInFuture: 'End Date And Time Cannot Be In The Future.',
  endNotAfterStart: 'End Date And Time Must Be After The Start.',
  textTooLong: 'Agenda, Proceedings And Remarks Must Be At Most 4,000 Characters.',
  itemsTooMany: 'Too Many Action Items.',
  itemRequired: 'Action Item Text Is Required.',
  itemTooLong: 'Action Item Is Too Long.',
  responsibleRequired: 'Responsible Person Is Required For Every Action Item.',
  deadlineRequired: 'Deadline Is Required For Every Action Item.',
  deadlineBeforeMeeting: 'Every Deadline Must Be On Or After The Meeting Day.',
  fileNotPdf: 'Only PDF Files Are Accepted.',
  fileTooLarge: 'The File Must Be Smaller Than 3 MB.',
} as const)

const optionalText = (max: number, message: string) => z.string().trim().max(max, message)

const itemRowShape = z.object({ key: z.string(), item: z.string(), responsibleUserId: z.string(), responsibleName: z.string(), deadline: z.string() })

/**
 * The schema of the meeting form. `establishedOn` is the ministry's establishment date (`''` while it is not known): the meeting cannot start before it. The start and the end
 * are a date and a time each, neither in the future, the end after the start; every action item has its text, responsible person and a deadline on or after the meeting day.
 */
export const meetingSchema = (establishedOn: string) =>
  z
    .object({
      name: z.string().trim().min(1, MEETING_MESSAGES.nameRequired).max(MEETING_FIELD_LIMITS.name, MEETING_MESSAGES.nameTooLong).refine((value) => !hasMarkup(value), MEETING_MESSAGES.nameHasMarkup),
      venue: optionalText(MEETING_FIELD_LIMITS.venue, MEETING_MESSAGES.venueTooLong),
      attendees: z.number().optional().superRefine((value, ctx) => {
        if (value === undefined) ctx.addIssue({ code: 'custom', message: MEETING_MESSAGES.attendeesRequired })
        else if (!Number.isInteger(value) || value < 0 || value > MEETING_FIELD_LIMITS.attendeesMax) ctx.addIssue({ code: 'custom', message: MEETING_MESSAGES.attendeesInvalid })
      }),
      startDate: z.string().min(1, MEETING_MESSAGES.startRequired).refine((value) => !isFutureIsoDate(value), MEETING_MESSAGES.startInFuture),
      startTime: z.string().min(1, MEETING_MESSAGES.startRequired),
      endDate: z.string().min(1, MEETING_MESSAGES.endRequired).refine((value) => !isFutureIsoDate(value), MEETING_MESSAGES.endInFuture),
      endTime: z.string().min(1, MEETING_MESSAGES.endRequired),
      agenda: optionalText(MEETING_FIELD_LIMITS.text, MEETING_MESSAGES.textTooLong),
      proceedings: optionalText(MEETING_FIELD_LIMITS.text, MEETING_MESSAGES.textTooLong),
      remarks: optionalText(MEETING_FIELD_LIMITS.text, MEETING_MESSAGES.textTooLong),
      actionItems: z.array(itemRowShape).max(MEETING_FIELD_LIMITS.maxActionItems, MEETING_MESSAGES.itemsTooMany),
    })
    .superRefine((values, ctx) => {
      if (values.startDate !== '' && establishedOn !== '' && values.startDate < establishedOn) {
        ctx.addIssue({ code: 'custom', path: ['startDate'], message: MEETING_MESSAGES.startBeforeEstablished })
      }
      if (values.startDate !== '' && values.startTime !== '' && values.endDate !== '' && values.endTime !== '' && `${values.endDate}T${values.endTime}` <= `${values.startDate}T${values.startTime}`) {
        ctx.addIssue({ code: 'custom', path: ['endDate'], message: MEETING_MESSAGES.endNotAfterStart })
      }
      values.actionItems.forEach((row, index) => {
        if (values.startDate !== '' && row.deadline !== '' && row.deadline < values.startDate) {
          ctx.addIssue({ code: 'custom', path: ['actionItems', index], message: MEETING_MESSAGES.deadlineBeforeMeeting })
        }
      })
    })

/** The schema of the action item dialog: the text (100), the responsible person and the deadline are required; the deadline is on or after the meeting day `meetingDay` (`''` while unknown). */
export const actionItemSchema = (meetingDay: string) =>
  z
    .object({
      item: z.string().trim().min(1, MEETING_MESSAGES.itemRequired).max(MEETING_FIELD_LIMITS.item, MEETING_MESSAGES.itemTooLong),
      responsibleUserId: z.string().min(1, MEETING_MESSAGES.responsibleRequired),
      deadline: z.string().min(1, MEETING_MESSAGES.deadlineRequired),
    })
    .superRefine((values, ctx) => {
      if (values.deadline !== '' && meetingDay !== '' && values.deadline < meetingDay) {
        ctx.addIssue({ code: 'custom', path: ['deadline'], message: MEETING_MESSAGES.deadlineBeforeMeeting })
      }
    })

/** The first problem of an attachment file (`undefined` when it is acceptable): a PDF extension and at most 3 MB. The server also checks the file's first bytes. */
export const validateMeetingAttachment = (file: File): string | undefined => {
  if (!file.name.toLowerCase().endsWith('.pdf')) return MEETING_MESSAGES.fileNotPdf
  return file.size > MEETING_FILE_LIMITS.maxBytes ? MEETING_MESSAGES.fileTooLarge : undefined
}

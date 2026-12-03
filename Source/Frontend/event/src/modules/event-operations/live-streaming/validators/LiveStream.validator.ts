import { z } from 'zod'

/** The column sizes of Event.LiveStream (`LiveStreamLimits` of the Event API); the API validator is authoritative. */
export const LIVE_STREAM_FIELD_LIMITS = Object.freeze({
  title: 100,
  description: 500,
  joinUrl: 500,
  meetingId: 50,
  passcode: 50,
  streamsMax: 50,
} as const)

/** The texts of the form rules: the same as the API validator (`LiveStreamDTOValidator`) and its result codes. */
export const LIVE_STREAM_MESSAGES = Object.freeze({
  titleEmpty: 'Title is required.',
  titleRequired: 'Title is required and must be at most 100 characters.',
  descriptionTooLong: 'Description must be at most 500 characters.',
  joinUrlEmpty: 'Join link is required.',
  startDateEmpty: 'Start date is required.',
  startTimeEmpty: 'Start time is required.',
  endDateEmpty: 'End date is required.',
  endTimeEmpty: 'End time is required.',
  joinUrlInvalid: 'Join link must be an HTTPS address of at most 500 characters.',
  meetingTooLong: 'Meeting id and passcode must be at most 50 characters.',
  timesInvalid: 'Start and end are required and the end must be after the start.',
} as const)

const DATE_PATTERN = /^\d{4}-\d{2}-\d{2}$/
const TIME_PATTERN = /^([01]\d|2[0-3]):[0-5]\d$/
const HTTPS_PATTERN = /^https:\/\/\S+$/i

/** True when the date is `yyyy-MM-dd` and the time `HH:mm`. */
const isMoment = (date: string, time: string): boolean => DATE_PATTERN.test(date) && TIME_PATTERN.test(time)

/** The moment as one text that sorts like time (`2026-11-20T09:00`), for comparing a start with an end. */
const momentKey = (date: string, time: string): string => `${date}T${time}`

/**
 * Form rules of the live stream form, a preview of the API validator with the same texts: the title, the description, an https join link, the meeting id
 * and the passcode, and the start and end (local to the event) with the end after the start. The API also checks that the stream is within the event, that
 * the event is online and the limit of 50 streams.
 */
export const liveStreamSchema = z
  .object({
    title: z.string().trim().min(1, LIVE_STREAM_MESSAGES.titleEmpty).max(LIVE_STREAM_FIELD_LIMITS.title, LIVE_STREAM_MESSAGES.titleRequired),
    description: z.string().max(LIVE_STREAM_FIELD_LIMITS.description, LIVE_STREAM_MESSAGES.descriptionTooLong),
    joinUrl: z.string().trim().min(1, LIVE_STREAM_MESSAGES.joinUrlEmpty).max(LIVE_STREAM_FIELD_LIMITS.joinUrl, LIVE_STREAM_MESSAGES.joinUrlInvalid).regex(HTTPS_PATTERN, LIVE_STREAM_MESSAGES.joinUrlInvalid),
    meetingId: z.string().max(LIVE_STREAM_FIELD_LIMITS.meetingId, LIVE_STREAM_MESSAGES.meetingTooLong),
    passcode: z.string().max(LIVE_STREAM_FIELD_LIMITS.passcode, LIVE_STREAM_MESSAGES.meetingTooLong),
    startDate: z.string(),
    startTime: z.string(),
    endDate: z.string(),
    endTime: z.string(),
  })
  .superRefine((v, ctx) => {
    if (v.startDate === '') ctx.addIssue({ code: 'custom', path: ['startDate'], message: LIVE_STREAM_MESSAGES.startDateEmpty })
    if (v.startTime === '') ctx.addIssue({ code: 'custom', path: ['startTime'], message: LIVE_STREAM_MESSAGES.startTimeEmpty })
    if (v.endDate === '') ctx.addIssue({ code: 'custom', path: ['endDate'], message: LIVE_STREAM_MESSAGES.endDateEmpty })
    if (v.endTime === '') ctx.addIssue({ code: 'custom', path: ['endTime'], message: LIVE_STREAM_MESSAGES.endTimeEmpty })
    const startEmpty = v.startDate === '' || v.startTime === ''
    const endEmpty = v.endDate === '' || v.endTime === ''
    if (!startEmpty && !isMoment(v.startDate, v.startTime)) ctx.addIssue({ code: 'custom', path: ['startDate'], message: LIVE_STREAM_MESSAGES.timesInvalid })
    if (endEmpty) return
    if (!isMoment(v.endDate, v.endTime)) {
      ctx.addIssue({ code: 'custom', path: ['endDate'], message: LIVE_STREAM_MESSAGES.timesInvalid })
      return
    }
    if (isMoment(v.startDate, v.startTime) && momentKey(v.endDate, v.endTime) <= momentKey(v.startDate, v.startTime)) {
      ctx.addIssue({ code: 'custom', path: ['endTime'], message: LIVE_STREAM_MESSAGES.timesInvalid })
    }
  })

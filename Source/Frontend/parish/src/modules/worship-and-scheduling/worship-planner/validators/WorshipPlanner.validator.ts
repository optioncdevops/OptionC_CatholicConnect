import { z } from 'zod'

/** The column sizes of script 091 and the rules of `WorshipPlannerValidators` (`WorshipPlannerLimits`); the API is authoritative. */
export const WORSHIP_FIELD_LIMITS = Object.freeze({
  serviceTitle: 50, place: 50, scheduleMemo: 20000, itemTitle: 100, duration: 50, orderNoDigits: 3, ledBy: 100, songsMax: 20, rehearsalTitle: 100,
  description: 500, teamName: 100, membersMax: 100, roleName: 50, officeTimingsMax: 21,
} as const)

/** The week days of an office period (`Parish.MassDay` 1 to 7, the ids of the API). */
export const OFFICE_DAY_OPTIONS = Object.freeze([
  { value: '1', label: 'Monday' }, { value: '2', label: 'Tuesday' }, { value: '3', label: 'Wednesday' }, { value: '4', label: 'Thursday' },
  { value: '5', label: 'Friday' }, { value: '6', label: 'Saturday' }, { value: '7', label: 'Sunday' },
] as const)

/** The statuses of a schedule item (`StatusId` 1 to 4). */
export const WORSHIP_ITEM_STATUS_OPTIONS = Object.freeze([
  { value: '1', label: 'Active' }, { value: '2', label: 'In Progress' }, { value: '3', label: 'Completed' }, { value: '4', label: 'Cancelled' },
] as const)

/** The statuses of a rehearsal (`StatusId` 1 to 4). */
export const REHEARSAL_STATUS_OPTIONS = Object.freeze([
  { value: '1', label: 'Not Started' }, { value: '2', label: 'In Progress' }, { value: '3', label: 'Completed' }, { value: '4', label: 'Cancelled' },
] as const)

/** The statuses of a team member. */
export const WORSHIP_MEMBER_STATUS_OPTIONS = Object.freeze([{ value: 'active', label: 'Active' }, { value: 'inactive', label: 'Inactive' }] as const)

/** The texts of the form rules (the same as the API validators). */
export const WORSHIP_MESSAGES = Object.freeze({
  serviceTitleRequired: 'Service Title Is Required.',
  serviceTitleTooLong: 'Service Title Must Be 50 Characters Or Fewer.',
  serviceDateRequired: 'Date Of Service Is Required.',
  startRequired: 'Start Time Is Required.',
  endRequired: 'End Time Is Required.',
  endAfterStart: 'End Time Must Be After Start Time.',
  placeRequired: 'Place Is Required.',
  placeTooLong: 'Place Must Be 50 Characters Or Fewer.',
  scheduleMemoTooLong: 'Worship Schedule Must Be 20000 Characters Or Fewer.',
  itemTitleRequired: 'Title Is Required.',
  itemTitleTooLong: 'Title Must Be 100 Characters Or Fewer.',
  durationRequired: 'Duration Is Required.',
  durationTooLong: 'Duration Must Be 50 Characters Or Fewer.',
  orderNoRequired: 'Order No Is Required.',
  orderNoInvalid: 'Order No Must Be Between 1 And 999.',
  teamRequired: 'Team Is Required.',
  ledByRequired: 'Led By Is Required.',
  ledByTooLong: 'Led By Must Be 100 Characters Or Fewer.',
  statusRequired: 'Status Is Required.',
  songsTooMany: 'At Most 20 Songs Can Be Chosen.',
  scheduleRequired: 'Schedule Is Required.',
  rehearsalDateRequired: 'Rehearsal Date Is Required.',
  descriptionTooLong: 'Description Must Be 500 Characters Or Fewer.',
  teamNameRequired: 'Team Name Is Required.',
  teamNameTooLong: 'Team Name Must Be 100 Characters Or Fewer.',
  membersTooMany: 'At Most 100 Members Can Be Added.',
  memberRequired: 'Name Is Required.',
  memberDuplicate: 'This Person Is Already A Member Of The Team.',
  roleRequired: 'Role Is Required.',
  roleNameRequired: 'Role Is Required.',
  roleNameTooLong: 'Role Must Be 50 Characters Or Fewer.',
  officeTimingsTooMany: 'At Most 21 Office Timings Can Be Added.',
  officeDayRequired: 'Choose A Valid Day.',
  officeOpensRequired: 'Opening Time Is Required.',
  officeClosesRequired: 'Closing Time Is Required.',
  officeClosesAfterOpens: 'Closing Time Must Be After Opening Time.',
  officeOverlap: 'Office Timings Of The Same Day Must Not Overlap.',
} as const)

const ORDER_NO = /^\d{1,3}$/

const text = (max: number, message: string) => z.string().trim().max(max, message)
const required = (max: number, requiredMessage: string, tooLong: string) => text(max, tooLong).min(1, requiredMessage)

/** True when both times are given and the end is not after the start (`HH:mm` text compares in order). */
const endNotAfter = (start: string, end: string) => start !== '' && end !== '' && end <= start

/** The schema of the service form: a preview of the API validator with the same texts; the server also checks the title and the start per parish. */
export const worshipServiceSchema = z
  .object({
    title: required(WORSHIP_FIELD_LIMITS.serviceTitle, WORSHIP_MESSAGES.serviceTitleRequired, WORSHIP_MESSAGES.serviceTitleTooLong),
    serviceDate: z.string().min(1, WORSHIP_MESSAGES.serviceDateRequired),
    startsAt: z.string().min(1, WORSHIP_MESSAGES.startRequired),
    endsAt: z.string().min(1, WORSHIP_MESSAGES.endRequired),
    place: required(WORSHIP_FIELD_LIMITS.place, WORSHIP_MESSAGES.placeRequired, WORSHIP_MESSAGES.placeTooLong),
    scheduleMemo: z.string().max(WORSHIP_FIELD_LIMITS.scheduleMemo, WORSHIP_MESSAGES.scheduleMemoTooLong),
    isTemplate: z.boolean(),
  })
  .superRefine((v, ctx) => {
    if (endNotAfter(v.startsAt, v.endsAt)) ctx.addIssue({ code: 'custom', path: ['endsAt'], message: WORSHIP_MESSAGES.endAfterStart })
  })

const SETTING_PAIRS = [
  ['weekdayMassStartsAt', 'weekdayMassEndsAt'], ['weekdayRehearsalStartsAt', 'weekdayRehearsalEndsAt'],
  ['sundayMassStartsAt', 'sundayMassEndsAt'], ['sundayRehearsalStartsAt', 'sundayRehearsalEndsAt'],
  ['specialMassStartsAt', 'specialMassEndsAt'], ['specialRehearsalStartsAt', 'specialRehearsalEndsAt'],
] as const

/** The schema of the office period dialog: a day, both times, the closing after the opening. */
export const officeTimingRowSchema = z
  .object({
    dayId: z.string().min(1, WORSHIP_MESSAGES.officeDayRequired),
    dayName: z.string(),
    opensAt: z.string().min(1, WORSHIP_MESSAGES.officeOpensRequired),
    closesAt: z.string().min(1, WORSHIP_MESSAGES.officeClosesRequired),
  })
  .superRefine((v, ctx) => {
    if (endNotAfter(v.opensAt, v.closesAt)) ctx.addIssue({ code: 'custom', path: ['closesAt'], message: WORSHIP_MESSAGES.officeClosesAfterOpens })
  })

/** True when two periods of the same day overlap (`HH:mm` text compares in order; a closing may meet the next opening). */
export const officeTimingsOverlap = (rows: readonly { dayId: string; opensAt: string; closesAt: string }[]): boolean =>
  rows.some((a, i) => rows.some((b, j) => i !== j && a.dayId === b.dayId && b.opensAt < a.closesAt && a.opensAt < b.closesAt))

/** The schema of the settings form: every time optional; an end after its start when both are given; at most 21 office periods, none overlapping in a day. */
export const worshipSettingSchema = z
  .object({
    weekdayMassStartsAt: z.string(), weekdayMassEndsAt: z.string(), weekdayRehearsalStartsAt: z.string(), weekdayRehearsalEndsAt: z.string(),
    sundayMassStartsAt: z.string(), sundayMassEndsAt: z.string(), sundayRehearsalStartsAt: z.string(), sundayRehearsalEndsAt: z.string(),
    specialMassStartsAt: z.string(), specialMassEndsAt: z.string(), specialRehearsalStartsAt: z.string(), specialRehearsalEndsAt: z.string(),
    officeTimings: z.array(officeTimingRowSchema).max(WORSHIP_FIELD_LIMITS.officeTimingsMax, WORSHIP_MESSAGES.officeTimingsTooMany),
  })
  .superRefine((v, ctx) => {
    for (const [start, end] of SETTING_PAIRS) {
      if (endNotAfter(v[start], v[end])) ctx.addIssue({ code: 'custom', path: [end], message: WORSHIP_MESSAGES.endAfterStart })
    }
    if (officeTimingsOverlap(v.officeTimings)) ctx.addIssue({ code: 'custom', path: ['officeTimings'], message: WORSHIP_MESSAGES.officeOverlap })
  })

/** The schema of the item dialog. */
export const worshipItemSchema = z.object({
  title: required(WORSHIP_FIELD_LIMITS.itemTitle, WORSHIP_MESSAGES.itemTitleRequired, WORSHIP_MESSAGES.itemTitleTooLong),
  duration: required(WORSHIP_FIELD_LIMITS.duration, WORSHIP_MESSAGES.durationRequired, WORSHIP_MESSAGES.durationTooLong),
  orderNo: z.string().trim().min(1, WORSHIP_MESSAGES.orderNoRequired).regex(ORDER_NO, WORSHIP_MESSAGES.orderNoInvalid).refine((value) => value !== '0' && value !== '00' && value !== '000', WORSHIP_MESSAGES.orderNoInvalid),
  teamId: z.string().min(1, WORSHIP_MESSAGES.teamRequired),
  ledBy: required(WORSHIP_FIELD_LIMITS.ledBy, WORSHIP_MESSAGES.ledByRequired, WORSHIP_MESSAGES.ledByTooLong),
  statusId: z.string().min(1, WORSHIP_MESSAGES.statusRequired),
  songIds: z.array(z.string()).max(WORSHIP_FIELD_LIMITS.songsMax, WORSHIP_MESSAGES.songsTooMany),
})

/** The schema of the rehearsal dialog. */
export const rehearsalSchema = z
  .object({
    title: required(WORSHIP_FIELD_LIMITS.rehearsalTitle, WORSHIP_MESSAGES.itemTitleRequired, WORSHIP_MESSAGES.itemTitleTooLong),
    itemId: z.string().min(1, WORSHIP_MESSAGES.scheduleRequired),
    rehearsalDate: z.string().min(1, WORSHIP_MESSAGES.rehearsalDateRequired),
    startsAt: z.string(),
    endsAt: z.string(),
    statusId: z.string().min(1, WORSHIP_MESSAGES.statusRequired),
    description: text(WORSHIP_FIELD_LIMITS.description, WORSHIP_MESSAGES.descriptionTooLong),
  })
  .superRefine((v, ctx) => {
    if (endNotAfter(v.startsAt, v.endsAt)) ctx.addIssue({ code: 'custom', path: ['endsAt'], message: WORSHIP_MESSAGES.endAfterStart })
  })

/** The schema of one member row. */
export const worshipMemberRowSchema = z.object({
  userId: z.string().min(1, WORSHIP_MESSAGES.memberRequired),
  userName: z.string(),
  roleId: z.string().min(1, WORSHIP_MESSAGES.roleRequired),
  roleName: z.string(),
  status: z.string().min(1, WORSHIP_MESSAGES.statusRequired),
})

/** The schema of the member dialog: the row and, for an add, a person not yet in the team (`takenUserIds`). */
export const worshipMemberDialogSchema = (takenUserIds: string[]) =>
  worshipMemberRowSchema.extend({ loginRoleId: z.string() }).refine((v) => !takenUserIds.includes(v.userId), { path: ['userId'], message: WORSHIP_MESSAGES.memberDuplicate })

/** The schema of the team form. */
export const worshipTeamSchema = z.object({
  name: required(WORSHIP_FIELD_LIMITS.teamName, WORSHIP_MESSAGES.teamNameRequired, WORSHIP_MESSAGES.teamNameTooLong),
  description: text(WORSHIP_FIELD_LIMITS.description, WORSHIP_MESSAGES.descriptionTooLong),
  members: z.array(worshipMemberRowSchema).max(WORSHIP_FIELD_LIMITS.membersMax, WORSHIP_MESSAGES.membersTooMany),
})

/** The schema of the role dialog. */
export const worshipRoleSchema = z.object({
  name: required(WORSHIP_FIELD_LIMITS.roleName, WORSHIP_MESSAGES.roleNameRequired, WORSHIP_MESSAGES.roleNameTooLong),
})
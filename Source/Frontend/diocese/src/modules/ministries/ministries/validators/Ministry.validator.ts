import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'
import { containsHtmlTag, isNameText } from '@app/utilities/textRules'

/*
 * Form rules of the ministry screens (council, commissions, associations, communities): a preview of the API validators (`MinistryBaseDTOValidator`,
 * `MinistryMemberDTOValidator`, `AssociationProcessBaseDTOValidator`, all authoritative) with the same limits (`MinistryLimits` and the Diocese.Ministry column sizes). The
 * legacy form allowed 100 characters in the input but validated 50: the limit is 100 in both places now. Whether a name is already used, whether a person is an active
 * account of the diocese and whether a role is valid is decided by the server.
 */

/** Column sizes of Diocese.Ministry, Diocese.MinistryMember and Diocese.AssociationProcess, and the member count of one save. */
export const MINISTRY_FIELD_LIMITS = Object.freeze({
  name: 100,
  text: 500,
  processTitle: 150,
  processDescription: 4000,
  maxMembers: 200,
  searchRows: 50,
} as const)

/** The member status codes of the API: Active, Inactive, Exit (an exit date is present exactly with the Exit status). */
export const MINISTRY_MEMBER_STATUS = Object.freeze({ active: '1', inactive: '2', exit: '3' } as const)

/** The texts of the form rules: Title Case sentences that name the field, the same as the server's where it has one. */
export const MINISTRY_MESSAGES = Object.freeze({
  establishedRequired: 'Establishment Date Is Required.',
  establishedInFuture: 'Establishment Date Cannot Be In The Future.',
  statusRequired: 'Status Is Required.',
  visionTooLong: 'Vision Is Too Long.',
  visionHasHtml: 'Vision Must Not Contain HTML Tags.',
  missionTooLong: 'Mission Is Too Long.',
  missionHasHtml: 'Mission Must Not Contain HTML Tags.',
  descriptionTooLong: 'Description Is Too Long.',
  descriptionHasHtml: 'Description Must Not Contain HTML Tags.',
  membersTooMany: 'A Body Cannot Have More Than 200 Members.',
  memberRepeated: 'The Same Person Cannot Hold The Same Role Twice.',
  memberPersonRequired: 'Member Is Required.',
  memberRoleRequired: 'Role Is Required.',
  memberJoinedRequired: 'Date Of Joining Is Required.',
  memberJoinedInFuture: 'Date Of Joining Cannot Be In The Future.',
  memberJoinedBeforeEstablished: 'Date Of Joining Cannot Be Before The Establishment Date.',
  memberStatusRequired: 'Member Status Is Required.',
  memberExitRequired: 'Date Of Exit Is Required When The Status Is Exit.',
  memberExitInFuture: 'Date Of Exit Cannot Be In The Future.',
  memberExitBeforeJoining: 'Date Of Exit Cannot Be Before The Date Of Joining.',
  processTitleRequired: 'Title Is Required.',
  processTitleTooLong: 'Title Is Too Long.',
  processTitleHasHtml: 'Title Must Not Contain HTML Tags.',
  processDescriptionRequired: 'Description Is Required.',
  processDescriptionTooLong: 'Description Is Too Long.',
  processDescriptionHasHtml: 'Description Must Not Contain HTML Tags.',
} as const)

/** The name rules of a body, worded with the kind's label ("Council Name Is Required."). */
export const ministryNameMessages = (label: string) => Object.freeze({ required: `${label} Name Is Required.`, tooLong: `${label} Name Is Too Long.`, invalid: `${label} Name Must Start With A Letter And Contain Only Letters, Spaces, Periods, Apostrophes And Hyphens.` } as const)

const optionalText = (max: number, message: string, htmlMessage: string) => z.string().trim().max(max, message).refine((value) => !containsHtmlTag(value), htmlMessage)

const memberRowShape = z.object({
  key: z.string(),
  id: z.string(),
  userId: z.string(),
  personName: z.string(),
  managementRoleId: z.string(),
  managementRoleName: z.string(),
  dateFrom: z.string(),
  dateTo: z.string(),
  status: z.string(),
})

/** The key of a member for the repeat rule: one person in one role. */
const memberPair = (member: { userId: string; managementRoleId: string }) => `${member.userId}|${member.managementRoleId}`

/**
 * The schema of the ministry form (`label` is the kind's name for the messages). The member rows are checked again here (not only in their dialog) because the
 * establishment date can change after a member was added.
 */
export const ministrySchema = (label: string) => {
  const names = ministryNameMessages(label)
  return z
    .object({
      name: z.string().trim().min(1, names.required).max(MINISTRY_FIELD_LIMITS.name, names.tooLong).refine(isNameText, names.invalid),
      establishedOn: z.string().min(1, MINISTRY_MESSAGES.establishedRequired).refine((value) => !isFutureIsoDate(value), MINISTRY_MESSAGES.establishedInFuture),
      isActive: z.string().refine((value) => value === '1' || value === '0', MINISTRY_MESSAGES.statusRequired),
      vision: optionalText(MINISTRY_FIELD_LIMITS.text, MINISTRY_MESSAGES.visionTooLong, MINISTRY_MESSAGES.visionHasHtml),
      mission: optionalText(MINISTRY_FIELD_LIMITS.text, MINISTRY_MESSAGES.missionTooLong, MINISTRY_MESSAGES.missionHasHtml),
      description: optionalText(MINISTRY_FIELD_LIMITS.text, MINISTRY_MESSAGES.descriptionTooLong, MINISTRY_MESSAGES.descriptionHasHtml),
      allowPriestNun: z.boolean(),
      allowStaff: z.boolean(),
      members: z.array(memberRowShape).max(MINISTRY_FIELD_LIMITS.maxMembers, MINISTRY_MESSAGES.membersTooMany),
    })
    .superRefine((values, ctx) => {
      const seen = new Set<string>()
      values.members.forEach((member, index) => {
        const pair = memberPair(member)
        if (seen.has(pair)) ctx.addIssue({ code: 'custom', path: ['members', index], message: MINISTRY_MESSAGES.memberRepeated })
        seen.add(pair)
        if (values.establishedOn !== '' && member.dateFrom !== '' && member.dateFrom < values.establishedOn) {
          ctx.addIssue({ code: 'custom', path: ['members', index], message: MINISTRY_MESSAGES.memberJoinedBeforeEstablished })
        }
      })
    })
}

/**
 * The schema of the member dialog: the person, the role, the date of joining (not in the future, not before the establishment date `establishedOn`) and the status are
 * required; the exit date is required with the Exit status, not in the future and not before the date of joining.
 */
export const memberRowSchema = (establishedOn: string) =>
  z
    .object({
      userId: z.string().min(1, MINISTRY_MESSAGES.memberPersonRequired),
      managementRoleId: z.string().min(1, MINISTRY_MESSAGES.memberRoleRequired),
      dateFrom: z.string().min(1, MINISTRY_MESSAGES.memberJoinedRequired).refine((value) => !isFutureIsoDate(value), MINISTRY_MESSAGES.memberJoinedInFuture),
      status: z.string().refine((value) => value === '1' || value === '2' || value === '3', MINISTRY_MESSAGES.memberStatusRequired),
      dateTo: z.string(),
    })
    .superRefine((values, ctx) => {
      if (values.dateFrom !== '' && establishedOn !== '' && values.dateFrom < establishedOn) {
        ctx.addIssue({ code: 'custom', path: ['dateFrom'], message: MINISTRY_MESSAGES.memberJoinedBeforeEstablished })
      }
      if (values.status !== MINISTRY_MEMBER_STATUS.exit) return
      if (values.dateTo === '') ctx.addIssue({ code: 'custom', path: ['dateTo'], message: MINISTRY_MESSAGES.memberExitRequired })
      else if (isFutureIsoDate(values.dateTo)) ctx.addIssue({ code: 'custom', path: ['dateTo'], message: MINISTRY_MESSAGES.memberExitInFuture })
      else if (values.dateFrom !== '' && values.dateTo < values.dateFrom) ctx.addIssue({ code: 'custom', path: ['dateTo'], message: MINISTRY_MESSAGES.memberExitBeforeJoining })
    })

/** The schema of the association process dialog: the title (150) and the description (4,000) are required. */
export const processSchema = z.object({
  title: z.string().trim().min(1, MINISTRY_MESSAGES.processTitleRequired).max(MINISTRY_FIELD_LIMITS.processTitle, MINISTRY_MESSAGES.processTitleTooLong).refine((value) => !containsHtmlTag(value), MINISTRY_MESSAGES.processTitleHasHtml),
  description: z.string().trim().min(1, MINISTRY_MESSAGES.processDescriptionRequired).max(MINISTRY_FIELD_LIMITS.processDescription, MINISTRY_MESSAGES.processDescriptionTooLong).refine((value) => !containsHtmlTag(value), MINISTRY_MESSAGES.processDescriptionHasHtml),
})

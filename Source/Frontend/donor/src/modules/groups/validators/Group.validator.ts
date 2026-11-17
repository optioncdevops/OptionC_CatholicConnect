import { z } from 'zod'

/** Column sizes of Donor.GroupsDetails (GroupName varchar(100), Purpose varchar(1000)) and Donor.DonorGroupMembers.Email varchar(50), and the
 * invitation batch of the API (`GroupLimits`); the API validator is authoritative. */
export const GROUP_FIELD_LIMITS = Object.freeze({
  groupName: 100,
  purpose: 1000,
  email: 50,
  inviteMax: 50,
} as const)

/** The relation types a family group member may have (legacy: only Mother 101 and Father 102 exist). */
export const GROUP_RELATION_IDS = Object.freeze([101, 102] as const)

/** The group types of the form (legacy radio: Family Group, the default, or Friends Group). */
export const GROUP_TYPES = Object.freeze({ family: 'family', friends: 'friends' } as const)

/** The texts of the forms: the API's own texts, Title Case sentences that name the field. */
export const GROUP_MESSAGES = Object.freeze({
  groupTypeRequired: 'Group Type Is Required.',
  groupNameRequired: 'Group Name Is Required.',
  groupNameTooLong: `Group Name Must Be At Most ${String(GROUP_FIELD_LIMITS.groupName)} Characters.`,
  purposeRequired: 'Purpose Is Required.',
  purposeTooLong: `Purpose Must Be At Most ${String(GROUP_FIELD_LIMITS.purpose)} Characters.`,
  emailsRequired: 'Enter At Least One Email Address.',
  emailsTooMany: `At Most ${String(GROUP_FIELD_LIMITS.inviteMax)} Email Addresses Can Be Invited At Once.`,
  emailInvalid: 'Enter A Valid Email Address.',
  emailTooLong: `Email Must Be At Most ${String(GROUP_FIELD_LIMITS.email)} Characters.`,
  relationTypeInvalid: 'Select A Valid Relation Type.',
} as const)

/** True when the relation type id is one the API accepts (or none). */
export const isGroupRelationType = (id: number | null): boolean => id === null || GROUP_RELATION_IDS.some((allowed) => allowed === id)

/** The schema of Add / Edit Group (legacy my-group.js): the type on add, name and purpose required. */
export const groupSchema = z.object({
  groupType: z.string().refine((value) => value === GROUP_TYPES.family || value === GROUP_TYPES.friends, GROUP_MESSAGES.groupTypeRequired),
  groupName: z.string().trim().min(1, GROUP_MESSAGES.groupNameRequired).max(GROUP_FIELD_LIMITS.groupName, GROUP_MESSAGES.groupNameTooLong),
  purpose: z.string().trim().min(1, GROUP_MESSAGES.purposeRequired).max(GROUP_FIELD_LIMITS.purpose, GROUP_MESSAGES.purposeTooLong),
})

/** The schema of the invite form (legacy validateMultipleMailId): 1 to 50 valid e-mails of at most 50 characters. */
export const groupInviteSchema = z
  .object({ emails: z.array(z.string()) })
  .superRefine((values, ctx) => {
    if (values.emails.length === 0) ctx.addIssue({ code: 'custom', path: ['emails'], message: GROUP_MESSAGES.emailsRequired })
    else if (values.emails.length > GROUP_FIELD_LIMITS.inviteMax) ctx.addIssue({ code: 'custom', path: ['emails'], message: GROUP_MESSAGES.emailsTooMany })
    else if (values.emails.some((email) => email.length > GROUP_FIELD_LIMITS.email)) ctx.addIssue({ code: 'custom', path: ['emails'], message: GROUP_MESSAGES.emailTooLong })
    else if (values.emails.some((email) => !z.email().safeParse(email).success)) ctx.addIssue({ code: 'custom', path: ['emails'], message: GROUP_MESSAGES.emailInvalid })
  })

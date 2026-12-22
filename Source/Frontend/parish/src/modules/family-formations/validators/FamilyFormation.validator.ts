import { z } from 'zod'
import { isoDatePart, todayIsoDate } from '@app/utilities/dateFormat'
import type { FamilyFormationFormValues, FamilyFormationMemberFormRow } from '../types/FamilyFormation.types'

/**
 * The column sizes of Parish.FamilyFormationRequest and Parish.Family (`FamilyFormationLimits`, `FamilyLimits`), the most members of a request (script 895)
 * and the page size of the pickers; the API is authoritative.
 */
export const FAMILY_FORMATION_LIMITS = Object.freeze({ name: 100, email: 255, address: 255, city: 100, zip: 10, familyCode: 20, remarks: 500, note: 500, membersMax: 20, pickerPageSize: 20 } as const)

/** The United States is country 1 in the API; its zip code is `12345` or `12345-6789` (other countries: free text). */
const UNITED_STATES_ID = '1'
const UNITED_STATES_ZIP = /^\d{5}(-\d{4})?$/

/** A US phone number as the form shapes it while it is typed: exactly ten digits as `(999) 999-9999`. */
const PHONE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/

/** The texts of the form rules (the same as the API validators, `ParishMessages`). */
export const FAMILY_FORMATION_MESSAGES = Object.freeze({
  membersRequired: 'Add At Least One Member To The New Family.',
  tooManyMembers: 'A New Family Can Have At Most 20 Members.',
  memberRequired: 'Member Is Required.',
  sameMember: 'Each Member Can Be Added Only Once.',
  relationshipRequired: 'Relationship Is Required.',
  headRequired: 'Head Of Family Must Be One Of The Members.',
  headNotAdult: 'The Head Of Family Must Be 18 Or Above.',
  headNotEligible: 'The Relationship Of The Head Of Family Cannot Head A Family.',
  partnerParishRequired: 'Parish Is Required.',
  partnerParishChanged: 'Every Member Of Another Parish Must Be Of The Selected Other Parish.',
  nameRequired: 'Family Name Is Required.',
  nameTooLong: 'Family Name Must Be 100 Characters Or Fewer.',
  homePhoneRequired: 'Home Phone Is Required.',
  homePhoneInvalid: 'Enter A Home Phone As (999) 999-9999.',
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Enter A Valid Email Address.',
  address1Required: 'Address Line 1 Is Required.',
  addressTooLong: 'An Address Line Must Be 255 Characters Or Fewer.',
  cityRequired: 'City Is Required.',
  cityTooLong: 'City Must Be 100 Characters Or Fewer.',
  countryRequired: 'Country Is Required.',
  stateRequired: 'State Is Required For The Selected Country.',
  zipRequired: 'Zip Code Is Required.',
  zipTooLong: 'Zip Code Must Be 10 Characters Or Fewer.',
  zipInvalidUnitedStates: 'Zip Code Must Be 5 Digits Or In The Format Of ZIP+4.',
  proposedDatePast: 'Proposed Effective Date Cannot Be In The Past.',
  remarksTooLong: 'Remarks Must Be 500 Characters Or Fewer.',
  noteRequired: 'Reason Is Required.',
  noteTooLong: 'Note Must Be 500 Characters Or Fewer.',
  familyCodeRequired: 'Family Code Is Required: This Parish Uses Manual Family Codes.',
  familyCodeTooLong: 'Family Code Must Be 20 Characters Or Fewer.',
} as const)

/** What the form rules need beyond the fields: the head-eligible relationships and the countries with states. */
export interface FamilyFormationRuleContext {
  isHeadEligible: (relationshipId: string) => boolean
  stateRequired: (countryId: string) => boolean
}

/** One added member (the grid row); the API checks the member, the parish and the relationship again. */
const memberRowSchema = z.object({
  memberId: z.string().min(1, FAMILY_FORMATION_MESSAGES.memberRequired),
  relationshipTypeId: z.string().min(1, FAMILY_FORMATION_MESSAGES.relationshipRequired),
  relationshipName: z.string(),
  fullName: z.string(),
  label: z.string(),
  place: z.enum(['mine', 'partner']),
  parishId: z.string(),
  parishName: z.string(),
  isAdult: z.boolean(),
})

/** The schema of the request form; the server checks the members, the parishes, the relationships, the head and the destination again. */
export const familyFormationSchema = (rules: FamilyFormationRuleContext) =>
  z
    .object({
      partnerParishId: z.string(),
      pickPlace: z.enum(['mine', 'partner']),
      pickMemberId: z.string(),
      pickRelationshipTypeId: z.string(),
      members: z.array(memberRowSchema).min(1, FAMILY_FORMATION_MESSAGES.membersRequired).max(FAMILY_FORMATION_LIMITS.membersMax, FAMILY_FORMATION_MESSAGES.tooManyMembers)
        .refine((rows) => new Set(rows.map((row) => row.memberId)).size === rows.length, FAMILY_FORMATION_MESSAGES.sameMember),
      headMemberId: z.string().min(1, FAMILY_FORMATION_MESSAGES.headRequired),
      destination: z.enum(['mine', 'partner']),
      familyName: z.string().trim().min(1, FAMILY_FORMATION_MESSAGES.nameRequired).max(FAMILY_FORMATION_LIMITS.name, FAMILY_FORMATION_MESSAGES.nameTooLong),
      homePhone: z.string().trim().min(1, FAMILY_FORMATION_MESSAGES.homePhoneRequired).refine((value) => PHONE_PATTERN.test(value), FAMILY_FORMATION_MESSAGES.homePhoneInvalid),
      email: z.string().trim().min(1, FAMILY_FORMATION_MESSAGES.emailRequired).max(FAMILY_FORMATION_LIMITS.email, FAMILY_FORMATION_MESSAGES.emailInvalid).pipe(z.email(FAMILY_FORMATION_MESSAGES.emailInvalid)),
      addressLine1: z.string().trim().min(1, FAMILY_FORMATION_MESSAGES.address1Required).max(FAMILY_FORMATION_LIMITS.address, FAMILY_FORMATION_MESSAGES.addressTooLong),
      addressLine2: z.string().trim().max(FAMILY_FORMATION_LIMITS.address, FAMILY_FORMATION_MESSAGES.addressTooLong),
      city: z.string().trim().min(1, FAMILY_FORMATION_MESSAGES.cityRequired).max(FAMILY_FORMATION_LIMITS.city, FAMILY_FORMATION_MESSAGES.cityTooLong),
      countryId: z.string().min(1, FAMILY_FORMATION_MESSAGES.countryRequired),
      stateId: z.string(),
      zipCode: z.string().trim().min(1, FAMILY_FORMATION_MESSAGES.zipRequired).max(FAMILY_FORMATION_LIMITS.zip, FAMILY_FORMATION_MESSAGES.zipTooLong),
      proposedOn: z.string().refine((value) => value === '' || isoDatePart(value) >= todayIsoDate(), FAMILY_FORMATION_MESSAGES.proposedDatePast),
      remarks: z.string().max(FAMILY_FORMATION_LIMITS.remarks, FAMILY_FORMATION_MESSAGES.remarksTooLong),
    })
    .superRefine((v, ctx) => {
      if (v.members.some((row) => row.place === 'partner' && row.parishId !== v.partnerParishId)) ctx.addIssue({ code: 'custom', path: ['partnerParishId'], message: FAMILY_FORMATION_MESSAGES.partnerParishChanged })
      const head = v.members.find((row) => row.memberId === v.headMemberId)
      if (v.headMemberId !== '' && head === undefined) ctx.addIssue({ code: 'custom', path: ['headMemberId'], message: FAMILY_FORMATION_MESSAGES.headRequired })
      else if (head !== undefined && !head.isAdult) ctx.addIssue({ code: 'custom', path: ['headMemberId'], message: FAMILY_FORMATION_MESSAGES.headNotAdult })
      else if (head !== undefined && !rules.isHeadEligible(head.relationshipTypeId)) ctx.addIssue({ code: 'custom', path: ['headMemberId'], message: FAMILY_FORMATION_MESSAGES.headNotEligible })
      if (v.countryId !== '' && rules.stateRequired(v.countryId) && v.stateId === '') ctx.addIssue({ code: 'custom', path: ['stateId'], message: FAMILY_FORMATION_MESSAGES.stateRequired })
      if (v.countryId === UNITED_STATES_ID && v.zipCode.trim() !== '' && !UNITED_STATES_ZIP.test(v.zipCode.trim())) ctx.addIssue({ code: 'custom', path: ['zipCode'], message: FAMILY_FORMATION_MESSAGES.zipInvalidUnitedStates })
    })

/** The add-member row's problems, each with its field (an empty list when the member can be added): a member and a relationship, each member once, at most 20. */
export const familyFormationPickErrors = (
  v: Pick<FamilyFormationFormValues, 'pickMemberId' | 'pickRelationshipTypeId'>,
  members: readonly FamilyFormationMemberFormRow[],
): { field: 'pickMemberId' | 'pickRelationshipTypeId'; message: string }[] => [
  ...(v.pickMemberId === '' ? [{ field: 'pickMemberId' as const, message: FAMILY_FORMATION_MESSAGES.memberRequired }] : []),
  ...(v.pickMemberId !== '' && members.some((row) => row.memberId === v.pickMemberId) ? [{ field: 'pickMemberId' as const, message: FAMILY_FORMATION_MESSAGES.sameMember }] : []),
  ...(members.length >= FAMILY_FORMATION_LIMITS.membersMax ? [{ field: 'pickMemberId' as const, message: FAMILY_FORMATION_MESSAGES.tooManyMembers }] : []),
  ...(v.pickRelationshipTypeId === '' ? [{ field: 'pickRelationshipTypeId' as const, message: FAMILY_FORMATION_MESSAGES.relationshipRequired }] : []),
]

/** The schema of the decision dialog: the reason is required on a rejection; the family code when the destination uses manual codes. */
export const familyFormationDecisionSchema = (reasonRequired: boolean, familyCodeRequired: boolean) =>
  z.object({
    note: z.string().max(FAMILY_FORMATION_LIMITS.note, FAMILY_FORMATION_MESSAGES.noteTooLong)
      .refine((value) => !reasonRequired || value.trim().length > 0, FAMILY_FORMATION_MESSAGES.noteRequired),
    newFamilyCode: z.string().trim().max(FAMILY_FORMATION_LIMITS.familyCode, FAMILY_FORMATION_MESSAGES.familyCodeTooLong)
      .refine((value) => !familyCodeRequired || value.length > 0, FAMILY_FORMATION_MESSAGES.familyCodeRequired),
    householdId: z.string(),
  })

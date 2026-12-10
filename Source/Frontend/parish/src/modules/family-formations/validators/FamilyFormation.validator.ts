import { z } from 'zod'
import { isoDatePart, todayIsoDate } from '@app/utilities/dateFormat'

/** The column sizes of Parish.FamilyFormationRequest and Parish.Family (`FamilyFormationLimits`, `FamilyLimits`) and the page size of the pickers; the API is authoritative. */
export const FAMILY_FORMATION_LIMITS = Object.freeze({ name: 100, email: 255, address: 255, city: 100, zip: 10, memberCode: 20, familyCode: 20, remarks: 500, note: 500, pickerPageSize: 20 } as const)

/** The United States is country 1 in the API; its zip code is `12345` or `12345-6789` (other countries: free text). */
const UNITED_STATES_ID = '1'
const UNITED_STATES_ZIP = /^\d{5}(-\d{4})?$/

/** A US phone number as the form shapes it while it is typed: exactly ten digits as `(999) 999-9999`. */
const PHONE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/

/** The texts of the form rules (the same as the API validators, `ParishMessages`). */
export const FAMILY_FORMATION_MESSAGES = Object.freeze({
  firstMemberRequired: 'First Member Is Required.',
  secondMemberRequired: 'Second Member Is Required.',
  sameMember: 'The Two Members Must Be Different People.',
  sameFamily: 'The Two Members Belong To The Same Family.',
  relationshipRequired: 'Relationship Is Required.',
  headNotEligible: 'The Relationship Of The Head Of Family Cannot Head A Family.',
  partnerParishRequired: 'Parish Is Required.',
  partnerCodeRequired: 'Member Reference Is Required.',
  partnerCodeTooLong: 'Member Reference Must Be 20 Characters Or Fewer.',
  partnerDateOfBirthRequired: 'Date Of Birth Is Required.',
  partnerNotFound: 'Find The Second Member Before Saving.',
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
  familyCodeRequired: 'Family Id Is Required: This Parish Uses Manual Family Ids.',
  familyCodeTooLong: 'Family Id Must Be 20 Characters Or Fewer.',
} as const)

/** What the form rules need beyond the fields: the families of the chosen members, the found partner, the head-eligible relationships, the states. */
export interface FamilyFormationRuleContext {
  familyOf: (memberId: string) => number | undefined
  partnerFound: boolean
  isHeadEligible: (relationshipId: string) => boolean
  stateRequired: (countryId: string) => boolean
}

/** The schema of the request form; the server checks the members, the families, the relationships and the destination again. */
export const familyFormationSchema = (rules: FamilyFormationRuleContext) =>
  z
    .object({
      firstMemberId: z.string().min(1, FAMILY_FORMATION_MESSAGES.firstMemberRequired),
      partnerPlace: z.enum(['same', 'other']),
      secondMemberId: z.string(),
      partnerParishId: z.string(),
      partnerCode: z.string().trim().max(FAMILY_FORMATION_LIMITS.memberCode, FAMILY_FORMATION_MESSAGES.partnerCodeTooLong),
      partnerDateOfBirth: z.string(),
      firstRelationshipTypeId: z.string().min(1, FAMILY_FORMATION_MESSAGES.relationshipRequired),
      secondRelationshipTypeId: z.string().min(1, FAMILY_FORMATION_MESSAGES.relationshipRequired),
      head: z.enum(['first', 'second']),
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
      if (v.partnerPlace === 'same') {
        if (v.secondMemberId === '') ctx.addIssue({ code: 'custom', path: ['secondMemberId'], message: FAMILY_FORMATION_MESSAGES.secondMemberRequired })
        else if (v.secondMemberId === v.firstMemberId) ctx.addIssue({ code: 'custom', path: ['secondMemberId'], message: FAMILY_FORMATION_MESSAGES.sameMember })
        else if (rules.familyOf(v.firstMemberId) !== undefined && rules.familyOf(v.firstMemberId) === rules.familyOf(v.secondMemberId)) ctx.addIssue({ code: 'custom', path: ['secondMemberId'], message: FAMILY_FORMATION_MESSAGES.sameFamily })
      } else {
        if (v.partnerParishId === '') ctx.addIssue({ code: 'custom', path: ['partnerParishId'], message: FAMILY_FORMATION_MESSAGES.partnerParishRequired })
        if (v.partnerCode.trim() === '') ctx.addIssue({ code: 'custom', path: ['partnerCode'], message: FAMILY_FORMATION_MESSAGES.partnerCodeRequired })
        if (v.partnerDateOfBirth === '') ctx.addIssue({ code: 'custom', path: ['partnerDateOfBirth'], message: FAMILY_FORMATION_MESSAGES.partnerDateOfBirthRequired })
        if (!rules.partnerFound) ctx.addIssue({ code: 'custom', path: ['partnerCode'], message: FAMILY_FORMATION_MESSAGES.partnerNotFound })
      }
      const headRelationship = v.head === 'first' ? v.firstRelationshipTypeId : v.secondRelationshipTypeId
      if (headRelationship !== '' && !rules.isHeadEligible(headRelationship)) ctx.addIssue({ code: 'custom', path: [v.head === 'first' ? 'firstRelationshipTypeId' : 'secondRelationshipTypeId'], message: FAMILY_FORMATION_MESSAGES.headNotEligible })
      if (v.countryId !== '' && rules.stateRequired(v.countryId) && v.stateId === '') ctx.addIssue({ code: 'custom', path: ['stateId'], message: FAMILY_FORMATION_MESSAGES.stateRequired })
      if (v.countryId === UNITED_STATES_ID && v.zipCode.trim() !== '' && !UNITED_STATES_ZIP.test(v.zipCode.trim())) ctx.addIssue({ code: 'custom', path: ['zipCode'], message: FAMILY_FORMATION_MESSAGES.zipInvalidUnitedStates })
    })

/** The fields the partner lookup needs, with the message of each one that is missing (an empty list when the lookup can run). */
export const familyFormationLookupErrors = (v: { partnerParishId: string; partnerCode: string; partnerDateOfBirth: string }): { field: 'partnerParishId' | 'partnerCode' | 'partnerDateOfBirth'; message: string }[] => [
  ...(v.partnerParishId === '' ? [{ field: 'partnerParishId' as const, message: FAMILY_FORMATION_MESSAGES.partnerParishRequired }] : []),
  ...(v.partnerCode.trim() === '' ? [{ field: 'partnerCode' as const, message: FAMILY_FORMATION_MESSAGES.partnerCodeRequired }] : []),
  ...(v.partnerDateOfBirth === '' ? [{ field: 'partnerDateOfBirth' as const, message: FAMILY_FORMATION_MESSAGES.partnerDateOfBirthRequired }] : []),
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

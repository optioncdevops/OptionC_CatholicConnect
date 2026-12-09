import { z } from 'zod'

/** The column sizes of Parish.Household and the rules of the API validators (`HouseholdLimits`, `FamilyLimits` for the address); the API is authoritative. */
export const HOUSEHOLD_FIELD_LIMITS = Object.freeze({ name: 100, address: 255, city: 100, zip: 10, removeReason: 500, newHouseholdMaxFamilies: 20 } as const)

/** The page size of the families picker (a search narrows it). */
export const HOUSEHOLD_FAMILY_SEARCH_PAGE_SIZE = 20

/** The United States is country 1 in the API; its zip code is `12345` or `12345-6789` (other countries: free text). */
const UNITED_STATES_ID = '1'
const UNITED_STATES_ZIP = /^\d{5}(-\d{4})?$/

/** The texts of the form rules (the same as the API validators, `ParishMessages`). */
export const HOUSEHOLD_MESSAGES = Object.freeze({
  nameRequired: 'Household Name Is Required.',
  nameTooLong: 'Household Name Must Be 100 Characters Or Fewer.',
  address1Required: 'Address Line 1 Is Required.',
  addressTooLong: 'An Address Line Must Be 255 Characters Or Fewer.',
  cityRequired: 'City Is Required.',
  cityTooLong: 'City Must Be 100 Characters Or Fewer.',
  countryRequired: 'Country Is Required.',
  stateRequired: 'State Is Required For The Selected Country.',
  zipRequired: 'Zip Code Is Required.',
  zipTooLong: 'Zip Code Must Be 10 Characters Or Fewer.',
  zipInvalidUnitedStates: 'Zip Code Must Be 5 Digits Or In The Format Of ZIP+4.',
  familiesRequired: 'Select At Least One Family.',
  tooManyFamilies: 'A New Household Can Have At Most 20 Families.',
  headRequired: 'Head Of Household Is Required.',
  familyRequired: 'The Selected Family Is Not Valid.',
  removeReasonRequired: 'Reason Is Required.',
  removeReasonTooLong: 'Reason Must Be 500 Characters Or Fewer.',
} as const)

/**
 * The schema of the household form: a preview of the API validator with the same texts. `stateRequired(countryId)` says whether the chosen country has
 * states; `headRequired` is true on an add (the head of an existing household changes in its own dialog). The server checks everything again, and also
 * that the families are free and the head is eligible.
 */
export const householdSchema = (stateRequired: (countryId: string) => boolean, headRequired: boolean) =>
  z
    .object({
      name: z.string().trim().min(1, HOUSEHOLD_MESSAGES.nameRequired).max(HOUSEHOLD_FIELD_LIMITS.name, HOUSEHOLD_MESSAGES.nameTooLong),
      addressLine1: z.string().trim().min(1, HOUSEHOLD_MESSAGES.address1Required).max(HOUSEHOLD_FIELD_LIMITS.address, HOUSEHOLD_MESSAGES.addressTooLong),
      addressLine2: z.string().trim().max(HOUSEHOLD_FIELD_LIMITS.address, HOUSEHOLD_MESSAGES.addressTooLong),
      city: z.string().trim().min(1, HOUSEHOLD_MESSAGES.cityRequired).max(HOUSEHOLD_FIELD_LIMITS.city, HOUSEHOLD_MESSAGES.cityTooLong),
      countryId: z.string().min(1, HOUSEHOLD_MESSAGES.countryRequired),
      stateId: z.string(),
      zipCode: z.string().trim().min(1, HOUSEHOLD_MESSAGES.zipRequired).max(HOUSEHOLD_FIELD_LIMITS.zip, HOUSEHOLD_MESSAGES.zipTooLong),
      headMemberId: z.string(),
    })
    .superRefine((v, ctx) => {
      if (v.countryId !== '' && stateRequired(v.countryId) && v.stateId === '') ctx.addIssue({ code: 'custom', path: ['stateId'], message: HOUSEHOLD_MESSAGES.stateRequired })
      if (v.countryId === UNITED_STATES_ID && v.zipCode.trim() !== '' && !UNITED_STATES_ZIP.test(v.zipCode.trim())) ctx.addIssue({ code: 'custom', path: ['zipCode'], message: HOUSEHOLD_MESSAGES.zipInvalidUnitedStates })
      if (headRequired && v.headMemberId === '') ctx.addIssue({ code: 'custom', path: ['headMemberId'], message: HOUSEHOLD_MESSAGES.headRequired })
    })

/** The schema of the Associate Family dialog. */
export const householdAssociateSchema = () => z.object({ familyId: z.string().min(1, HOUSEHOLD_MESSAGES.familyRequired) })

/** The schema of the Remove Family Association dialog: the reason is required. */
export const householdRemoveSchema = () =>
  z.object({ reason: z.string().trim().min(1, HOUSEHOLD_MESSAGES.removeReasonRequired).max(HOUSEHOLD_FIELD_LIMITS.removeReason, HOUSEHOLD_MESSAGES.removeReasonTooLong) })

/** The schema of the Change Head Of Household dialog. */
export const householdHeadChangeSchema = () => z.object({ memberId: z.string().min(1, HOUSEHOLD_MESSAGES.headRequired) })

/** The family rule of a new household: at least one family and at most `newHouseholdMaxFamilies`; the message to show, or undefined when the choice is valid. */
export const householdFamiliesError = (familyIds: readonly number[]): string | undefined => {
  if (familyIds.length === 0) return HOUSEHOLD_MESSAGES.familiesRequired
  if (familyIds.length > HOUSEHOLD_FIELD_LIMITS.newHouseholdMaxFamilies) return HOUSEHOLD_MESSAGES.tooManyFamilies
  return undefined
}

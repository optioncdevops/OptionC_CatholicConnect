import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'

/** The column sizes of Parish.Registration and Parish.RegistrationMember (the family and member columns of phase 3; `FamilyLimits`, `MemberLimits`); the API validators are authoritative. */
export const REGISTRATION_FIELD_LIMITS = Object.freeze({ name: 100, phone: 20, phoneMinDigits: 10, email: 255, address: 255, city: 100, zip: 10, maxPeople: 50, annualIncomeMax: 999_999_999_999.99 } as const)

/** The United States is country 1 in the API; its zip code is `12345` or `12345-6789` (other countries: free text). */
export const REGISTRATION_UNITED_STATES_ID = '1'

/** The texts of the form rules (the same as the API validators, `ParishMessages`). */
export const REGISTRATION_MESSAGES = Object.freeze({
  nameRequired: 'Family Name Is Required.',
  nameTooLong: 'Family Name Must Be 100 Characters Or Fewer.',
  homePhoneRequired: 'Home Phone Is Required.',
  homePhoneInvalid: 'Enter A Valid Home Phone With At Least 10 Digits.',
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
  firstNameRequired: 'First Name Is Required.',
  lastNameRequired: 'Last Name Is Required.',
  personNameTooLong: 'A Name Must Be 100 Characters Or Fewer.',
  dateOfBirthRequired: 'Date Of Birth Is Required.',
  dateOfBirthInFuture: 'Date Of Birth Cannot Be In The Future.',
  genderRequired: 'Gender Is Required.',
  ethnicityRequired: 'Ethnicity Is Required.',
  relationshipRequired: 'Relationship Is Required.',
  mobileRequired: 'Mobile Number Is Required.',
  mobileInvalid: 'Enter A Valid Mobile Number With At Least 10 Digits.',
  bloodGroupRequired: 'Blood Group Is Required.',
  oneHeadOnly: 'Choose At Most One Head Of The Family.',
  noMember: 'Add At Least One Member To The Family.',
  tooManyMembers: 'A New Family Can Have At Most 50 Members.',
  annualIncomeInvalid: 'Enter A Valid Annual Income.',
} as const)

const PHONE_PATTERN = /^[0-9+()\-.\s]+$/
const UNITED_STATES_ZIP = /^\d{5}(-\d{4})?$/

const digitsOf = (text: string): number => text.replace(/\D/g, '').length
const validPhone = (value: string): boolean => value.length <= REGISTRATION_FIELD_LIMITS.phone && PHONE_PATTERN.test(value) && digitsOf(value) >= REGISTRATION_FIELD_LIMITS.phoneMinDigits
const validEmail = (value: string): boolean => value.length <= REGISTRATION_FIELD_LIMITS.email && z.email().safeParse(value).success

/** The rule of the number of people of a family registration (at least one, at most fifty); the message, or undefined when it holds. */
export const familyPeopleError = (count: number): string | undefined => {
  if (count === 0) return REGISTRATION_MESSAGES.noMember
  return count > REGISTRATION_FIELD_LIMITS.maxPeople ? REGISTRATION_MESSAGES.tooManyMembers : undefined
}

/**
 * The schema of the family form: a preview of the API validator with the same texts. `stateRequired(countryId)` says whether the chosen country has states;
 * the mailing fields are checked only when the mailing address differs. The server checks everything again, and also that the e-mail is free.
 */
export const familyRegistrationSchema = (stateRequired: (countryId: string) => boolean) =>
  z
    .object({
      name: z.string().trim().min(1, REGISTRATION_MESSAGES.nameRequired).max(REGISTRATION_FIELD_LIMITS.name, REGISTRATION_MESSAGES.nameTooLong),
      homePhone: z.string().trim().min(1, REGISTRATION_MESSAGES.homePhoneRequired).refine(validPhone, REGISTRATION_MESSAGES.homePhoneInvalid),
      email: z.string().trim().min(1, REGISTRATION_MESSAGES.emailRequired).refine(validEmail, REGISTRATION_MESSAGES.emailInvalid),
      addressLine1: z.string().trim().min(1, REGISTRATION_MESSAGES.address1Required).max(REGISTRATION_FIELD_LIMITS.address, REGISTRATION_MESSAGES.addressTooLong),
      addressLine2: z.string().trim().max(REGISTRATION_FIELD_LIMITS.address, REGISTRATION_MESSAGES.addressTooLong),
      city: z.string().trim().min(1, REGISTRATION_MESSAGES.cityRequired).max(REGISTRATION_FIELD_LIMITS.city, REGISTRATION_MESSAGES.cityTooLong),
      countryId: z.string().min(1, REGISTRATION_MESSAGES.countryRequired),
      stateId: z.string(),
      zipCode: z.string().trim().min(1, REGISTRATION_MESSAGES.zipRequired).max(REGISTRATION_FIELD_LIMITS.zip, REGISTRATION_MESSAGES.zipTooLong),
      isMailingSameAsPhysical: z.boolean(),
      mailingAddressLine1: z.string().trim().max(REGISTRATION_FIELD_LIMITS.address, REGISTRATION_MESSAGES.addressTooLong),
      mailingAddressLine2: z.string().trim().max(REGISTRATION_FIELD_LIMITS.address, REGISTRATION_MESSAGES.addressTooLong),
      mailingCity: z.string().trim().max(REGISTRATION_FIELD_LIMITS.city, REGISTRATION_MESSAGES.cityTooLong),
      mailingCountryId: z.string(),
      mailingStateId: z.string(),
      mailingZipCode: z.string().trim().max(REGISTRATION_FIELD_LIMITS.zip, REGISTRATION_MESSAGES.zipTooLong),
    })
    .superRefine((v, ctx) => {
      if (v.countryId !== '' && stateRequired(v.countryId) && v.stateId === '') ctx.addIssue({ code: 'custom', path: ['stateId'], message: REGISTRATION_MESSAGES.stateRequired })
      if (v.countryId === REGISTRATION_UNITED_STATES_ID && v.zipCode.trim() !== '' && !UNITED_STATES_ZIP.test(v.zipCode.trim())) ctx.addIssue({ code: 'custom', path: ['zipCode'], message: REGISTRATION_MESSAGES.zipInvalidUnitedStates })
      if (v.isMailingSameAsPhysical) return
      if (v.mailingAddressLine1 === '') ctx.addIssue({ code: 'custom', path: ['mailingAddressLine1'], message: REGISTRATION_MESSAGES.address1Required })
      if (v.mailingCity === '') ctx.addIssue({ code: 'custom', path: ['mailingCity'], message: REGISTRATION_MESSAGES.cityRequired })
      if (v.mailingCountryId === '') ctx.addIssue({ code: 'custom', path: ['mailingCountryId'], message: REGISTRATION_MESSAGES.countryRequired })
      else if (stateRequired(v.mailingCountryId) && v.mailingStateId === '') ctx.addIssue({ code: 'custom', path: ['mailingStateId'], message: REGISTRATION_MESSAGES.stateRequired })
      if (v.mailingZipCode === '') ctx.addIssue({ code: 'custom', path: ['mailingZipCode'], message: REGISTRATION_MESSAGES.zipRequired })
      else if (v.mailingCountryId === REGISTRATION_UNITED_STATES_ID && !UNITED_STATES_ZIP.test(v.mailingZipCode.trim())) ctx.addIssue({ code: 'custom', path: ['mailingZipCode'], message: REGISTRATION_MESSAGES.zipInvalidUnitedStates })
    })

/**
 * The schema of a person (the Add Member dialog of a family registration and the member registration): a preview of the API validator with the same texts.
 * `emailRequired` is true for a member registration (the parish answers by it); `headTaken` is true when another person of the family is already the head;
 * `memberAddress` (the member registration only, P62) says whether a country has states and makes the member's own address required, checked like a family's.
 */
export const personSchema = (emailRequired: boolean, headTaken: boolean, memberAddress?: (countryId: string) => boolean) =>
  z
    .object({
      prefixId: z.string(),
      firstName: z.string().trim().min(1, REGISTRATION_MESSAGES.firstNameRequired).max(REGISTRATION_FIELD_LIMITS.name, REGISTRATION_MESSAGES.personNameTooLong),
      middleName: z.string().trim().max(REGISTRATION_FIELD_LIMITS.name, REGISTRATION_MESSAGES.personNameTooLong),
      lastName: z.string().trim().min(1, REGISTRATION_MESSAGES.lastNameRequired).max(REGISTRATION_FIELD_LIMITS.name, REGISTRATION_MESSAGES.personNameTooLong),
      dateOfBirth: z.string().min(1, REGISTRATION_MESSAGES.dateOfBirthRequired),
      gender: z.string().min(1, REGISTRATION_MESSAGES.genderRequired),
      isHispanic: z.string(),
      ethnicityId: z.string().min(1, REGISTRATION_MESSAGES.ethnicityRequired),
      relationshipTypeId: z.string().min(1, REGISTRATION_MESSAGES.relationshipRequired),
      email: z.string().trim(),
      mobile: z.string().trim().min(1, REGISTRATION_MESSAGES.mobileRequired).refine(validPhone, REGISTRATION_MESSAGES.mobileInvalid),
      bloodGroupId: z.string().min(1, REGISTRATION_MESSAGES.bloodGroupRequired),
      maritalStatus: z.string(),
      isHead: z.boolean(),
      addressLine1: z.string().trim().max(REGISTRATION_FIELD_LIMITS.address, REGISTRATION_MESSAGES.addressTooLong),
      addressLine2: z.string().trim().max(REGISTRATION_FIELD_LIMITS.address, REGISTRATION_MESSAGES.addressTooLong),
      city: z.string().trim().max(REGISTRATION_FIELD_LIMITS.city, REGISTRATION_MESSAGES.cityTooLong),
      countryId: z.string(),
      stateId: z.string(),
      zipCode: z.string().trim().max(REGISTRATION_FIELD_LIMITS.zip, REGISTRATION_MESSAGES.zipTooLong),
      studyLevelId: z.string(),
      programId: z.string(),
      occupationId: z.string(),
      annualIncome: z.number().min(0, REGISTRATION_MESSAGES.annualIncomeInvalid).max(REGISTRATION_FIELD_LIMITS.annualIncomeMax, REGISTRATION_MESSAGES.annualIncomeInvalid).optional(),
    })
    .superRefine((v, ctx) => {
      if (isFutureIsoDate(v.dateOfBirth)) ctx.addIssue({ code: 'custom', path: ['dateOfBirth'], message: REGISTRATION_MESSAGES.dateOfBirthInFuture })
      if (v.email === '' && emailRequired) ctx.addIssue({ code: 'custom', path: ['email'], message: REGISTRATION_MESSAGES.emailRequired })
      else if (v.email !== '' && !validEmail(v.email)) ctx.addIssue({ code: 'custom', path: ['email'], message: REGISTRATION_MESSAGES.emailInvalid })
      if (v.isHead && headTaken) ctx.addIssue({ code: 'custom', path: ['isHead'], message: REGISTRATION_MESSAGES.oneHeadOnly })
      if (!memberAddress) return
      if (v.addressLine1 === '') ctx.addIssue({ code: 'custom', path: ['addressLine1'], message: REGISTRATION_MESSAGES.address1Required })
      if (v.city === '') ctx.addIssue({ code: 'custom', path: ['city'], message: REGISTRATION_MESSAGES.cityRequired })
      if (v.countryId === '') ctx.addIssue({ code: 'custom', path: ['countryId'], message: REGISTRATION_MESSAGES.countryRequired })
      else if (memberAddress(v.countryId) && v.stateId === '') ctx.addIssue({ code: 'custom', path: ['stateId'], message: REGISTRATION_MESSAGES.stateRequired })
      if (v.zipCode === '') ctx.addIssue({ code: 'custom', path: ['zipCode'], message: REGISTRATION_MESSAGES.zipRequired })
      else if (v.countryId === REGISTRATION_UNITED_STATES_ID && !UNITED_STATES_ZIP.test(v.zipCode)) ctx.addIssue({ code: 'custom', path: ['zipCode'], message: REGISTRATION_MESSAGES.zipInvalidUnitedStates })
    })

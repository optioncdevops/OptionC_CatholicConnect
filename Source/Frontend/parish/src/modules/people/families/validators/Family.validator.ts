import { z } from 'zod'
import { isFutureIsoDate, isoDatePart, todayIsoDate, wholeYearsSince } from '@app/utilities/dateFormat'

/** The column sizes of Parish.Family and the rules of the API validators (`FamilyLimits`, `FamilyDTOValidator`, `FamilyBulkUpdateDTOValidator`, `FamilyTransferRequestDTOValidator` with `FamilyTransferLimits`); the API is authoritative. */
export const FAMILY_FIELD_LIMITS = Object.freeze({ code: 20, name: 100, phone: 20, phoneMinDigits: 10, email: 255, address: 255, city: 100, zip: 10, transferReason: 500, transferRemarks: 500, transferDestinationPageSize: 20, bulkMaxFamilies: 500, newFamilyMaxMembers: 50, householdPageSize: 20 } as const)

/** The column sizes of Parish.Member and the sign-in rules of the API validator (`MemberLimits`, `FamilyMemberDTOValidator`); the API is authoritative. */
export const FAMILY_MEMBER_FIELD_LIMITS = Object.freeze({ code: 20, name: 100, email: 255, phone: 20, passwordMin: 8, passwordMax: 40, signInMinimumAge: 18 } as const)

/** The United States is country 1 in the API; its zip code is `12345` or `12345-6789` (other countries: free text). */
export const FAMILY_UNITED_STATES_ID = '1'

/** The texts of the form rules (the same as the API validators, `ParishMessages`). */
export const FAMILY_MESSAGES = Object.freeze({
  codeRequired: 'Family Code Is Required.',
  codeTooLong: 'Family Code Must Be 20 Characters Or Fewer.',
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
  memberCodeRequired: 'Member Code Is Required.',
  memberCodeTooLong: 'Member Code Must Be 20 Characters Or Fewer.',
  firstNameRequired: 'First Name Is Required.',
  lastNameRequired: 'Last Name Is Required.',
  personNameTooLong: 'A Name Must Be 100 Characters Or Fewer.',
  dateOfBirthRequired: 'Date Of Birth Is Required.',
  dateOfBirthInFuture: 'Date Of Birth Cannot Be In The Future.',
  genderRequired: 'Gender Is Required.',
  ethnicityRequired: 'Ethnicity Is Required.',
  relationshipRequired: 'Relationship Is Required.',
  mobileRequired: 'Mobile Number Is Required.',
  mobileInvalid: 'Enter A Mobile Number As (999) 999-9999.',
  signInDataRequired: 'Sign-In Email And Password Are Required For Sign-In Access.',
  signInUnderAge: 'Sign-in access is not allowed for a member under 18.',
  loginEmailInvalid: 'Enter A Valid Sign-In Email Address.',
  loginEmailExists: 'An Account With This Sign-In Email Already Exists.',
  passwordInvalid: 'Password Must Be 8 To 40 Characters With An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.',
  oneHeadOnly: 'Choose At Most One Head Of The Family.',
  noMember: 'Add At Least One Member To The Family.',
  householdRequired: 'Household Is Required.',
  tooManyMembers: 'A New Family Can Have At Most 50 Members.',
  bulkNoFamily: 'Select At Least One Family.',
  bulkTooManyFamilies: 'At Most 500 Families Can Be Updated At Once.',
  bulkNoField: 'Fill At Least One Field To Update.',
  transferDestinationRequired: 'Destination Parish Is Required.',
  transferReasonRequired: 'Transfer Reason Is Required.',
  transferReasonTooLong: 'Transfer Reason Must Be 500 Characters Or Fewer.',
  transferRemarksTooLong: 'Remarks Must Be 500 Characters Or Fewer.',
  transferProposedDatePast: 'Proposed Transfer Date Cannot Be In The Past.',
  newHeadRequired: 'New Head Of Family Is Required.',
  headEffectiveOnRequired: 'Effective Date Is Required.',
  headEffectiveOnInFuture: 'Effective Date Cannot Be In The Future.',
  headChangeReasonRequired: 'Reason Is Required.',
  headChangeReasonTooLong: 'Reason Must Be 500 Characters Or Fewer.',
} as const)

/** The rule of the Change Head Of Family dialog (`FamilyLimits.HeadChangeReasonMaxLength`, the column Parish.FamilyHeadHistory.Reason); the API is authoritative. */
export const FAMILY_HEAD_FIELD_LIMITS = Object.freeze({ reason: 500 } as const)

/** A US phone number as the form shapes it while it is typed: exactly ten digits as `(999) 999-9999`. */
const PHONE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/
const UNITED_STATES_ZIP = /^\d{5}(-\d{4})?$/

/** A password holds an upper-case letter, a lower-case letter, a digit and a character that is none of those (the portal's policy, `MemberLimits.PasswordPattern`). */
export const FAMILY_PASSWORD_PATTERN = /^(?=.*[A-Z])(?=.*[a-z])(?=.*\d)(?=.*[^A-Za-z\d]).+$/

const validPhone = (value: string): boolean => PHONE_PATTERN.test(value)
const validPassword = (value: string): boolean => value.length >= FAMILY_MEMBER_FIELD_LIMITS.passwordMin && value.length <= FAMILY_MEMBER_FIELD_LIMITS.passwordMax && FAMILY_PASSWORD_PATTERN.test(value)

/**
 * The schema of the family form: a preview of the API validator with the same texts. `codeRequired` is true on an add when the parish does not
 * generate codes (the field is then shown); `stateRequired(countryId)` says whether the chosen country has states; the mailing fields are checked
 * only when the mailing address differs; `householdRequired` is true on an add, where an unticked Create As Household needs a household. The server
 * checks everything again, and also that the code and the e-mail are free and the household is active.
 */
export const familySchema = (codeRequired: boolean, stateRequired: (countryId: string) => boolean, householdRequired: boolean) =>
  z
    .object({
      code: z.string().trim().max(FAMILY_FIELD_LIMITS.code, FAMILY_MESSAGES.codeTooLong),
      name: z.string().trim().min(1, FAMILY_MESSAGES.nameRequired).max(FAMILY_FIELD_LIMITS.name, FAMILY_MESSAGES.nameTooLong),
      homePhone: z.string().trim().min(1, FAMILY_MESSAGES.homePhoneRequired).refine(validPhone, FAMILY_MESSAGES.homePhoneInvalid),
      email: z.string().trim().min(1, FAMILY_MESSAGES.emailRequired).max(FAMILY_FIELD_LIMITS.email, FAMILY_MESSAGES.emailInvalid).pipe(z.email(FAMILY_MESSAGES.emailInvalid)),
      addressLine1: z.string().trim().min(1, FAMILY_MESSAGES.address1Required).max(FAMILY_FIELD_LIMITS.address, FAMILY_MESSAGES.addressTooLong),
      addressLine2: z.string().trim().max(FAMILY_FIELD_LIMITS.address, FAMILY_MESSAGES.addressTooLong),
      city: z.string().trim().min(1, FAMILY_MESSAGES.cityRequired).max(FAMILY_FIELD_LIMITS.city, FAMILY_MESSAGES.cityTooLong),
      countryId: z.string().min(1, FAMILY_MESSAGES.countryRequired),
      stateId: z.string(),
      zipCode: z.string().trim().min(1, FAMILY_MESSAGES.zipRequired).max(FAMILY_FIELD_LIMITS.zip, FAMILY_MESSAGES.zipTooLong),
      isMailingSameAsPhysical: z.boolean(),
      mailingAddressLine1: z.string().trim().max(FAMILY_FIELD_LIMITS.address, FAMILY_MESSAGES.addressTooLong),
      mailingAddressLine2: z.string().trim().max(FAMILY_FIELD_LIMITS.address, FAMILY_MESSAGES.addressTooLong),
      mailingCity: z.string().trim().max(FAMILY_FIELD_LIMITS.city, FAMILY_MESSAGES.cityTooLong),
      mailingCountryId: z.string(),
      mailingStateId: z.string(),
      mailingZipCode: z.string().trim().max(FAMILY_FIELD_LIMITS.zip, FAMILY_MESSAGES.zipTooLong),
      isActive: z.boolean(),
      createAsHousehold: z.boolean(),
      householdId: z.string(),
    })
    .superRefine((v, ctx) => {
      if (codeRequired && v.code === '') ctx.addIssue({ code: 'custom', path: ['code'], message: FAMILY_MESSAGES.codeRequired })
      if (householdRequired && !v.createAsHousehold && v.householdId === '') ctx.addIssue({ code: 'custom', path: ['householdId'], message: FAMILY_MESSAGES.householdRequired })
      if (v.countryId !== '' && stateRequired(v.countryId) && v.stateId === '') ctx.addIssue({ code: 'custom', path: ['stateId'], message: FAMILY_MESSAGES.stateRequired })
      if (v.countryId === FAMILY_UNITED_STATES_ID && v.zipCode.trim() !== '' && !UNITED_STATES_ZIP.test(v.zipCode.trim())) ctx.addIssue({ code: 'custom', path: ['zipCode'], message: FAMILY_MESSAGES.zipInvalidUnitedStates })
      if (v.isMailingSameAsPhysical) return
      if (v.mailingAddressLine1 === '') ctx.addIssue({ code: 'custom', path: ['mailingAddressLine1'], message: FAMILY_MESSAGES.address1Required })
      if (v.mailingCity === '') ctx.addIssue({ code: 'custom', path: ['mailingCity'], message: FAMILY_MESSAGES.cityRequired })
      if (v.mailingCountryId === '') ctx.addIssue({ code: 'custom', path: ['mailingCountryId'], message: FAMILY_MESSAGES.countryRequired })
      else if (stateRequired(v.mailingCountryId) && v.mailingStateId === '') ctx.addIssue({ code: 'custom', path: ['mailingStateId'], message: FAMILY_MESSAGES.stateRequired })
      if (v.mailingZipCode === '') ctx.addIssue({ code: 'custom', path: ['mailingZipCode'], message: FAMILY_MESSAGES.zipRequired })
      else if (v.mailingCountryId === FAMILY_UNITED_STATES_ID && !UNITED_STATES_ZIP.test(v.mailingZipCode.trim())) ctx.addIssue({ code: 'custom', path: ['mailingZipCode'], message: FAMILY_MESSAGES.zipInvalidUnitedStates })
    })

/**
 * The schema of the Add Member dialog of a new family: a preview of the API validator with the same texts. `codeRequired` is true when the parish
 * does not generate codes; `headTaken` is true when another member of the new family is already the head; `usedLoginEmails` holds the sign-in
 * e-mails the other members already use (lower case). The server checks everything again, and also that the codes and e-mails are free.
 */
export const familyMemberSchema = (codeRequired: boolean, headTaken: boolean, usedLoginEmails: readonly string[]) =>
  z
    .object({
      code: z.string().trim().max(FAMILY_MEMBER_FIELD_LIMITS.code, FAMILY_MESSAGES.memberCodeTooLong),
      prefixId: z.string(),
      firstName: z.string().trim().min(1, FAMILY_MESSAGES.firstNameRequired).max(FAMILY_MEMBER_FIELD_LIMITS.name, FAMILY_MESSAGES.personNameTooLong),
      middleName: z.string().trim().max(FAMILY_MEMBER_FIELD_LIMITS.name, FAMILY_MESSAGES.personNameTooLong),
      lastName: z.string().trim().min(1, FAMILY_MESSAGES.lastNameRequired).max(FAMILY_MEMBER_FIELD_LIMITS.name, FAMILY_MESSAGES.personNameTooLong),
      dateOfBirth: z.string().min(1, FAMILY_MESSAGES.dateOfBirthRequired),
      gender: z.string().min(1, FAMILY_MESSAGES.genderRequired),
      isHispanic: z.string(),
      ethnicityId: z.string().min(1, FAMILY_MESSAGES.ethnicityRequired),
      relationshipTypeId: z.string().min(1, FAMILY_MESSAGES.relationshipRequired),
      email: z.string().trim().refine((value) => value === '' || (value.length <= FAMILY_MEMBER_FIELD_LIMITS.email && z.email().safeParse(value).success), FAMILY_MESSAGES.emailInvalid),
      mobile: z.string().trim().min(1, FAMILY_MESSAGES.mobileRequired).refine(validPhone, FAMILY_MESSAGES.mobileInvalid),
      bloodGroupId: z.string(),
      maritalStatus: z.string(),
      isHead: z.boolean(),
      hasPortalAccess: z.boolean(),
      loginEmail: z.string().trim(),
      password: z.string(),
    })
    .superRefine((v, ctx) => {
      if (codeRequired && v.code === '') ctx.addIssue({ code: 'custom', path: ['code'], message: FAMILY_MESSAGES.memberCodeRequired })
      if (isFutureIsoDate(v.dateOfBirth)) ctx.addIssue({ code: 'custom', path: ['dateOfBirth'], message: FAMILY_MESSAGES.dateOfBirthInFuture })
      if (v.isHead && headTaken) ctx.addIssue({ code: 'custom', path: ['isHead'], message: FAMILY_MESSAGES.oneHeadOnly })
      if (!v.hasPortalAccess) return
      if ((wholeYearsSince(v.dateOfBirth) ?? FAMILY_MEMBER_FIELD_LIMITS.signInMinimumAge) < FAMILY_MEMBER_FIELD_LIMITS.signInMinimumAge) ctx.addIssue({ code: 'custom', path: ['hasPortalAccess'], message: FAMILY_MESSAGES.signInUnderAge })
      if (v.loginEmail === '') ctx.addIssue({ code: 'custom', path: ['loginEmail'], message: FAMILY_MESSAGES.signInDataRequired })
      else if (v.loginEmail.length > FAMILY_MEMBER_FIELD_LIMITS.email || !z.email().safeParse(v.loginEmail).success) ctx.addIssue({ code: 'custom', path: ['loginEmail'], message: FAMILY_MESSAGES.loginEmailInvalid })
      else if (usedLoginEmails.includes(v.loginEmail.toLowerCase())) ctx.addIssue({ code: 'custom', path: ['loginEmail'], message: FAMILY_MESSAGES.loginEmailExists })
      if (v.password === '') ctx.addIssue({ code: 'custom', path: ['password'], message: FAMILY_MESSAGES.signInDataRequired })
      else if (!validPassword(v.password)) ctx.addIssue({ code: 'custom', path: ['password'], message: FAMILY_MESSAGES.passwordInvalid })
    })

/**
 * The schema of the bulk edit form: at least one and at most five hundred families, at least one field to change, and the filled fields follow the
 * family rules. The selection is kept in the form (`familyIds`), so its rules live here too. The server checks everything again.
 */
export const familyBulkSchema = () =>
  z
    .object({
      familyIds: z.array(z.number()).min(1, FAMILY_MESSAGES.bulkNoFamily).max(FAMILY_FIELD_LIMITS.bulkMaxFamilies, FAMILY_MESSAGES.bulkTooManyFamilies),
      homePhone: z.string().trim().refine((value) => value === '' || validPhone(value), FAMILY_MESSAGES.homePhoneInvalid),
      isActive: z.string(),
      mailingCity: z.string().trim().max(FAMILY_FIELD_LIMITS.city, FAMILY_MESSAGES.cityTooLong),
      mailingCountryId: z.string(),
      mailingStateId: z.string(),
      mailingZipCode: z.string().trim().max(FAMILY_FIELD_LIMITS.zip, FAMILY_MESSAGES.zipTooLong).refine((value) => value === '' || UNITED_STATES_ZIP.test(value), FAMILY_MESSAGES.zipInvalidUnitedStates),
      copyPhysicalToMailing: z.boolean(),
    })
    .superRefine((v, ctx) => {
      const hasAField = v.homePhone !== '' || v.isActive !== '' || v.mailingCity !== '' || v.mailingCountryId !== '' || v.mailingStateId !== '' || v.mailingZipCode !== '' || v.copyPhysicalToMailing
      if (!hasAField) ctx.addIssue({ code: 'custom', path: ['homePhone'], message: FAMILY_MESSAGES.bulkNoField })
    })

/**
 * The schema of the Request Transfer dialog: a destination, a reason, an optional proposed date not before today and the remarks. The server checks the
 * destination and the open requests again; the codes are checked when the destination parish accepts.
 */
export const familyTransferSchema = () =>
  z.object({
    toParishId: z.string().min(1, FAMILY_MESSAGES.transferDestinationRequired),
    reason: z.string().trim().min(1, FAMILY_MESSAGES.transferReasonRequired).max(FAMILY_FIELD_LIMITS.transferReason, FAMILY_MESSAGES.transferReasonTooLong),
    proposedOn: z.string().refine((value) => value === '' || isoDatePart(value) >= todayIsoDate(), FAMILY_MESSAGES.transferProposedDatePast),
    remarks: z.string().max(FAMILY_FIELD_LIMITS.transferRemarks, FAMILY_MESSAGES.transferRemarksTooLong),
  })

/**
 * The schema of the Change Head Of Family dialog: the new head, an effective date that is not in the future, and the reason. Whether the member is
 * eligible (active, 18 or older, a head-eligible relationship) is decided by the server; the select lists only the members it answered as eligible.
 */
export const familyHeadChangeSchema = () =>
  z.object({
    memberId: z.string().min(1, FAMILY_MESSAGES.newHeadRequired),
    effectiveOn: z.string().min(1, FAMILY_MESSAGES.headEffectiveOnRequired).refine((value) => !isFutureIsoDate(value), FAMILY_MESSAGES.headEffectiveOnInFuture),
    reason: z.string().trim().min(1, FAMILY_MESSAGES.headChangeReasonRequired).max(FAMILY_HEAD_FIELD_LIMITS.reason, FAMILY_MESSAGES.headChangeReasonTooLong),
  })

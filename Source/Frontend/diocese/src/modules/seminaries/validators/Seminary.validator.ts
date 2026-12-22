import { z } from 'zod'
import { containsHtmlTag, isCityName, isNameText, isPossibleZipCode, isUsPhoneNumber, isWebsiteAddress } from '@app/utilities/textRules'

/*
 * Form rules of the Seminaries screens: a preview of the API validators (`OwnerSeminaryDTOValidator`, `OwnerSeminaryUpdateDTOValidator`, DPCommon) with the same limits and
 * texts. Whether the name or the Administrator e-mail is already used is decided by the server.
 */

/** Column sizes of Seminary.Seminary and Seminary.UserAccount (`OwnerSeminaryLimits`); the API validator is authoritative. */
export const SEMINARY_FIELD_LIMITS = Object.freeze({
  name: 200,
  address: 200,
  city: 100,
  zip: 20,
  phone: 30,
  phoneMinDigits: 10,
  email: 256,
  personName: 100,
  adminEmail: 255,
  passwordMin: 8,
  passwordMax: 40,
} as const)

/** The seminary types (`SeminaryType`) and the stage that only a Minor Seminary offers. */
export const SEMINARY_TYPE_MINOR = '1'
export const SEMINARY_TYPE_RELIGIOUS = '3'
export const SEMINARY_STAGE_MINOR_PATHWAY = '5'

/** The texts of the form rules: Title Case sentences that name the field, the same as the server's. */
export const SEMINARY_MESSAGES = Object.freeze({
  nameRequired: 'Seminary Name Is Required.',
  nameTooLong: 'Seminary Name Must Be 200 Characters Or Fewer.',
  typeRequired: 'Seminary Type Is Required.',
  religiousOwner: 'A Religious Seminary Must Be Owned By A Congregation.',
  stagesRequired: 'Select At Least One Formation Stage.',
  stagesInvalid: 'A Minor Seminary Offers Only The Minor Seminary Pathway; Any Other Seminary Offers One Or More Of The Four Formation Stages.',
  locatedInRequired: 'Located In Diocese Is Required.',
  cityRequired: 'City Is Required.',
  countryRequired: 'Country Is Required.',
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Enter A Valid Email Address.',
  phoneInvalid: `Enter A Valid Phone Number With At Least ${String(SEMINARY_FIELD_LIMITS.phoneMinDigits)} Digits.`,
  faxInvalid: `Enter A Valid Fax Number With At Least ${String(SEMINARY_FIELD_LIMITS.phoneMinDigits)} Digits.`,
  mobileInvalid: `Enter A Valid Mobile Number With At Least ${String(SEMINARY_FIELD_LIMITS.phoneMinDigits)} Digits.`,
  zipUnitedStates: 'Zip Code Must Be 5 Digits Or In The Format Of ZIP+4.',
  zipImpossible: 'Enter A Valid Zip Code, For Example 45202.',
  websiteInvalid: 'Enter A Full Website Address, For Example https://www.example.org.',
  cityInvalid: 'City Must Start With A Letter And Contain Only Letters, Spaces, Periods, Apostrophes And Hyphens.',
  phoneUsInvalid: 'Enter A Phone Number As (999) 999-9999.',
  faxUsInvalid: 'Enter A Fax Number As (999) 999-9999.',
  mobileUsInvalid: 'Enter A Valid Mobile Number, For Example (202) 555-0123.',
  nameHtml: 'Seminary Name Must Not Contain HTML Tags.',
  addressHtml: 'An Address Line Must Not Contain HTML Tags.',
  adminFirstNameInvalid: 'Administrator First Name Must Start With A Letter And Contain Only Letters, Spaces, Periods, Apostrophes And Hyphens.',
  adminLastNameInvalid: 'Administrator Last Name Must Start With A Letter And Contain Only Letters, Spaces, Periods, Apostrophes And Hyphens.',
  fieldTooLong: 'A Field Is Longer Than Allowed.',
  adminFirstNameRequired: 'Administrator First Name Is Required.',
  adminLastNameRequired: 'Administrator Last Name Is Required.',
  adminEmailRequired: 'Sign-In Email Is Required.',
  adminEmailInvalid: 'Enter A Valid Sign-In Email Address.',
  passwordInvalid: 'Password Must Be 8 To 40 Characters With An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.',
  passwordMismatch: 'Confirm Password Must Match The Password.',
} as const)

const PHONE_PATTERN = /^[0-9+()\-.\s]+$/
const NON_DIGIT = /\D/g
/** The form of an e-mail address (the API's `EmailPattern`). */
const EMAIL_PATTERN = /^[A-Z0-9._%+'-]+@[A-Z0-9.-]+\.[A-Z]{2,}$/i

/** The id of the United States in dbo.Country: the zip code of that country is 5 digits or ZIP+4. */
export const SEMINARY_UNITED_STATES_COUNTRY_ID = '1'

/** The zip code of the United States: 5 digits, or 5 digits, a dash and 4 digits (ZIP+4). */
export const SEMINARY_US_ZIP_PATTERN = /^\d{5}(-\d{4})?$/
const PASSWORD_PATTERN = /^(?=.*[A-Z])(?=.*[a-z])(?=.*\d)(?=.*[^A-Za-z\d]).+$/

/** An optional plain text: it fits the column and carries no HTML tag. */
const optionalText = (max: number, htmlMessage: string) => z.string().trim().max(max, SEMINARY_MESSAGES.fieldTooLong).refine((value) => !containsHtmlTag(value), htmlMessage)

/** An optional phone, fax or mobile number: when given, phone characters only and at least 10 digits. */
const optionalPhone = (invalid: string) => z.string().trim().max(SEMINARY_FIELD_LIMITS.phone, SEMINARY_MESSAGES.fieldTooLong)
  .refine((value) => value === '' || (PHONE_PATTERN.test(value) && value.replace(NON_DIGIT, '').length >= SEMINARY_FIELD_LIMITS.phoneMinDigits), invalid)

/** A required e-mail: an empty field shows only the required text, a filled one must fit the column and the e-mail form. */
const requiredEmail = (required: string, max: number, invalid: string) => z.string().trim().min(1, required).max(max, invalid).refine((value) => value === '' || EMAIL_PATTERN.test(value), invalid)

/** The schema of the seminary form; `isNew` adds the first Administrator's fields (on an edit they are shown read only and not sent). */
export const seminarySchema = (isNew: boolean) => z.object({
  name: z.string().trim().min(1, SEMINARY_MESSAGES.nameRequired).max(SEMINARY_FIELD_LIMITS.name, SEMINARY_MESSAGES.nameTooLong).refine((value) => !containsHtmlTag(value), SEMINARY_MESSAGES.nameHtml),
  seminaryType: z.string()
    .refine((value) => ['1', '2', SEMINARY_TYPE_RELIGIOUS].includes(value), SEMINARY_MESSAGES.typeRequired)
    .refine((value) => value !== SEMINARY_TYPE_RELIGIOUS, SEMINARY_MESSAGES.religiousOwner),
  stageIds: z.array(z.string()).min(1, SEMINARY_MESSAGES.stagesRequired),
  locatedInDioceseId: z.string().min(1, SEMINARY_MESSAGES.locatedInRequired),
  addressLine1: optionalText(SEMINARY_FIELD_LIMITS.address, SEMINARY_MESSAGES.addressHtml),
  addressLine2: optionalText(SEMINARY_FIELD_LIMITS.address, SEMINARY_MESSAGES.addressHtml),
  city: z.string().trim().min(1, SEMINARY_MESSAGES.cityRequired).max(SEMINARY_FIELD_LIMITS.city, SEMINARY_MESSAGES.fieldTooLong).refine(isCityName, SEMINARY_MESSAGES.cityInvalid),
  // No control edits the county any more; the stored value stays in the form so an edit sends it back unchanged (the update procedure overwrites the column).
  county: z.string(),
  stateId: z.string(),
  zipCode: z.string().trim().max(SEMINARY_FIELD_LIMITS.zip, SEMINARY_MESSAGES.fieldTooLong),
  countryId: z.string().min(1, SEMINARY_MESSAGES.countryRequired),
  phone: optionalPhone(SEMINARY_MESSAGES.phoneInvalid),
  fax: optionalPhone(SEMINARY_MESSAGES.faxInvalid),
  email: requiredEmail(SEMINARY_MESSAGES.emailRequired, SEMINARY_FIELD_LIMITS.email, SEMINARY_MESSAGES.emailInvalid),
  website: z.string().trim().max(SEMINARY_FIELD_LIMITS.email, SEMINARY_MESSAGES.websiteInvalid).refine(isWebsiteAddress, SEMINARY_MESSAGES.websiteInvalid),
  adminFirstName: isNew ? z.string().trim().min(1, SEMINARY_MESSAGES.adminFirstNameRequired).max(SEMINARY_FIELD_LIMITS.personName, SEMINARY_MESSAGES.fieldTooLong).refine(isNameText, SEMINARY_MESSAGES.adminFirstNameInvalid) : z.string(),
  adminLastName: isNew ? z.string().trim().min(1, SEMINARY_MESSAGES.adminLastNameRequired).max(SEMINARY_FIELD_LIMITS.personName, SEMINARY_MESSAGES.fieldTooLong).refine(isNameText, SEMINARY_MESSAGES.adminLastNameInvalid) : z.string(),
  adminEmail: isNew ? requiredEmail(SEMINARY_MESSAGES.adminEmailRequired, SEMINARY_FIELD_LIMITS.adminEmail, SEMINARY_MESSAGES.adminEmailInvalid) : z.string(),
  adminMobile: isNew ? optionalPhone(SEMINARY_MESSAGES.mobileInvalid) : z.string(),
  adminPassword: isNew ? z.string().min(SEMINARY_FIELD_LIMITS.passwordMin, SEMINARY_MESSAGES.passwordInvalid).max(SEMINARY_FIELD_LIMITS.passwordMax, SEMINARY_MESSAGES.passwordInvalid).regex(PASSWORD_PATTERN, SEMINARY_MESSAGES.passwordInvalid) : z.string(),
  confirmPassword: z.string(),
}).superRefine((values, context) => {
  if (values.countryId === SEMINARY_UNITED_STATES_COUNTRY_ID && values.zipCode !== '' && !SEMINARY_US_ZIP_PATTERN.test(values.zipCode)) {
    context.addIssue({ code: 'custom', path: ['zipCode'], message: SEMINARY_MESSAGES.zipUnitedStates })
  }
  if (values.countryId === SEMINARY_UNITED_STATES_COUNTRY_ID && !isPossibleZipCode(values.zipCode)) {
    context.addIssue({ code: 'custom', path: ['zipCode'], message: SEMINARY_MESSAGES.zipImpossible })
  }
  // A number of the United States follows the North American plan; another country keeps the general phone rule above.
  if (values.countryId === SEMINARY_UNITED_STATES_COUNTRY_ID) {
    if (!isUsPhoneNumber(values.phone)) context.addIssue({ code: 'custom', path: ['phone'], message: SEMINARY_MESSAGES.phoneUsInvalid })
    if (!isUsPhoneNumber(values.fax)) context.addIssue({ code: 'custom', path: ['fax'], message: SEMINARY_MESSAGES.faxUsInvalid })
    if (isNew && !isUsPhoneNumber(values.adminMobile)) context.addIssue({ code: 'custom', path: ['adminMobile'], message: SEMINARY_MESSAGES.mobileUsInvalid })
  }
  const minor = values.seminaryType === SEMINARY_TYPE_MINOR
  if (values.stageIds.length > 0 && values.stageIds.some((stage) => (stage === SEMINARY_STAGE_MINOR_PATHWAY) !== minor)) {
    context.addIssue({ code: 'custom', path: ['stageIds'], message: SEMINARY_MESSAGES.stagesInvalid })
  }
  if (isNew && values.confirmPassword !== values.adminPassword) {
    context.addIssue({ code: 'custom', path: ['confirmPassword'], message: SEMINARY_MESSAGES.passwordMismatch })
  }
})

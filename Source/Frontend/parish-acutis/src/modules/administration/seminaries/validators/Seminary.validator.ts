import { z } from 'zod'

/*
 * Form rules of the seminary master of the Acutis portal: a preview of the API validators (the same limits and texts as the owner-side
 * seminary form of the Diocese app, `OwnerSeminaryDTOValidator`, plus the owner and the ownership transfer). The server stays
 * authoritative: it also decides whether the name or the Administrator e-mail is already used and whether the owner exists.
 */

/** Column sizes of Seminary.Seminary, Seminary.UserAccount and the transfer reason; the API validator is authoritative. */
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
  transferReason: 500,
} as const)

/** The owner types (`SeminaryOwnerType`: 1 Diocese, 2 Congregation). */
export const SEMINARY_OWNER_DIOCESE = '1'
export const SEMINARY_OWNER_CONGREGATION = '2'
const OWNER_TYPE_VALUES: readonly string[] = [SEMINARY_OWNER_DIOCESE, SEMINARY_OWNER_CONGREGATION]

/** The seminary types (`SeminaryType`) and the stage that only a Minor Seminary offers. */
export const SEMINARY_TYPE_MINOR = '1'
export const SEMINARY_TYPE_RELIGIOUS = '3'
export const SEMINARY_STAGE_MINOR_PATHWAY = '5'
const SEMINARY_TYPE_VALUES: readonly string[] = ['1', '2', '3']

/** The texts of the form rules: Title Case sentences that name the field, the same as the server's. */
export const SEMINARY_MESSAGES = Object.freeze({
  ownerTypeRequired: 'Owner Type Is Required.',
  ownerDioceseRequired: 'Diocese Is Required.',
  ownerCongregationRequired: 'Congregation Is Required.',
  nameRequired: 'Seminary Name Is Required.',
  nameTooLong: 'Seminary Name Must Be 200 Characters Or Fewer.',
  typeRequired: 'Seminary Type Is Required.',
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
  websiteInvalid: 'Enter A Valid Website Address Starting With Http Or Https.',
  fieldTooLong: 'A Field Is Longer Than Allowed.',
  adminFirstNameRequired: 'Administrator First Name Is Required.',
  adminLastNameRequired: 'Administrator Last Name Is Required.',
  adminEmailRequired: 'Sign-In Email Is Required.',
  adminEmailInvalid: 'Enter A Valid Sign-In Email Address.',
  passwordInvalid: 'Password Must Be 8 To 40 Characters With An Upper-Case Letter, A Lower-Case Letter, A Digit And A Special Character.',
  passwordMismatch: 'Confirm Password Must Match The Password.',
  reasonRequired: 'Reason Is Required.',
  reasonTooLong: 'Reason Must Be 500 Characters Or Fewer.',
  effectiveDateRequired: 'Effective Date Is Required.',
  sameOwner: 'The Seminary Already Belongs To This Owner.',
  religiousOwner: 'A Religious Seminary Must Be Owned By A Congregation.',
} as const)

const PHONE_PATTERN = /^[0-9+()\-.\s]+$/
const NON_DIGIT = /\D/g
/** The form of an e-mail address (the API's `EmailPattern`). */
const EMAIL_PATTERN = /^[A-Z0-9._%+'-]+@[A-Z0-9.-]+\.[A-Z]{2,}$/i

/** The id of the United States in dbo.Country: the zip code of that country is 5 digits or ZIP+4. */
export const SEMINARY_UNITED_STATES_COUNTRY_ID = '1'

/** The zip code of the United States: 5 digits, or 5 digits, a dash and 4 digits (ZIP+4). */
export const SEMINARY_US_ZIP_PATTERN = /^\d{5}(-\d{4})?$/
const WEBSITE_PATTERN = /^https?:\/\/\S+$/i
const PASSWORD_PATTERN = /^(?=.*[A-Z])(?=.*[a-z])(?=.*\d)(?=.*[^A-Za-z\d]).+$/
const ISO_DATE_PATTERN = /^\d{4}-\d{2}-\d{2}$/

/** True when the type and the owner type break the owner rule: a Religious Seminary is owned only by a Congregation. */
export const isReligiousOwnedByDiocese = (seminaryType: string, ownerType: string): boolean => seminaryType === SEMINARY_TYPE_RELIGIOUS && ownerType === SEMINARY_OWNER_DIOCESE

const optionalText = (max: number) => z.string().trim().max(max, SEMINARY_MESSAGES.fieldTooLong)

/** An optional phone, fax or mobile number: when given, phone characters only and at least 10 digits. */
const optionalPhone = (invalid: string) => z.string().trim().max(SEMINARY_FIELD_LIMITS.phone, SEMINARY_MESSAGES.fieldTooLong)
  .refine((value) => value === '' || (PHONE_PATTERN.test(value) && value.replace(NON_DIGIT, '').length >= SEMINARY_FIELD_LIMITS.phoneMinDigits), invalid)

/** A required e-mail: an empty field shows only the required text, a filled one must fit the column and the e-mail form. */
const requiredEmail = (required: string, max: number, invalid: string) => z.string().trim().min(1, required).max(max, invalid).refine((value) => value === '' || EMAIL_PATTERN.test(value), invalid)

/** The owner fields: a type, and the diocese or the congregation of that type (the province stays optional). */
const ownerFields = {
  ownerType: z.string().refine((value) => OWNER_TYPE_VALUES.includes(value), SEMINARY_MESSAGES.ownerTypeRequired),
  ownerDioceseId: z.string(),
  ownerCongregationId: z.string(),
  ownerProvinceId: z.string(),
}

/** Adds the issue of a missing diocese or congregation for the chosen owner type. */
const checkOwner = (values: { ownerType: string; ownerDioceseId: string; ownerCongregationId: string }, context: z.RefinementCtx) => {
  if (values.ownerType === SEMINARY_OWNER_DIOCESE && values.ownerDioceseId === '') context.addIssue({ code: 'custom', path: ['ownerDioceseId'], message: SEMINARY_MESSAGES.ownerDioceseRequired })
  if (values.ownerType === SEMINARY_OWNER_CONGREGATION && values.ownerCongregationId === '') context.addIssue({ code: 'custom', path: ['ownerCongregationId'], message: SEMINARY_MESSAGES.ownerCongregationRequired })
}

/** The schema of the seminary form; `isNew` adds the owner and the first Administrator (on an edit they are shown read only and not sent). */
export const seminarySchema = (isNew: boolean) => z.object({
  ownerType: isNew ? ownerFields.ownerType : z.string(),
  ownerDioceseId: ownerFields.ownerDioceseId,
  ownerCongregationId: ownerFields.ownerCongregationId,
  ownerProvinceId: ownerFields.ownerProvinceId,
  name: z.string().trim().min(1, SEMINARY_MESSAGES.nameRequired).max(SEMINARY_FIELD_LIMITS.name, SEMINARY_MESSAGES.nameTooLong),
  seminaryType: z.string().refine((value) => SEMINARY_TYPE_VALUES.includes(value), SEMINARY_MESSAGES.typeRequired),
  stageIds: z.array(z.string()).min(1, SEMINARY_MESSAGES.stagesRequired),
  locatedInDioceseId: z.string().min(1, SEMINARY_MESSAGES.locatedInRequired),
  addressLine1: optionalText(SEMINARY_FIELD_LIMITS.address),
  addressLine2: optionalText(SEMINARY_FIELD_LIMITS.address),
  city: z.string().trim().min(1, SEMINARY_MESSAGES.cityRequired).max(SEMINARY_FIELD_LIMITS.city, SEMINARY_MESSAGES.fieldTooLong),
  county: optionalText(SEMINARY_FIELD_LIMITS.city),
  stateId: z.string(),
  zipCode: optionalText(SEMINARY_FIELD_LIMITS.zip),
  countryId: z.string().min(1, SEMINARY_MESSAGES.countryRequired),
  phone: optionalPhone(SEMINARY_MESSAGES.phoneInvalid),
  fax: optionalPhone(SEMINARY_MESSAGES.faxInvalid),
  email: requiredEmail(SEMINARY_MESSAGES.emailRequired, SEMINARY_FIELD_LIMITS.email, SEMINARY_MESSAGES.emailInvalid),
  website: z.string().trim().max(SEMINARY_FIELD_LIMITS.email, SEMINARY_MESSAGES.websiteInvalid).refine((value) => value === '' || WEBSITE_PATTERN.test(value), SEMINARY_MESSAGES.websiteInvalid),
  adminFirstName: isNew ? z.string().trim().min(1, SEMINARY_MESSAGES.adminFirstNameRequired).max(SEMINARY_FIELD_LIMITS.personName, SEMINARY_MESSAGES.fieldTooLong) : z.string(),
  adminLastName: isNew ? z.string().trim().min(1, SEMINARY_MESSAGES.adminLastNameRequired).max(SEMINARY_FIELD_LIMITS.personName, SEMINARY_MESSAGES.fieldTooLong) : z.string(),
  adminEmail: isNew ? requiredEmail(SEMINARY_MESSAGES.adminEmailRequired, SEMINARY_FIELD_LIMITS.adminEmail, SEMINARY_MESSAGES.adminEmailInvalid) : z.string(),
  adminMobile: isNew ? optionalPhone(SEMINARY_MESSAGES.mobileInvalid) : z.string(),
  adminPassword: isNew ? z.string().min(SEMINARY_FIELD_LIMITS.passwordMin, SEMINARY_MESSAGES.passwordInvalid).max(SEMINARY_FIELD_LIMITS.passwordMax, SEMINARY_MESSAGES.passwordInvalid).regex(PASSWORD_PATTERN, SEMINARY_MESSAGES.passwordInvalid) : z.string(),
  confirmPassword: z.string(),
}).superRefine((values, context) => {
  if (values.countryId === SEMINARY_UNITED_STATES_COUNTRY_ID && values.zipCode !== '' && !SEMINARY_US_ZIP_PATTERN.test(values.zipCode)) {
    context.addIssue({ code: 'custom', path: ['zipCode'], message: SEMINARY_MESSAGES.zipUnitedStates })
  }
  if (isNew) checkOwner(values, context)
  if (isReligiousOwnedByDiocese(values.seminaryType, values.ownerType)) {
    context.addIssue({ code: 'custom', path: ['seminaryType'], message: SEMINARY_MESSAGES.religiousOwner })
  }
  const minor = values.seminaryType === SEMINARY_TYPE_MINOR
  if (values.stageIds.length > 0 && values.stageIds.some((stage) => (stage === SEMINARY_STAGE_MINOR_PATHWAY) !== minor)) {
    context.addIssue({ code: 'custom', path: ['stageIds'], message: SEMINARY_MESSAGES.stagesInvalid })
  }
  if (isNew && values.confirmPassword !== values.adminPassword) {
    context.addIssue({ code: 'custom', path: ['confirmPassword'], message: SEMINARY_MESSAGES.passwordMismatch })
  }
})

/** The current owner and type of the seminary, to refuse a transfer to the same owner or of a Religious Seminary to a diocese (the server checks it again). */
export interface SeminaryCurrentOwner {
  seminaryType: string
  ownerType: string
  ownerDioceseId: string
  ownerCongregationId: string
  ownerProvinceId: string
}

/** The schema of the Transfer Ownership dialog: a new owner that is not the current one, a reason and an effective date. */
export const seminaryTransferSchema = (current: SeminaryCurrentOwner) => z.object({
  ...ownerFields,
  reason: z.string().trim().min(1, SEMINARY_MESSAGES.reasonRequired).max(SEMINARY_FIELD_LIMITS.transferReason, SEMINARY_MESSAGES.reasonTooLong),
  effectiveDate: z.string().regex(ISO_DATE_PATTERN, SEMINARY_MESSAGES.effectiveDateRequired),
}).superRefine((values, context) => {
  checkOwner(values, context)
  if (isReligiousOwnedByDiocese(current.seminaryType, values.ownerType)) {
    context.addIssue({ code: 'custom', path: ['ownerType'], message: SEMINARY_MESSAGES.religiousOwner })
  }
  const sameDiocese = values.ownerType === SEMINARY_OWNER_DIOCESE && values.ownerDioceseId === current.ownerDioceseId
  const sameCongregation = values.ownerType === SEMINARY_OWNER_CONGREGATION && values.ownerCongregationId === current.ownerCongregationId && values.ownerProvinceId === current.ownerProvinceId
  if (values.ownerType === current.ownerType && (sameDiocese || sameCongregation)) {
    const path = values.ownerType === SEMINARY_OWNER_DIOCESE ? 'ownerDioceseId' : 'ownerCongregationId'
    context.addIssue({ code: 'custom', path: [path], message: SEMINARY_MESSAGES.sameOwner })
  }
})

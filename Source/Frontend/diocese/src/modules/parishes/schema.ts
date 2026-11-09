import { z } from 'zod'
import type { Gender, ParishDetail, ParishInput, ParishPlaceInput } from '@app/types/parish'

/**
 * Form rules of the parish screens: a preview of the API validators (`ParishPlaceBaseDTOValidator`, `ParishDTOValidator`,
 * `ParishUpdateDTOValidator`, authoritative), with the same limits (the dbo.Parish and dbo.UserAccount column sizes) and the legacy formats
 * (zip code, at least 10 digits for a phone, the password strength rule). Whether the Id is required depends on the diocese setting, which
 * the server decides.
 */
const today = () => new Date().toISOString().slice(0, 10)
const PHONE = /^[+()\-\s]*(\d[+()\-\s]*){10,}$/
const PERSON_NAME = /^[\p{L} .'-]+$/u
const PASSWORD = /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z\d]).+$/

/** The address and contact rules a parish and a mission parish share (`ParishPlaceBaseDTOValidator`). */
const placeShape = {
  code: z.string().trim().max(20, 'At most 20 characters'),
  name: z.string().trim().min(1, 'Name is required').max(250, 'At most 250 characters'),
  patron: z.string().trim().min(1, 'Patron is required').max(250, 'At most 250 characters'),
  startedOn: z.string().min(1, 'Start date is required').refine((v) => v <= today(), 'The date cannot be in the future'),
  establishedOn: z.string().min(1, 'Establishment date is required').refine((v) => v <= today(), 'The date cannot be in the future'),
  addressLine1: z.string().trim().min(1, 'Address line 1 is required').max(255, 'At most 255 characters'),
  addressLine2: z.string().trim().max(255, 'At most 255 characters'),
  city: z.string().trim().min(1, 'City is required').max(100, 'At most 100 characters'),
  countryId: z.string().min(1, 'Select a country'),
  stateId: z.string().min(1, 'Select a state'),
  zipCode: z.string().trim().regex(/^\d{5}(-\d{4})?$/, 'Enter a valid zip code'),
  mobile: z.string().trim().regex(PHONE, 'Enter at least 10 digits').max(20, 'At most 20 characters'),
  landline: z.string().trim().max(20, 'At most 20 characters').refine((v) => v === '' || PHONE.test(v), 'Enter at least 10 digits'),
  email: z.email('Enter a valid email address').max(255, 'At most 255 characters'),
  website: z.string().trim().max(255, 'At most 255 characters').refine((v) => v === '' || /^https?:\/\/\S+$/i.test(v), 'Enter a valid website address'),
  history: z.string(),
  notes: z.string(),
}

/** The shared place rules as a schema: each form extends it. */
export const placeSchema = z.object(placeShape)

/** The values of the shared place fields in a form. */
export type PlaceFormValues = z.infer<typeof placeSchema>

/** The establishment date cannot be before the start date (both forms). */
export const datesInOrder = (v: { startedOn: string; establishedOn: string }) => !v.startedOn || !v.establishedOn || v.establishedOn >= v.startedOn
export const DATES_IN_ORDER = { path: ['establishedOn'], message: 'The establishment date cannot be before the start date' }

/**
 * The parish form. On an add the administrator password is required and the clergy are chosen; on an edit the password is typed only to
 * change it (left empty, the current one is kept) and the clergy are not edited here.
 */
export const parishSchema = (isNew: boolean) =>
  placeSchema
    .extend({
      vicariateId: z.string(),
      landmark: z.string().trim().max(255, 'At most 255 characters'),
      pastorId: z.string(),
      associatePastorIds: z.array(z.string()),
      assistantPastorIds: z.array(z.string()),
      adminFirstName: z.string().trim().min(1, 'First name is required').max(100, 'At most 100 characters').regex(PERSON_NAME, 'Letters only'),
      adminLastName: z.string().trim().min(1, 'Last name is required').max(100, 'At most 100 characters').regex(PERSON_NAME, 'Letters only'),
      adminGender: z.string().min(1, 'Select a gender'),
      adminEmail: z.email('Enter a valid email address').max(255, 'At most 255 characters'),
      adminPassword: z.string(),
      adminConfirmPassword: z.string(),
    })
    .refine(datesInOrder, DATES_IN_ORDER)
    .superRefine((v, ctx) => {
      if (isNew && v.adminPassword === '') ctx.addIssue({ code: 'custom', path: ['adminPassword'], message: 'Password is required' })
      if (v.adminPassword !== '' && (v.adminPassword.length < 8 || v.adminPassword.length > 40)) ctx.addIssue({ code: 'custom', path: ['adminPassword'], message: 'Use 8 to 40 characters' })
      else if (v.adminPassword !== '' && !PASSWORD.test(v.adminPassword)) ctx.addIssue({ code: 'custom', path: ['adminPassword'], message: 'Use upper and lower case letters, a digit and a symbol' })
      if (v.adminPassword !== v.adminConfirmPassword) ctx.addIssue({ code: 'custom', path: ['adminConfirmPassword'], message: 'The passwords do not match' })
      const chosen = [v.pastorId, ...v.associatePastorIds, ...v.assistantPastorIds].filter((id) => id !== '')
      if (new Set(chosen).size !== chosen.length) ctx.addIssue({ code: 'custom', path: ['assistantPastorIds'], message: 'A priest can be chosen only once' })
    })

export type ParishFormValues = z.infer<ReturnType<typeof parishSchema>>

/** A new form starts with today's dates, as the legacy form did. */
export const emptyParish = (): ParishFormValues => ({
  code: '', name: '', patron: '', startedOn: today(), establishedOn: today(), addressLine1: '', addressLine2: '', city: '', countryId: '', stateId: '', zipCode: '',
  mobile: '', landline: '', email: '', website: '', history: '', notes: '', vicariateId: '', landmark: '', pastorId: '', associatePastorIds: [], assistantPastorIds: [],
  adminFirstName: '', adminLastName: '', adminGender: '', adminEmail: '', adminPassword: '', adminConfirmPassword: '',
})

const text = (value: string | null | undefined) => value ?? ''
const id = (value: number | null | undefined) => (value ? String(value) : '')

/** The edit form of an existing parish; the password fields start empty (the API never sends a password). */
export const toFormValues = ({ parish, administrator }: ParishDetail): ParishFormValues => ({
  ...emptyParish(),
  code: parish.code, name: parish.name, patron: parish.patron, startedOn: parish.startedOn.slice(0, 10), establishedOn: parish.establishedOn.slice(0, 10),
  addressLine1: parish.addressLine1, addressLine2: text(parish.addressLine2), city: parish.city, countryId: id(parish.countryId), stateId: id(parish.stateId),
  zipCode: parish.zipCode, mobile: parish.mobile, landline: text(parish.landline), email: parish.email, website: text(parish.website), history: text(parish.history),
  notes: text(parish.notes), vicariateId: id(parish.vicariateId), landmark: text(parish.landmark), pastorId: id(parish.pastorId),
  adminFirstName: text(administrator?.firstName), adminLastName: text(administrator?.lastName), adminGender: administrator?.gender === null || administrator?.gender === undefined ? '' : String(administrator.gender),
  adminEmail: text(administrator?.email),
})

const orNull = (value: string) => (value.trim() === '' ? null : value.trim())
const idOrNull = (value: string) => (value === '' ? null : Number(value))

/** The place part of a parish or mission parish body. */
export const toPlaceInput = (v: PlaceFormValues): ParishPlaceInput => ({
  name: v.name.trim(), patron: v.patron.trim(), startedOn: v.startedOn, establishedOn: v.establishedOn, addressLine1: v.addressLine1.trim(), addressLine2: orNull(v.addressLine2),
  city: v.city.trim(), stateId: Number(v.stateId), zipCode: v.zipCode.trim(), countryId: Number(v.countryId), mobile: v.mobile.trim(), landline: orNull(v.landline),
  email: v.email.trim(), website: orNull(v.website), history: orNull(v.history), notes: orNull(v.notes),
})

/** The body of an add or update call: the code and the clergy only on an add, the password only when typed. */
export const toInput = (v: ParishFormValues, isNew: boolean): ParishInput => ({
  ...toPlaceInput(v),
  vicariateId: idOrNull(v.vicariateId),
  landmark: orNull(v.landmark),
  adminFirstName: v.adminFirstName.trim(),
  adminLastName: v.adminLastName.trim(),
  adminGender: Number(v.adminGender) as Gender,
  adminEmail: v.adminEmail.trim(),
  adminPassword: v.adminPassword === '' ? null : v.adminPassword,
  adminConfirmPassword: v.adminConfirmPassword === '' ? null : v.adminConfirmPassword,
  ...(isNew ? { code: orNull(v.code), pastorId: idOrNull(v.pastorId), associatePastorIds: v.associatePastorIds.map(Number), assistantPastorIds: v.assistantPastorIds.map(Number) } : {}),
})

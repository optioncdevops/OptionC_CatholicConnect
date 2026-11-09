import { z } from 'zod'
import type { DioceseInput, DioceseProfile } from '@app/types/diocese'

/**
 * Form rules of the diocese details screen: a preview of the API validator (`DioceseDTOValidator`, authoritative), with the same limits
 * (the dbo.Diocese column sizes) and the legacy formats (zip code, at least 10 digits for a phone, digits only for a fax).
 */
const today = () => new Date().toISOString().slice(0, 10)
const optionalText = (max: number, message: string) => z.string().trim().max(max, message)

export const dioceseSchema = z
  .object({
    code: z.string(),
    name: z.string().trim().min(1, 'Diocese name is required').max(250, 'At most 250 characters'),
    motto: optionalText(50, 'At most 50 characters'),
    bishopId: z.string(),
    bishopSecretaryId: z.string(),
    vicarGeneralId: z.string(),
    administratorId: z.string(),
    startedOn: z.string().min(1, 'Start date is required').refine((v) => v <= today(), 'The date cannot be in the future'),
    establishedOn: z.string().min(1, 'Establishment date is required').refine((v) => v <= today(), 'The date cannot be in the future'),
    addressLine1: z.string().trim().min(1, 'Address line 1 is required').max(255, 'At most 255 characters'),
    addressLine2: optionalText(255, 'At most 255 characters'),
    city: z.string().trim().min(1, 'City is required').max(50, 'At most 50 characters'),
    countryId: z.string().min(1, 'Select a country'),
    stateId: z.string().min(1, 'Select a state'),
    zipCode: z.string().trim().regex(/^\d{5}(-\d{4})?$/, 'Enter a valid zip code'),
    email: z.email('Enter a valid email address').max(255, 'At most 255 characters'),
    mobile: z.string().trim().regex(/^[+()\-\s]*(\d[+()\-\s]*){10,}$/, 'Enter at least 10 digits').max(20, 'At most 20 characters'),
    phone: z.string().trim().max(20, 'At most 20 characters').refine((v) => v === '' || /^[+()\-\s]*(\d[+()\-\s]*){10,}$/.test(v), 'Enter at least 10 digits'),
    fax: z.string().trim().max(15, 'At most 15 characters').refine((v) => v === '' || /^\d+$/.test(v), 'Digits only'),
    website: z.string().trim().max(255, 'At most 255 characters').refine((v) => v === '' || /^https?:\/\/\S+$/i.test(v), 'Enter a valid website address'),
    history: z.string(),
    notes: z.string(),
  })
  .refine((v) => !v.startedOn || !v.establishedOn || v.establishedOn >= v.startedOn, { path: ['establishedOn'], message: 'The establishment date cannot be before the start date' })

export type DioceseFormValues = z.infer<typeof dioceseSchema>

const text = (value: string | null | undefined) => value ?? ''
const id = (value: number | null | undefined) => (value ? String(value) : '')
const date = (value: string | null | undefined) => (value ? value.slice(0, 10) : '')

export const toFormValues = (profile: DioceseProfile): DioceseFormValues => ({
  code: text(profile.code),
  name: profile.name,
  motto: text(profile.motto),
  bishopId: id(profile.bishopId),
  bishopSecretaryId: id(profile.bishopSecretaryId),
  vicarGeneralId: id(profile.vicarGeneralId),
  administratorId: id(profile.administratorId),
  startedOn: date(profile.startedOn),
  establishedOn: date(profile.establishedOn),
  addressLine1: text(profile.addressLine1),
  addressLine2: text(profile.addressLine2),
  city: text(profile.city),
  countryId: id(profile.countryId),
  stateId: id(profile.stateId),
  zipCode: text(profile.zipCode),
  email: text(profile.email),
  mobile: text(profile.mobile),
  phone: text(profile.phone),
  fax: text(profile.fax),
  website: text(profile.website),
  history: text(profile.history),
  notes: text(profile.notes),
})

const orNull = (value: string) => (value.trim() === '' ? null : value.trim())
const idOrNull = (value: string) => (value === '' ? null : Number(value))

/** The body of the update call (the code is shown, not sent). */
export const toInput = (v: DioceseFormValues): DioceseInput => ({
  name: v.name.trim(),
  motto: orNull(v.motto),
  bishopId: idOrNull(v.bishopId),
  bishopSecretaryId: idOrNull(v.bishopSecretaryId),
  vicarGeneralId: idOrNull(v.vicarGeneralId),
  administratorId: idOrNull(v.administratorId),
  startedOn: v.startedOn,
  establishedOn: v.establishedOn,
  addressLine1: v.addressLine1.trim(),
  addressLine2: orNull(v.addressLine2),
  city: v.city.trim(),
  stateId: Number(v.stateId),
  zipCode: v.zipCode.trim(),
  countryId: Number(v.countryId),
  email: v.email.trim(),
  mobile: v.mobile.trim(),
  phone: orNull(v.phone),
  fax: orNull(v.fax),
  website: orNull(v.website),
  history: orNull(v.history),
  notes: orNull(v.notes),
})

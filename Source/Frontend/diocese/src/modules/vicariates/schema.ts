import { z } from 'zod'
import type { Vicariate, VicariateInput } from '@app/types/vicariate'

/**
 * Form rules of the vicariate screen: a preview of the API validators (`VicariateDTOValidator`, `VicariateUpdateDTOValidator`), with the
 * same limits (the dbo.Vicariate column sizes) and the legacy mobile mask (999) 999-9999. Whether the Id is required depends on the
 * diocese setting, which the server decides (it answers "Id Is Required." when the diocese types its ids).
 */
const today = () => new Date().toISOString().slice(0, 10)

export const vicariateSchema = z.object({
  code: z.string().trim().max(20, 'At most 20 characters'),
  name: z.string().trim().min(1, 'Name is required').max(100, 'At most 100 characters'),
  vicarId: z.string({ error: 'Select the vicar general' }).min(1, 'Select the vicar general'),
  startedOn: z.string().min(1, 'Start date is required').refine((v) => v <= today(), 'The date cannot be in the future'),
  establishedOn: z.string().min(1, 'Establishment date is required').refine((v) => v <= today(), 'The date cannot be in the future'),
  mobile: z.string().trim().regex(/^\(\d{3}\) \d{3}-\d{4}$/, 'Please enter minimum 10 digits as (999) 999-9999'),
  landline: z.string().trim().max(20, 'At most 20 characters'),
  email: z.email('Enter a valid email address').max(50, 'At most 50 characters'),
  notes: z.string(),
})

export type VicariateFormValues = z.infer<typeof vicariateSchema>

const today10 = () => new Date().toISOString().slice(0, 10)

/** A new form starts with today's dates, as the legacy form did. */
export const emptyVicariate = (): VicariateFormValues => ({ code: '', name: '', vicarId: '', startedOn: today10(), establishedOn: today10(), mobile: '', landline: '', email: '', notes: '' })

export const toFormValues = (vicariate: Vicariate): VicariateFormValues => ({
  code: vicariate.code,
  name: vicariate.name,
  vicarId: vicariate.vicarId ? String(vicariate.vicarId) : '',
  startedOn: vicariate.startedOn.slice(0, 10),
  establishedOn: vicariate.establishedOn.slice(0, 10),
  mobile: vicariate.mobile,
  landline: vicariate.landline ?? '',
  email: vicariate.email,
  notes: vicariate.notes ?? '',
})

const orNull = (value: string) => (value.trim() === '' ? null : value.trim())

/** The body of an add or update call; the code is sent only on an add (an update never changes it). */
export const toInput = (v: VicariateFormValues, isNew: boolean): VicariateInput => ({
  name: v.name.trim(),
  vicarId: Number(v.vicarId),
  startedOn: v.startedOn,
  establishedOn: v.establishedOn,
  mobile: v.mobile.trim(),
  landline: orNull(v.landline),
  email: v.email.trim(),
  notes: orNull(v.notes),
  ...(isNew ? { code: orNull(v.code) } : {}),
})

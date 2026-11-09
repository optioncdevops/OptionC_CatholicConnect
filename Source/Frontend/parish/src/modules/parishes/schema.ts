import { z } from 'zod'
import { PARISH_STATUSES, type Parish, type ParishInput } from '@app/types/parish'

/**
 * Form rules of a parish. They give instant feedback only: the backend validator (FluentValidation) is authoritative, and its
 * field errors are shown through `errorMessage()` when a save is refused.
 */
export const parishSchema = z.object({
  name: z.string().trim().min(3, 'Enter at least 3 characters').max(120, 'At most 120 characters'),
  dioceseId: z.string({ error: 'Select a diocese' }).min(1, 'Select a diocese'),
  city: z.string().trim().min(2, 'Enter the city'),
  priest: z.string().trim().min(3, 'Enter the pastor name'),
  email: z.email('Enter a valid email address'),
  phone: z.string().trim().regex(/^[0-9+\-() ]{7,20}$/, 'Enter a valid phone number'),
  members: z.number({ error: 'Enter the number of members' }).int('Whole numbers only').min(0, 'Cannot be negative').max(100000, 'Too many members'),
  status: z.enum(PARISH_STATUSES, { error: 'Select a status' }),
  foundedOn: z.string().min(1, 'Enter the founding date').refine((v) => v <= new Date().toISOString().slice(0, 10), 'The date cannot be in the future'),
  languages: z.array(z.string()).min(1, 'Select at least one language'),
  services: z.array(z.string()),
  description: z.string().max(500, 'At most 500 characters'),
  tags: z.array(z.string()).max(6, 'At most 6 tags'),
  documents: z.array(z.instanceof(File)),
  notify: z.boolean(),
  confirmed: z.boolean().refine((v) => v, 'Confirm that the details are correct'),
})

export type ParishFormValues = z.infer<typeof parishSchema>

export const EMPTY_PARISH: ParishFormValues = {
  name: '', dioceseId: '', city: '', priest: '', email: '', phone: '', members: 0, status: 'Active', foundedOn: '', languages: ['English'], services: [], description: '', tags: [], documents: [], notify: true, confirmed: false,
}

export const toFormValues = (parish: Parish): ParishFormValues => ({ ...EMPTY_PARISH, ...parish, confirmed: false })

/** The body of a create / update call (the upload and the form-only flags are not part of the record). */
export const toInput = (values: ParishFormValues): ParishInput => ({
  name: values.name, dioceseId: values.dioceseId, city: values.city, priest: values.priest, email: values.email, phone: values.phone, members: values.members,
  status: values.status, foundedOn: values.foundedOn, languages: values.languages, services: values.services, description: values.description, tags: values.tags,
})

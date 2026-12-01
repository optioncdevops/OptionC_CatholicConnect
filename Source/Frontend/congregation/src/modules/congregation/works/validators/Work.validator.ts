import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'

/*
 * The work form of the portal: a preview of the DPCommon work validator (authoritative). Whether the name is free in the presence and the parish is in the
 * diocese is decided by the server.
 */

/** Column sizes of dbo.CongregationWork (README 5.3; the address and contact columns as dbo.CongregationHouse). */
export const WORK_FIELD_LIMITS = Object.freeze({ name: 200, address: 255, city: 100, zip: 10, phone: 20, email: 255, website: 255, notes: 1000 } as const)

/** The texts of the rules, the same as the server's. */
export const WORK_MESSAGES = Object.freeze({
  dioceseRequired: 'Diocese Is Required.',
  nameRequired: 'Work Name Is Required.',
  nameTooLong: 'Work Name Must Be 200 Characters Or Fewer.',
  workTypeRequired: 'Work Type Is Required.',
  startedOnInFuture: 'Started On Cannot Be In The Future.',
  endedBeforeStarted: 'Ended On Cannot Be Before Started On.',
  addressTooLong: 'An Address Line Must Be 255 Characters Or Fewer.',
  cityTooLong: 'City Must Be 100 Characters Or Fewer.',
  zipInvalid: 'Enter A Valid Zip Code.',
  phoneInvalid: 'Enter A Phone Number As (999) 999-9999.',
  emailInvalid: 'Enter A Valid Email Address.',
  websiteInvalid: 'Enter A Valid Website Address Starting With Http Or Https.',
  notesTooLong: 'Notes Must Be 1000 Characters Or Fewer.',
} as const)

/** A US phone number as the form shapes it while it is typed: exactly ten digits as `(999) 999-9999`. */
const PHONE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/
const ZIP_PATTERN = /^\d{5}(-\d{4})?$/
const WEBSITE_PATTERN = /^https?:\/\/\S+$/i

/** `later` is not before `earlier` when both are filled (`yyyy-MM-dd` compares as text). */
const inOrder = (earlier: string, later: string) => earlier === '' || later === '' || later >= earlier

/** The work form; `isNew` asks for the diocese (an edited work keeps its presence). */
export const workSchema = (isNew: boolean) =>
  z
    .object({
      presenceId: z.string(),
      name: z.string().trim().min(1, WORK_MESSAGES.nameRequired).max(WORK_FIELD_LIMITS.name, WORK_MESSAGES.nameTooLong),
      workTypeId: z.string().min(1, WORK_MESSAGES.workTypeRequired),
      parishId: z.string(),
      startedOn: z.string().refine((value) => value === '' || !isFutureIsoDate(value), WORK_MESSAGES.startedOnInFuture),
      endedOn: z.string(),
      addressLine1: z.string().trim().max(WORK_FIELD_LIMITS.address, WORK_MESSAGES.addressTooLong),
      addressLine2: z.string().trim().max(WORK_FIELD_LIMITS.address, WORK_MESSAGES.addressTooLong),
      city: z.string().trim().max(WORK_FIELD_LIMITS.city, WORK_MESSAGES.cityTooLong),
      zipCode: z.string().trim().refine((value) => value === '' || ZIP_PATTERN.test(value), WORK_MESSAGES.zipInvalid),
      phone: z.string().trim().refine((value) => value === '' || PHONE_PATTERN.test(value), WORK_MESSAGES.phoneInvalid),
      email: z
        .string()
        .trim()
        .max(WORK_FIELD_LIMITS.email, WORK_MESSAGES.emailInvalid)
        .refine((value) => value === '' || z.email().safeParse(value).success, WORK_MESSAGES.emailInvalid),
      website: z
        .string()
        .trim()
        .max(WORK_FIELD_LIMITS.website, WORK_MESSAGES.websiteInvalid)
        .refine((value) => value === '' || WEBSITE_PATTERN.test(value), WORK_MESSAGES.websiteInvalid),
      notes: z.string().trim().max(WORK_FIELD_LIMITS.notes, WORK_MESSAGES.notesTooLong),
      isActive: z.boolean(),
    })
    .refine((values) => !isNew || values.presenceId !== '', { path: ['presenceId'], message: WORK_MESSAGES.dioceseRequired })
    .refine((values) => inOrder(values.startedOn, values.endedOn), { path: ['endedOn'], message: WORK_MESSAGES.endedBeforeStarted })

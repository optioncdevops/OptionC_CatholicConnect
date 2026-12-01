import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'

/*
 * The house form of the portal: a preview of the DPCommon `CongregationHouseDTOValidator` (authoritative). Whether the house name is free in the presence,
 * the parish is in the diocese and the user may add (Provincial) or only update the own house (Local Superior) is decided by the server.
 */

/** Column sizes of dbo.CongregationHouse (script 149). */
export const HOUSE_FIELD_LIMITS = Object.freeze({ houseName: 200, address: 255, city: 100, zip: 10, phone: 20, email: 255, notes: 1000 } as const)

/** The texts of the rules, the same as the server's. */
export const HOUSE_MESSAGES = Object.freeze({
  dioceseRequired: 'Diocese Is Required.',
  houseNameRequired: 'House Name Is Required.',
  houseNameTooLong: 'House Name Must Be 200 Characters Or Fewer.',
  houseTypeRequired: 'House Type Is Required.',
  closedBeforeEstablished: 'Closed On Cannot Be Before Established On.',
  establishedOnInFuture: 'Established On Cannot Be In The Future.',
  bishopConsentOnInFuture: 'Bishop Consent On Cannot Be In The Future.',
  addressTooLong: 'An Address Line Must Be 255 Characters Or Fewer.',
  cityTooLong: 'City Must Be 100 Characters Or Fewer.',
  zipInvalid: 'Enter A Valid Zip Code.',
  phoneInvalid: 'Enter A Phone Number As (999) 999-9999.',
  emailInvalid: 'Enter A Valid Email Address.',
  notesTooLong: 'Notes Must Be 1000 Characters Or Fewer.',
} as const)

/** A US phone number as the form shapes it while it is typed: exactly ten digits as `(999) 999-9999`. */
const PHONE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/
const ZIP_PATTERN = /^\d{5}(-\d{4})?$/

const notFuture = (message: string) => z.string().refine((value) => value === '' || !isFutureIsoDate(value), message)

/** `later` is not before `earlier` when both are filled (`yyyy-MM-dd` compares as text). */
const inOrder = (earlier: string, later: string) => earlier === '' || later === '' || later >= earlier

/** The house form; `isNew` asks for the diocese (an edited house keeps its presence). */
export const houseSchema = (isNew: boolean) =>
  z
    .object({
      presenceId: z.string(),
      name: z.string().trim().min(1, HOUSE_MESSAGES.houseNameRequired).max(HOUSE_FIELD_LIMITS.houseName, HOUSE_MESSAGES.houseNameTooLong),
      houseTypeId: z.string().min(1, HOUSE_MESSAGES.houseTypeRequired),
      parishId: z.string(),
      bishopConsentOn: notFuture(HOUSE_MESSAGES.bishopConsentOnInFuture),
      establishedOn: notFuture(HOUSE_MESSAGES.establishedOnInFuture),
      closedOn: z.string(),
      addressLine1: z.string().trim().max(HOUSE_FIELD_LIMITS.address, HOUSE_MESSAGES.addressTooLong),
      addressLine2: z.string().trim().max(HOUSE_FIELD_LIMITS.address, HOUSE_MESSAGES.addressTooLong),
      city: z.string().trim().max(HOUSE_FIELD_LIMITS.city, HOUSE_MESSAGES.cityTooLong),
      zipCode: z.string().trim().refine((value) => value === '' || ZIP_PATTERN.test(value), HOUSE_MESSAGES.zipInvalid),
      phone: z.string().trim().refine((value) => value === '' || PHONE_PATTERN.test(value), HOUSE_MESSAGES.phoneInvalid),
      email: z
        .string()
        .trim()
        .max(HOUSE_FIELD_LIMITS.email, HOUSE_MESSAGES.emailInvalid)
        .refine((value) => value === '' || z.email().safeParse(value).success, HOUSE_MESSAGES.emailInvalid),
      notes: z.string().trim().max(HOUSE_FIELD_LIMITS.notes, HOUSE_MESSAGES.notesTooLong),
      isActive: z.boolean(),
    })
    .refine((values) => !isNew || values.presenceId !== '', { path: ['presenceId'], message: HOUSE_MESSAGES.dioceseRequired })
    .refine((values) => inOrder(values.establishedOn, values.closedOn), { path: ['closedOn'], message: HOUSE_MESSAGES.closedBeforeEstablished })

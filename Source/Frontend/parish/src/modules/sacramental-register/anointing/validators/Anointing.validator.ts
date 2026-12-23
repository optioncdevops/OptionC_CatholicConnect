import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'

/** The column sizes of Parish.AnointingOfTheSick (script 079) and the limits of the API validators (`SacramentLimits`, `AnointingDTOValidator`); the API is authoritative. */
export const ANOINTING_FIELD_LIMITS = Object.freeze({ code: 20, name: 100, personName: 150, book: 20, notations: 1000, remarks: 500 } as const)

/** The page size of the member picker (one search returns at most this many members). */
export const ANOINTING_MEMBER_PAGE_SIZE = 20

/** The texts of the form rules (the same as the API, `ParishMessages`). */
export const ANOINTING_MESSAGES = Object.freeze({
  codeRequired: 'Anointing Code Is Required.',
  codeTooLong: 'Anointing Code Must Be 20 Characters Or Fewer.',
  firstNameRequired: 'First Name Is Required.',
  lastNameRequired: 'Last Name Is Required.',
  nameTooLong: 'A Name Must Be 100 Characters Or Fewer.',
  personNameTooLong: 'A Parent, Godparent Or Minister Name Must Be 150 Characters Or Fewer.',
  anointingDateRequired: 'Date Of Anointing Is Required.',
  anointingDateInFuture: 'Date Of Anointing Cannot Be In The Future.',
  massDateInFuture: 'Date Of The Mass Cannot Be In The Future.',
  locationTooLong: 'Parish Or Hospital Must Be 150 Characters Or Fewer.',
  placeRequired: 'Place Is Required.',
  placeTooLong: 'Place Must Be 150 Characters Or Fewer.',
  ministerNameRequired: 'Minister Name Is Required.',
  bookTooLong: 'Book, Page And Entry Numbers Must Be 20 Characters Or Fewer.',
  notationsTooLong: 'Notations Must Be 1000 Characters Or Fewer.',
  remarksTooLong: 'Remarks Must Be 500 Characters Or Fewer.',
} as const)

const text = (max: number, message: string) => z.string().trim().max(max, message)

/**
 * The schema of the anointing of the sick form: a preview of the API validator with the same texts. `codeRequired` is true on an add when the parish types its
 * codes. No baptism is required; the server checks again that a member is anointed once per date, and the code.
 */
export const anointingSchema = (codeRequired: boolean) =>
  z
    .object({
      memberId: z.string(),
      code: text(ANOINTING_FIELD_LIMITS.code, ANOINTING_MESSAGES.codeTooLong),
      firstName: text(ANOINTING_FIELD_LIMITS.name, ANOINTING_MESSAGES.nameTooLong).min(1, ANOINTING_MESSAGES.firstNameRequired),
      middleName: text(ANOINTING_FIELD_LIMITS.name, ANOINTING_MESSAGES.nameTooLong),
      lastName: text(ANOINTING_FIELD_LIMITS.name, ANOINTING_MESSAGES.nameTooLong).min(1, ANOINTING_MESSAGES.lastNameRequired),
      anointingDate: z.string().min(1, ANOINTING_MESSAGES.anointingDateRequired),
      location: text(ANOINTING_FIELD_LIMITS.personName, ANOINTING_MESSAGES.locationTooLong),
      place: text(ANOINTING_FIELD_LIMITS.personName, ANOINTING_MESSAGES.placeTooLong).min(1, ANOINTING_MESSAGES.placeRequired),
      ministerName: text(ANOINTING_FIELD_LIMITS.personName, ANOINTING_MESSAGES.personNameTooLong).min(1, ANOINTING_MESSAGES.ministerNameRequired),
      massDate: z.string(),
      bookNumber: text(ANOINTING_FIELD_LIMITS.book, ANOINTING_MESSAGES.bookTooLong),
      bookPage: text(ANOINTING_FIELD_LIMITS.book, ANOINTING_MESSAGES.bookTooLong),
      entryNumber: text(ANOINTING_FIELD_LIMITS.book, ANOINTING_MESSAGES.bookTooLong),
      notations: text(ANOINTING_FIELD_LIMITS.notations, ANOINTING_MESSAGES.notationsTooLong),
      remarks: text(ANOINTING_FIELD_LIMITS.remarks, ANOINTING_MESSAGES.remarksTooLong),
    })
    .superRefine((v, ctx) => {
      if (codeRequired && v.code === '') ctx.addIssue({ code: 'custom', path: ['code'], message: ANOINTING_MESSAGES.codeRequired })
      if (isFutureIsoDate(v.anointingDate)) ctx.addIssue({ code: 'custom', path: ['anointingDate'], message: ANOINTING_MESSAGES.anointingDateInFuture })
      if (isFutureIsoDate(v.massDate)) ctx.addIssue({ code: 'custom', path: ['massDate'], message: ANOINTING_MESSAGES.massDateInFuture })
    })

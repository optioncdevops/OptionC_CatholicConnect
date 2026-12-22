import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'

/** The column sizes of Parish.Funeral (script 079) and the limits of the API validators (`SacramentLimits`, `FuneralDTOValidator`); the API is authoritative. */
export const FUNERAL_FIELD_LIMITS = Object.freeze({ code: 20, name: 100, personName: 150, book: 20, notations: 1000, remarks: 500 } as const)

/** The page size of the member picker (one search returns at most this many members). */
export const FUNERAL_MEMBER_PAGE_SIZE = 20

/** The texts of the form rules (the same as the API, `ParishMessages`). */
export const FUNERAL_MESSAGES = Object.freeze({
  codeRequired: 'Funeral Code Is Required.',
  codeTooLong: 'Funeral Code Must Be 20 Characters Or Fewer.',
  firstNameRequired: 'First Name Is Required.',
  lastNameRequired: 'Last Name Is Required.',
  nameTooLong: 'A Name Must Be 100 Characters Or Fewer.',
  personNameTooLong: 'A Parent, Godparent Or Minister Name Must Be 150 Characters Or Fewer.',
  deathDateRequired: 'Date Of Death Is Required.',
  deathDateInFuture: 'Date Of Death Cannot Be In The Future.',
  placeOfDeathRequired: 'Place Of Death Is Required.',
  burialDateRequired: 'Date Of Burial Is Required.',
  burialDateInFuture: 'Date Of Burial Cannot Be In The Future.',
  burialBeforeDeath: 'Date Of Burial Cannot Be Before The Date Of Death.',
  funeralTextTooLong: 'Place, Cause, Spouse And Burial Place Must Be 150 Characters Or Fewer.',
  placeRequired: 'Place Is Required.',
  placeTooLong: 'Place Must Be 150 Characters Or Fewer.',
  ministerNameRequired: 'Minister Name Is Required.',
  bookTooLong: 'Book, Page And Entry Numbers Must Be 20 Characters Or Fewer.',
  notationsTooLong: 'Notations Must Be 1000 Characters Or Fewer.',
  remarksTooLong: 'Remarks Must Be 500 Characters Or Fewer.',
} as const)

const text = (max: number, message: string) => z.string().trim().max(max, message)

/**
 * The schema of the funeral form: a preview of the API validator with the same texts. `codeRequired` is true on an add when the parish types its codes. The
 * server checks again that a member has one live funeral, and the code.
 */
export const funeralSchema = (codeRequired: boolean) =>
  z
    .object({
      memberId: z.string(),
      code: text(FUNERAL_FIELD_LIMITS.code, FUNERAL_MESSAGES.codeTooLong),
      firstName: text(FUNERAL_FIELD_LIMITS.name, FUNERAL_MESSAGES.nameTooLong).min(1, FUNERAL_MESSAGES.firstNameRequired),
      middleName: text(FUNERAL_FIELD_LIMITS.name, FUNERAL_MESSAGES.nameTooLong),
      lastName: text(FUNERAL_FIELD_LIMITS.name, FUNERAL_MESSAGES.nameTooLong).min(1, FUNERAL_MESSAGES.lastNameRequired),
      dateOfDeath: z.string().min(1, FUNERAL_MESSAGES.deathDateRequired),
      placeOfDeath: text(FUNERAL_FIELD_LIMITS.personName, FUNERAL_MESSAGES.funeralTextTooLong).min(1, FUNERAL_MESSAGES.placeOfDeathRequired),
      causeOfDeath: text(FUNERAL_FIELD_LIMITS.personName, FUNERAL_MESSAGES.funeralTextTooLong),
      spouseName: text(FUNERAL_FIELD_LIMITS.personName, FUNERAL_MESSAGES.funeralTextTooLong),
      place: text(FUNERAL_FIELD_LIMITS.personName, FUNERAL_MESSAGES.placeTooLong).min(1, FUNERAL_MESSAGES.placeRequired),
      burialDate: z.string().min(1, FUNERAL_MESSAGES.burialDateRequired),
      burialPlace: text(FUNERAL_FIELD_LIMITS.personName, FUNERAL_MESSAGES.funeralTextTooLong),
      ministerName: text(FUNERAL_FIELD_LIMITS.personName, FUNERAL_MESSAGES.personNameTooLong).min(1, FUNERAL_MESSAGES.ministerNameRequired),
      bookNumber: text(FUNERAL_FIELD_LIMITS.book, FUNERAL_MESSAGES.bookTooLong),
      bookPage: text(FUNERAL_FIELD_LIMITS.book, FUNERAL_MESSAGES.bookTooLong),
      entryNumber: text(FUNERAL_FIELD_LIMITS.book, FUNERAL_MESSAGES.bookTooLong),
      notations: text(FUNERAL_FIELD_LIMITS.notations, FUNERAL_MESSAGES.notationsTooLong),
      remarks: text(FUNERAL_FIELD_LIMITS.remarks, FUNERAL_MESSAGES.remarksTooLong),
    })
    .superRefine((v, ctx) => {
      if (codeRequired && v.code === '') ctx.addIssue({ code: 'custom', path: ['code'], message: FUNERAL_MESSAGES.codeRequired })
      if (isFutureIsoDate(v.dateOfDeath)) ctx.addIssue({ code: 'custom', path: ['dateOfDeath'], message: FUNERAL_MESSAGES.deathDateInFuture })
      if (isFutureIsoDate(v.burialDate)) ctx.addIssue({ code: 'custom', path: ['burialDate'], message: FUNERAL_MESSAGES.burialDateInFuture })
      if (v.burialDate !== '' && v.dateOfDeath !== '' && v.burialDate < v.dateOfDeath) ctx.addIssue({ code: 'custom', path: ['burialDate'], message: FUNERAL_MESSAGES.burialBeforeDeath })
    })

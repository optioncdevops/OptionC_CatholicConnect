import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'

/** The column sizes of Parish.Confirmation (script 077) and the limits of the API validators (`SacramentLimits`, `ConfirmationDTOValidator`); the API is authoritative. */
export const CONFIRMATION_FIELD_LIMITS = Object.freeze({ code: 20, name: 100, personName: 150, book: 20, notations: 1000, remarks: 500 } as const)

/** The page size of the member picker (one search returns at most this many members). */
export const CONFIRMATION_MEMBER_PAGE_SIZE = 20

/** The texts of the form rules (the same as the API, `ParishMessages`). */
export const CONFIRMATION_MESSAGES = Object.freeze({
  codeRequired: 'Confirmation Code Is Required.',
  codeTooLong: 'Confirmation Code Must Be 20 Characters Or Fewer.',
  baptismRequired: 'This Member Has No Baptism Entry Or Baptism Date.',
  firstNameRequired: 'First Name Is Required.',
  lastNameRequired: 'Last Name Is Required.',
  nameTooLong: 'A Name Must Be 100 Characters Or Fewer.',
  personNameTooLong: 'A Parent, Godparent Or Minister Name Must Be 150 Characters Or Fewer.',
  confirmationNameTooLong: 'Confirmation Name Must Be 100 Characters Or Fewer.',
  confirmationDateRequired: 'Date Of Confirmation Is Required.',
  confirmationDateInFuture: 'Date Of Confirmation Cannot Be In The Future.',
  sponsorNameTooLong: 'Sponsor Name Must Be 150 Characters Or Fewer.',
  placeRequired: 'Place Is Required.',
  placeTooLong: 'Place Must Be 150 Characters Or Fewer.',
  ministerNameRequired: 'Minister Name Is Required.',
  bookTooLong: 'Book, Page And Entry Numbers Must Be 20 Characters Or Fewer.',
  notationsTooLong: 'Notations Must Be 1000 Characters Or Fewer.',
  remarksTooLong: 'Remarks Must Be 500 Characters Or Fewer.',
} as const)

const text = (max: number, message: string) => z.string().trim().max(max, message)

/**
 * The schema of the confirmation form: a preview of the API validator with the same texts. `codeRequired` is true on an add when the parish types its codes;
 * `unbaptisedMemberId` is the id (as form text) of a member just chosen who has neither a baptism entry nor a baptism date (decision P31; the server checks it again, with the
 * one-entry rule and the code). The sponsor and the confirmation name are optional.
 */
export const confirmationSchema = (codeRequired: boolean, unbaptisedMemberId: string | undefined) =>
  z
    .object({
      memberId: z.string(),
      code: text(CONFIRMATION_FIELD_LIMITS.code, CONFIRMATION_MESSAGES.codeTooLong),
      firstName: text(CONFIRMATION_FIELD_LIMITS.name, CONFIRMATION_MESSAGES.nameTooLong).min(1, CONFIRMATION_MESSAGES.firstNameRequired),
      middleName: text(CONFIRMATION_FIELD_LIMITS.name, CONFIRMATION_MESSAGES.nameTooLong),
      lastName: text(CONFIRMATION_FIELD_LIMITS.name, CONFIRMATION_MESSAGES.nameTooLong).min(1, CONFIRMATION_MESSAGES.lastNameRequired),
      fatherName: text(CONFIRMATION_FIELD_LIMITS.personName, CONFIRMATION_MESSAGES.personNameTooLong),
      motherName: text(CONFIRMATION_FIELD_LIMITS.personName, CONFIRMATION_MESSAGES.personNameTooLong),
      confirmationName: text(CONFIRMATION_FIELD_LIMITS.name, CONFIRMATION_MESSAGES.confirmationNameTooLong),
      confirmationDate: z.string().min(1, CONFIRMATION_MESSAGES.confirmationDateRequired),
      sponsorName: text(CONFIRMATION_FIELD_LIMITS.personName, CONFIRMATION_MESSAGES.sponsorNameTooLong),
      place: text(CONFIRMATION_FIELD_LIMITS.personName, CONFIRMATION_MESSAGES.placeTooLong).min(1, CONFIRMATION_MESSAGES.placeRequired),
      ministerName: text(CONFIRMATION_FIELD_LIMITS.personName, CONFIRMATION_MESSAGES.personNameTooLong).min(1, CONFIRMATION_MESSAGES.ministerNameRequired),
      bookNumber: text(CONFIRMATION_FIELD_LIMITS.book, CONFIRMATION_MESSAGES.bookTooLong),
      bookPage: text(CONFIRMATION_FIELD_LIMITS.book, CONFIRMATION_MESSAGES.bookTooLong),
      entryNumber: text(CONFIRMATION_FIELD_LIMITS.book, CONFIRMATION_MESSAGES.bookTooLong),
      notations: text(CONFIRMATION_FIELD_LIMITS.notations, CONFIRMATION_MESSAGES.notationsTooLong),
      remarks: text(CONFIRMATION_FIELD_LIMITS.remarks, CONFIRMATION_MESSAGES.remarksTooLong),
    })
    .superRefine((v, ctx) => {
      if (codeRequired && v.code === '') ctx.addIssue({ code: 'custom', path: ['code'], message: CONFIRMATION_MESSAGES.codeRequired })
      if (unbaptisedMemberId !== undefined && v.memberId === unbaptisedMemberId) ctx.addIssue({ code: 'custom', path: ['memberId'], message: CONFIRMATION_MESSAGES.baptismRequired })
      if (isFutureIsoDate(v.confirmationDate)) ctx.addIssue({ code: 'custom', path: ['confirmationDate'], message: CONFIRMATION_MESSAGES.confirmationDateInFuture })
    })

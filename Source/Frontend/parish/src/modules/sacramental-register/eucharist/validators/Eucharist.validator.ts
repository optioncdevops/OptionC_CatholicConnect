import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'

/** The column sizes of Parish.Eucharist (script 077) and the limits of the API validators (`SacramentLimits`, `EucharistDTOValidator`); the API is authoritative. */
export const EUCHARIST_FIELD_LIMITS = Object.freeze({ code: 20, name: 100, personName: 150, book: 20, notations: 1000, remarks: 500 } as const)

/** The page size of the member picker (one search returns at most this many members). */
export const EUCHARIST_MEMBER_PAGE_SIZE = 20

/** The texts of the form rules (the same as the API, `ParishMessages`). */
export const EUCHARIST_MESSAGES = Object.freeze({
  codeRequired: 'Eucharist Code Is Required.',
  codeTooLong: 'Eucharist Code Must Be 20 Characters Or Fewer.',
  baptismRequired: 'This Member Has No Baptism Entry Or Baptism Date.',
  firstNameRequired: 'First Name Is Required.',
  lastNameRequired: 'Last Name Is Required.',
  nameTooLong: 'A Name Must Be 100 Characters Or Fewer.',
  personNameTooLong: 'A Parent, Godparent Or Minister Name Must Be 150 Characters Or Fewer.',
  eucharistDateRequired: 'Date Of Holy Eucharist Is Required.',
  eucharistDateInFuture: 'Date Of Holy Eucharist Cannot Be In The Future.',
  reconciliationAfterEucharist: 'Date Of Reconciliation Cannot Be After The Date Of Holy Eucharist.',
  placeRequired: 'Place Is Required.',
  placeTooLong: 'Place Must Be 150 Characters Or Fewer.',
  ministerNameRequired: 'Minister Name Is Required.',
  bookTooLong: 'Book, Page And Entry Numbers Must Be 20 Characters Or Fewer.',
  notationsTooLong: 'Notations Must Be 1000 Characters Or Fewer.',
  remarksTooLong: 'Remarks Must Be 500 Characters Or Fewer.',
} as const)

const text = (max: number, message: string) => z.string().trim().max(max, message)

/**
 * The schema of the holy eucharist form: a preview of the API validator with the same texts. `codeRequired` is true on an add when the parish types its codes;
 * `unbaptisedMemberId` is the id (as form text) of a member just chosen who has neither a baptism entry nor a baptism date (decision P31; the server checks it again, with the
 * one-entry rule and the code).
 */
export const eucharistSchema = (codeRequired: boolean, unbaptisedMemberId: string | undefined) =>
  z
    .object({
      memberId: z.string(),
      code: text(EUCHARIST_FIELD_LIMITS.code, EUCHARIST_MESSAGES.codeTooLong),
      firstName: text(EUCHARIST_FIELD_LIMITS.name, EUCHARIST_MESSAGES.nameTooLong).min(1, EUCHARIST_MESSAGES.firstNameRequired),
      middleName: text(EUCHARIST_FIELD_LIMITS.name, EUCHARIST_MESSAGES.nameTooLong),
      lastName: text(EUCHARIST_FIELD_LIMITS.name, EUCHARIST_MESSAGES.nameTooLong).min(1, EUCHARIST_MESSAGES.lastNameRequired),
      fatherName: text(EUCHARIST_FIELD_LIMITS.personName, EUCHARIST_MESSAGES.personNameTooLong),
      motherName: text(EUCHARIST_FIELD_LIMITS.personName, EUCHARIST_MESSAGES.personNameTooLong),
      eucharistDate: z.string().min(1, EUCHARIST_MESSAGES.eucharistDateRequired),
      reconciliationDate: z.string(),
      place: text(EUCHARIST_FIELD_LIMITS.personName, EUCHARIST_MESSAGES.placeTooLong).min(1, EUCHARIST_MESSAGES.placeRequired),
      ministerName: text(EUCHARIST_FIELD_LIMITS.personName, EUCHARIST_MESSAGES.personNameTooLong).min(1, EUCHARIST_MESSAGES.ministerNameRequired),
      bookNumber: text(EUCHARIST_FIELD_LIMITS.book, EUCHARIST_MESSAGES.bookTooLong),
      bookPage: text(EUCHARIST_FIELD_LIMITS.book, EUCHARIST_MESSAGES.bookTooLong),
      entryNumber: text(EUCHARIST_FIELD_LIMITS.book, EUCHARIST_MESSAGES.bookTooLong),
      notations: text(EUCHARIST_FIELD_LIMITS.notations, EUCHARIST_MESSAGES.notationsTooLong),
      remarks: text(EUCHARIST_FIELD_LIMITS.remarks, EUCHARIST_MESSAGES.remarksTooLong),
    })
    .superRefine((v, ctx) => {
      if (codeRequired && v.code === '') ctx.addIssue({ code: 'custom', path: ['code'], message: EUCHARIST_MESSAGES.codeRequired })
      if (unbaptisedMemberId !== undefined && v.memberId === unbaptisedMemberId) ctx.addIssue({ code: 'custom', path: ['memberId'], message: EUCHARIST_MESSAGES.baptismRequired })
      if (isFutureIsoDate(v.eucharistDate)) ctx.addIssue({ code: 'custom', path: ['eucharistDate'], message: EUCHARIST_MESSAGES.eucharistDateInFuture })
      if (v.reconciliationDate !== '' && v.eucharistDate !== '' && v.reconciliationDate > v.eucharistDate) ctx.addIssue({ code: 'custom', path: ['reconciliationDate'], message: EUCHARIST_MESSAGES.reconciliationAfterEucharist })
    })

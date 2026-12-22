import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'

/** The column sizes of Parish.Baptism (script 076) and the limits of the API validators (`SacramentLimits`, `BaptismDTOValidator`); the API is authoritative. */
export const BAPTISM_FIELD_LIMITS = Object.freeze({ code: 20, name: 100, personName: 150, book: 20, notations: 1000, remarks: 500 } as const)

/** The page size of the member picker (one search returns at most this many members). */
export const MEMBER_SEARCH_PAGE_SIZE = 20

/** The texts of the form rules (the same as the API validators, `ParishMessages`). */
export const BAPTISM_MESSAGES = Object.freeze({
  codeRequired: 'Baptism Code Is Required.',
  codeTooLong: 'Baptism Code Must Be 20 Characters Or Fewer.',
  firstNameRequired: 'First Name Is Required.',
  lastNameRequired: 'Last Name Is Required.',
  nameTooLong: 'A Name Must Be 100 Characters Or Fewer.',
  genderRequired: 'Gender Is Required.',
  dateOfBirthInFuture: 'Date Of Birth Cannot Be In The Future.',
  placeOfBirthTooLong: 'Place Of Birth Must Be 150 Characters Or Fewer.',
  fatherNameRequired: 'Father Name Is Required.',
  motherNameRequired: 'Mother Name Is Required.',
  personNameTooLong: 'A Parent, Godparent Or Minister Name Must Be 150 Characters Or Fewer.',
  baptismNameRequired: 'Baptism Name Is Required.',
  baptismNameTooLong: 'Baptism Name Must Be 100 Characters Or Fewer.',
  baptismDateRequired: 'Date Of Baptism Is Required.',
  baptismDateInFuture: 'Date Of Baptism Cannot Be In The Future.',
  baptismBeforeBirth: 'Date Of Baptism Cannot Be Before The Date Of Birth.',
  placeRequired: 'Place Is Required.',
  placeTooLong: 'Place Must Be 150 Characters Or Fewer.',
  ministerNameRequired: 'Minister Name Is Required.',
  godparentRequired: 'God Father Name Or God Mother Name Is Required.',
  bookTooLong: 'Book, Page And Entry Numbers Must Be 20 Characters Or Fewer.',
  notationsTooLong: 'Notations Must Be 1000 Characters Or Fewer.',
  remarksTooLong: 'Remarks Must Be 500 Characters Or Fewer.',
} as const)

const text = (max: number, message: string) => z.string().trim().max(max, message)

/**
 * The schema of the baptism form: a preview of the API validator with the same texts. `codeRequired` is true on an add when the parish types its codes. A
 * godfather or a godmother is required (canon 872 to 873). The server checks everything again, and also that the member is of the parish, has no other baptism
 * and that the code is free.
 */
export const baptismSchema = (codeRequired: boolean) =>
  z
    .object({
      memberId: z.string(),
      code: text(BAPTISM_FIELD_LIMITS.code, BAPTISM_MESSAGES.codeTooLong),
      firstName: text(BAPTISM_FIELD_LIMITS.name, BAPTISM_MESSAGES.nameTooLong).min(1, BAPTISM_MESSAGES.firstNameRequired),
      middleName: text(BAPTISM_FIELD_LIMITS.name, BAPTISM_MESSAGES.nameTooLong),
      lastName: text(BAPTISM_FIELD_LIMITS.name, BAPTISM_MESSAGES.nameTooLong).min(1, BAPTISM_MESSAGES.lastNameRequired),
      gender: z.string().min(1, BAPTISM_MESSAGES.genderRequired),
      dateOfBirth: z.string(),
      placeOfBirth: text(BAPTISM_FIELD_LIMITS.personName, BAPTISM_MESSAGES.placeOfBirthTooLong),
      fatherName: text(BAPTISM_FIELD_LIMITS.personName, BAPTISM_MESSAGES.personNameTooLong).min(1, BAPTISM_MESSAGES.fatherNameRequired),
      motherName: text(BAPTISM_FIELD_LIMITS.personName, BAPTISM_MESSAGES.personNameTooLong).min(1, BAPTISM_MESSAGES.motherNameRequired),
      baptismName: text(BAPTISM_FIELD_LIMITS.name, BAPTISM_MESSAGES.baptismNameTooLong).min(1, BAPTISM_MESSAGES.baptismNameRequired),
      baptismDate: z.string().min(1, BAPTISM_MESSAGES.baptismDateRequired),
      place: text(BAPTISM_FIELD_LIMITS.personName, BAPTISM_MESSAGES.placeTooLong).min(1, BAPTISM_MESSAGES.placeRequired),
      ministerName: text(BAPTISM_FIELD_LIMITS.personName, BAPTISM_MESSAGES.personNameTooLong).min(1, BAPTISM_MESSAGES.ministerNameRequired),
      godfatherName: text(BAPTISM_FIELD_LIMITS.personName, BAPTISM_MESSAGES.personNameTooLong),
      godmotherName: text(BAPTISM_FIELD_LIMITS.personName, BAPTISM_MESSAGES.personNameTooLong),
      bookNumber: text(BAPTISM_FIELD_LIMITS.book, BAPTISM_MESSAGES.bookTooLong),
      bookPage: text(BAPTISM_FIELD_LIMITS.book, BAPTISM_MESSAGES.bookTooLong),
      entryNumber: text(BAPTISM_FIELD_LIMITS.book, BAPTISM_MESSAGES.bookTooLong),
      notations: text(BAPTISM_FIELD_LIMITS.notations, BAPTISM_MESSAGES.notationsTooLong),
      remarks: text(BAPTISM_FIELD_LIMITS.remarks, BAPTISM_MESSAGES.remarksTooLong),
    })
    .superRefine((v, ctx) => {
      if (codeRequired && v.code === '') ctx.addIssue({ code: 'custom', path: ['code'], message: BAPTISM_MESSAGES.codeRequired })
      if (isFutureIsoDate(v.dateOfBirth)) ctx.addIssue({ code: 'custom', path: ['dateOfBirth'], message: BAPTISM_MESSAGES.dateOfBirthInFuture })
      if (isFutureIsoDate(v.baptismDate)) ctx.addIssue({ code: 'custom', path: ['baptismDate'], message: BAPTISM_MESSAGES.baptismDateInFuture })
      else if (v.dateOfBirth !== '' && v.baptismDate !== '' && v.baptismDate < v.dateOfBirth) ctx.addIssue({ code: 'custom', path: ['baptismDate'], message: BAPTISM_MESSAGES.baptismBeforeBirth })
      if (v.godfatherName === '' && v.godmotherName === '') ctx.addIssue({ code: 'custom', path: ['godfatherName'], message: BAPTISM_MESSAGES.godparentRequired })
    })

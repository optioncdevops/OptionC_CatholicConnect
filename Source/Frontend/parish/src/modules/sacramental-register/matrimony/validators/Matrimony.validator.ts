import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'

/** The column sizes of Parish.Matrimony (script 078) and the limits of the API validators (`SacramentLimits`, `MatrimonyDTOValidator`); the API is authoritative. */
export const MATRIMONY_FIELD_LIMITS = Object.freeze({ code: 20, name: 100, personName: 150, book: 20, notations: 1000, remarks: 500 } as const)

/** The page size of the member pickers (one search returns at most this many members). */
export const MATRIMONY_MEMBER_PAGE_SIZE = 20

/** The texts of the form rules (the same as the API, `ParishMessages`). */
export const MATRIMONY_MESSAGES = Object.freeze({
  codeRequired: 'Matrimony Code Is Required.',
  codeTooLong: 'Matrimony Code Must Be 20 Characters Or Fewer.',
  spouseBaptismRequired: 'The Groom Or The Bride Has No Baptism Entry Or Baptism Date.',
  sameMember: 'The Groom And The Bride Cannot Be The Same Member.',
  groomFirstNameRequired: 'Groom First Name Is Required.',
  groomLastNameRequired: 'Groom Last Name Is Required.',
  brideFirstNameRequired: 'Bride First Name Is Required.',
  brideLastNameRequired: 'Bride Last Name Is Required.',
  nameTooLong: 'A Name Must Be 100 Characters Or Fewer.',
  personNameTooLong: 'A Parent, Godparent Or Minister Name Must Be 150 Characters Or Fewer.',
  birthAfterMarriage: 'A Date Of Birth Must Be Before The Date Of Marriage.',
  marriageDateRequired: 'Date Of Marriage Is Required.',
  marriageDateInFuture: 'Date Of Marriage Cannot Be In The Future.',
  firstWitnessRequired: 'Witness 1 Is Required.',
  secondWitnessRequired: 'Witness 2 Is Required.',
  placeRequired: 'Place Is Required.',
  placeTooLong: 'Place Must Be 150 Characters Or Fewer.',
  ministerNameRequired: 'Minister Name Is Required.',
  bookTooLong: 'Book, Page And Entry Numbers Must Be 20 Characters Or Fewer.',
  notationsTooLong: 'Notations Must Be 1000 Characters Or Fewer.',
  remarksTooLong: 'Remarks Must Be 500 Characters Or Fewer.',
} as const)

const text = (max: number, message: string) => z.string().trim().max(max, message)

/**
 * The schema of the matrimony form: a preview of the API validator with the same texts. `codeRequired` is true on an add when the parish types its codes;
 * `unbaptisedMemberIds` holds the ids (as form text) of the members just chosen as groom or bride who have neither a baptism entry nor a baptism date (decision
 * P31; the server checks it again, with the date rule and the code).
 */
export const matrimonySchema = (codeRequired: boolean, unbaptisedMemberIds: readonly string[]) =>
  z
    .object({
      code: text(MATRIMONY_FIELD_LIMITS.code, MATRIMONY_MESSAGES.codeTooLong),
      groomMemberId: z.string(),
      groomFirstName: text(MATRIMONY_FIELD_LIMITS.name, MATRIMONY_MESSAGES.nameTooLong).min(1, MATRIMONY_MESSAGES.groomFirstNameRequired),
      groomMiddleName: text(MATRIMONY_FIELD_LIMITS.name, MATRIMONY_MESSAGES.nameTooLong),
      groomLastName: text(MATRIMONY_FIELD_LIMITS.name, MATRIMONY_MESSAGES.nameTooLong).min(1, MATRIMONY_MESSAGES.groomLastNameRequired),
      groomDateOfBirth: z.string(),
      groomFatherName: text(MATRIMONY_FIELD_LIMITS.personName, MATRIMONY_MESSAGES.personNameTooLong),
      groomMotherName: text(MATRIMONY_FIELD_LIMITS.personName, MATRIMONY_MESSAGES.personNameTooLong),
      brideMemberId: z.string(),
      brideFirstName: text(MATRIMONY_FIELD_LIMITS.name, MATRIMONY_MESSAGES.nameTooLong).min(1, MATRIMONY_MESSAGES.brideFirstNameRequired),
      brideMiddleName: text(MATRIMONY_FIELD_LIMITS.name, MATRIMONY_MESSAGES.nameTooLong),
      brideLastName: text(MATRIMONY_FIELD_LIMITS.name, MATRIMONY_MESSAGES.nameTooLong).min(1, MATRIMONY_MESSAGES.brideLastNameRequired),
      brideDateOfBirth: z.string(),
      brideFatherName: text(MATRIMONY_FIELD_LIMITS.personName, MATRIMONY_MESSAGES.personNameTooLong),
      brideMotherName: text(MATRIMONY_FIELD_LIMITS.personName, MATRIMONY_MESSAGES.personNameTooLong),
      marriageDate: z.string().min(1, MATRIMONY_MESSAGES.marriageDateRequired),
      firstWitnessName: text(MATRIMONY_FIELD_LIMITS.personName, MATRIMONY_MESSAGES.personNameTooLong).min(1, MATRIMONY_MESSAGES.firstWitnessRequired),
      secondWitnessName: text(MATRIMONY_FIELD_LIMITS.personName, MATRIMONY_MESSAGES.personNameTooLong).min(1, MATRIMONY_MESSAGES.secondWitnessRequired),
      place: text(MATRIMONY_FIELD_LIMITS.personName, MATRIMONY_MESSAGES.placeTooLong).min(1, MATRIMONY_MESSAGES.placeRequired),
      ministerName: text(MATRIMONY_FIELD_LIMITS.personName, MATRIMONY_MESSAGES.personNameTooLong).min(1, MATRIMONY_MESSAGES.ministerNameRequired),
      bookNumber: text(MATRIMONY_FIELD_LIMITS.book, MATRIMONY_MESSAGES.bookTooLong),
      bookPage: text(MATRIMONY_FIELD_LIMITS.book, MATRIMONY_MESSAGES.bookTooLong),
      entryNumber: text(MATRIMONY_FIELD_LIMITS.book, MATRIMONY_MESSAGES.bookTooLong),
      notations: text(MATRIMONY_FIELD_LIMITS.notations, MATRIMONY_MESSAGES.notationsTooLong),
      remarks: text(MATRIMONY_FIELD_LIMITS.remarks, MATRIMONY_MESSAGES.remarksTooLong),
    })
    .superRefine((v, ctx) => {
      if (codeRequired && v.code === '') ctx.addIssue({ code: 'custom', path: ['code'], message: MATRIMONY_MESSAGES.codeRequired })
      if (v.groomMemberId !== '' && unbaptisedMemberIds.includes(v.groomMemberId)) ctx.addIssue({ code: 'custom', path: ['groomMemberId'], message: MATRIMONY_MESSAGES.spouseBaptismRequired })
      if (v.brideMemberId !== '' && unbaptisedMemberIds.includes(v.brideMemberId)) ctx.addIssue({ code: 'custom', path: ['brideMemberId'], message: MATRIMONY_MESSAGES.spouseBaptismRequired })
      if (v.groomMemberId !== '' && v.groomMemberId === v.brideMemberId) ctx.addIssue({ code: 'custom', path: ['brideMemberId'], message: MATRIMONY_MESSAGES.sameMember })
      if (isFutureIsoDate(v.marriageDate)) ctx.addIssue({ code: 'custom', path: ['marriageDate'], message: MATRIMONY_MESSAGES.marriageDateInFuture })
      if (v.groomDateOfBirth !== '' && v.marriageDate !== '' && v.groomDateOfBirth >= v.marriageDate) ctx.addIssue({ code: 'custom', path: ['groomDateOfBirth'], message: MATRIMONY_MESSAGES.birthAfterMarriage })
      if (v.brideDateOfBirth !== '' && v.marriageDate !== '' && v.brideDateOfBirth >= v.marriageDate) ctx.addIssue({ code: 'custom', path: ['brideDateOfBirth'], message: MATRIMONY_MESSAGES.birthAfterMarriage })
    })

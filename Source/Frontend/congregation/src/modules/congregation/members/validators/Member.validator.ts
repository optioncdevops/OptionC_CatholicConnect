import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'

/*
 * Form rules of the portal member screens: previews of the DPCommon validators (`ReligiousPersonBaseDTOValidator` for the person, `CongregationMemberDTOValidator`,
 * the formation row validator, `CongregationAssignmentDTOValidator`, `CongregationAbsenceDTOValidator` and their End / Return validators), which are authoritative.
 * Whether the presence is the congregation's, the role may add, transfer or assign, the place is in the diocese or the absences overlap is decided by the server.
 */

/** Column sizes of dbo.ReligiousPerson (script 072), dbo.CongregationMember (script 153) and the transfer note (assumed 1000, like the other notes). */
export const MEMBER_FIELD_LIMITS = Object.freeze({ name: 100, email: 255, phone: 20, address: 255, city: 100, zip: 20, notes: 2000, transferNotes: 1000 } as const)

/** Column sizes of dbo.ReligiousPersonFormation (script 072). */
export const FORMATION_FIELD_LIMITS = Object.freeze({ institution: 200, headOfInstitution: 50, place: 150 } as const)

/** Column sizes of dbo.CongregationAssignment and dbo.CongregationAbsence (script 302). */
export const ASSIGNMENT_FIELD_LIMITS = Object.freeze({ placeName: 200, city: 100, roleNote: 100, hostInstitution: 200, address: 255, phone: 20, email: 255, notes: 1000 } as const)

/** The texts of the member and transfer rules, the same as the server's. */
export const MEMBER_MESSAGES = Object.freeze({
  dioceseRequired: 'Diocese Is Required.',
  kindInvalid: 'Select A Valid Kind.',
  firstNameRequired: 'First Name Is Required.',
  lastNameRequired: 'Last Name Is Required.',
  personNameTooLong: 'A Name Must Be 100 Characters Or Fewer.',
  dateOfBirthRequired: 'Date Of Birth Is Required.',
  dateOfBirthInFuture: 'Date Of Birth Cannot Be In The Future.',
  emailRequired: 'Email Is Required.',
  emailInvalid: 'Enter A Valid Email Address.',
  mobileInvalid: 'Enter A Mobile Number As (999) 999-9999.',
  addressTooLong: 'An Address Line Must Be 255 Characters Or Fewer.',
  cityTooLong: 'City Must Be 100 Characters Or Fewer.',
  zipInvalid: 'Enter A Valid Zip Code.',
  statusInvalid: 'Select A Valid Status.',
  entryDateInFuture: 'Entry Date Cannot Be In The Future.',
  firstProfessionInFuture: 'First Profession Date Cannot Be In The Future.',
  perpetualProfessionInFuture: 'Perpetual Profession Date Cannot Be In The Future.',
  statusDateInFuture: 'Status Date Cannot Be In The Future.',
  firstProfessionBeforeEntry: 'First Profession Date Cannot Be Before Entry Date.',
  perpetualProfessionBeforeFirst: 'Perpetual Profession Date Cannot Be Before First Profession Date.',
  perpetualProfessionBeforeEntry: 'Perpetual Profession Date Cannot Be Before Entry Date.',
  notesTooLong: 'Notes Must Be 2000 Characters Or Fewer.',
  transferDioceseRequired: 'Diocese Is Required.',
  transferSameDiocese: 'Choose A Diocese Other Than The Current One.',
  transferDateRequired: 'Transfer Date Is Required.',
  transferDateInFuture: 'Transfer Date Cannot Be In The Future.',
  transferNotesTooLong: 'Notes Must Be 1000 Characters Or Fewer.',
} as const)

/** The texts of the formation row rules (the same as the Religious Men / Women forms). */
export const FORMATION_MESSAGES = Object.freeze({
  formationStageRequired: 'Formation Stage Is Required.',
  institutionRequired: 'Institution Is Required.',
  institutionTooLong: 'Institution Must Be 200 Characters Or Fewer.',
  headOfInstitutionRequired: 'Head Of Institution Is Required.',
  headOfInstitutionTooLong: 'Head Of Institution Must Be 50 Characters Or Fewer.',
  dateFromRequired: 'Date From Is Required.',
  dateToRequired: 'Date To Is Required.',
  formationDateInFuture: 'A Formation Date Cannot Be In The Future.',
  formationDateOrder: 'Date To Cannot Be Before Date From.',
  placeTooLong: 'Place Must Be 150 Characters Or Fewer.',
} as const)

/** The texts of the assignment and absence rules, the same as the server's. */
export const ASSIGNMENT_MESSAGES = Object.freeze({
  memberRequired: 'Member Is Required.',
  kindInvalid: 'Select A Valid Assignment Kind.',
  placeRequired: 'Place Is Required.',
  placeNameTooLong: 'Place Name Must Be 200 Characters Or Fewer.',
  cityTooLong: 'City Must Be 100 Characters Or Fewer.',
  roleRequired: 'Role Is Required.',
  jobRoleRequired: 'Job Role Is Required.',
  roleNoteRequired: 'Role Note Is Required For The Role Other.',
  roleNoteTooLong: 'Role Note Must Be 100 Characters Or Fewer.',
  startDateRequired: 'Start Date Is Required.',
  expectedEndDateRequired: 'Expected End Date Is Required For A Temporary Assignment.',
  expectedEndDateBeforeStart: 'Expected End Date Cannot Be Before Start Date.',
  notesTooLong: 'Notes Must Be 1000 Characters Or Fewer.',
  endDateRequired: 'End Date Is Required.',
  endDateInFuture: 'End Date Cannot Be In The Future.',
  endDateBeforeStart: 'End Date Cannot Be Before Start Date.',
  purposeRequired: 'Purpose Is Required.',
  countryRequired: 'Country Is Required.',
  cityRequired: 'City Is Required.',
  hostInstitutionTooLong: 'Host Institution Must Be 200 Characters Or Fewer.',
  addressTooLong: 'Address Must Be 255 Characters Or Fewer.',
  phoneInvalid: 'Enter A Phone Number As (999) 999-9999.',
  emailInvalid: 'Enter A Valid Email Address.',
  expectedReturnBeforeStart: 'Expected Return Date Cannot Be Before Start Date.',
  returnBeforeStart: 'Return Date Cannot Be Before Start Date.',
  returnDateRequired: 'Return Date Is Required.',
  returnDateInFuture: 'Return Date Cannot Be In The Future.',
} as const)

/** The member kinds a portal member may have (1 Priest, 2 Brother, 3 Seminarian, 4 Sister) and the statuses (1 to 7). */
const MEMBER_KINDS = ['1', '2', '3', '4']
const MEMBER_STATUS = /^[1-7]$/

/** A US phone number as the form shapes it while it is typed: exactly ten digits as `(999) 999-9999`. */
const PHONE_PATTERN = /^\(\d{3}\) \d{3}-\d{4}$/
const ZIP_PATTERN = /^\d{5}(-\d{4})?$/

/** The kinds whose place is chosen from a list (residence, congregation work, parish institution, parish) and those typed (office, other / external). */
const LIST_KINDS = ['1', '2', '4']
const INSTITUTION_KIND = '2'
const PLACE_KINDS = ['5', '6']

/** The role Other (`dbo.CongregationRole.Id` 19): it needs a role note. */
const ROLE_OTHER = '19'

const notFuture = (message: string) => z.string().refine((value) => value === '' || !isFutureIsoDate(value), message)

const optionalEmail = (message: string) =>
  z
    .string()
    .trim()
    .max(MEMBER_FIELD_LIMITS.email, message)
    .refine((value) => value === '' || z.email().safeParse(value).success, message)

/** `later` is not before `earlier` when both are filled (`yyyy-MM-dd` compares as text). */
const inOrder = (earlier: string, later: string) => earlier === '' || later === '' || later >= earlier

/** The member form; `isNew` asks for the diocese (an existing member moves only by Transfer). */
export const memberSchema = (isNew: boolean) =>
  z
    .object({
      presenceId: z.string(),
      memberKind: z.string().refine((value) => MEMBER_KINDS.includes(value), MEMBER_MESSAGES.kindInvalid),
      firstName: z.string().trim().min(1, MEMBER_MESSAGES.firstNameRequired).max(MEMBER_FIELD_LIMITS.name, MEMBER_MESSAGES.personNameTooLong),
      lastName: z.string().trim().min(1, MEMBER_MESSAGES.lastNameRequired).max(MEMBER_FIELD_LIMITS.name, MEMBER_MESSAGES.personNameTooLong),
      dateOfBirth: z.string().min(1, MEMBER_MESSAGES.dateOfBirthRequired).refine((value) => !isFutureIsoDate(value), MEMBER_MESSAGES.dateOfBirthInFuture),
      email: z.string().trim().min(1, MEMBER_MESSAGES.emailRequired).pipe(optionalEmail(MEMBER_MESSAGES.emailInvalid)),
      mobile: z.string().trim().refine((value) => value === '' || PHONE_PATTERN.test(value), MEMBER_MESSAGES.mobileInvalid),
      addressLine1: z.string().trim().max(MEMBER_FIELD_LIMITS.address, MEMBER_MESSAGES.addressTooLong),
      addressLine2: z.string().trim().max(MEMBER_FIELD_LIMITS.address, MEMBER_MESSAGES.addressTooLong),
      city: z.string().trim().max(MEMBER_FIELD_LIMITS.city, MEMBER_MESSAGES.cityTooLong),
      zipCode: z.string().trim().refine((value) => value === '' || ZIP_PATTERN.test(value), MEMBER_MESSAGES.zipInvalid),
      entryDate: notFuture(MEMBER_MESSAGES.entryDateInFuture),
      firstProfessionDate: notFuture(MEMBER_MESSAGES.firstProfessionInFuture),
      perpetualProfessionDate: notFuture(MEMBER_MESSAGES.perpetualProfessionInFuture),
      memberStatus: z.string().refine((value) => MEMBER_STATUS.test(value), MEMBER_MESSAGES.statusInvalid),
      statusDate: notFuture(MEMBER_MESSAGES.statusDateInFuture),
      notes: z.string().trim().max(MEMBER_FIELD_LIMITS.notes, MEMBER_MESSAGES.notesTooLong),
    })
    .refine((values) => !isNew || values.presenceId !== '', { path: ['presenceId'], message: MEMBER_MESSAGES.dioceseRequired })
    .refine((values) => inOrder(values.entryDate, values.firstProfessionDate), { path: ['firstProfessionDate'], message: MEMBER_MESSAGES.firstProfessionBeforeEntry })
    .refine((values) => inOrder(values.firstProfessionDate, values.perpetualProfessionDate), { path: ['perpetualProfessionDate'], message: MEMBER_MESSAGES.perpetualProfessionBeforeFirst })
    .refine((values) => inOrder(values.entryDate, values.perpetualProfessionDate), { path: ['perpetualProfessionDate'], message: MEMBER_MESSAGES.perpetualProfessionBeforeEntry })

/** The Transfer dialog: another presence of the congregation, the date (not in the future) and a note. */
export const memberTransferSchema = (currentPresenceId: number) =>
  z.object({
    presenceId: z
      .string()
      .min(1, MEMBER_MESSAGES.transferDioceseRequired)
      .refine((value) => value !== String(currentPresenceId), MEMBER_MESSAGES.transferSameDiocese),
    transferDate: z.string().min(1, MEMBER_MESSAGES.transferDateRequired).refine((value) => !isFutureIsoDate(value), MEMBER_MESSAGES.transferDateInFuture),
    notes: z.string().trim().max(MEMBER_FIELD_LIMITS.transferNotes, MEMBER_MESSAGES.transferNotesTooLong),
  })

/** The formation stage form: stage, institution, head, both dates (not in the future, in order) and the place. */
export const formationStageSchema = z
  .object({
    formationStageId: z.string().min(1, FORMATION_MESSAGES.formationStageRequired),
    institution: z.string().trim().min(1, FORMATION_MESSAGES.institutionRequired).max(FORMATION_FIELD_LIMITS.institution, FORMATION_MESSAGES.institutionTooLong),
    headOfInstitution: z.string().trim().min(1, FORMATION_MESSAGES.headOfInstitutionRequired).max(FORMATION_FIELD_LIMITS.headOfInstitution, FORMATION_MESSAGES.headOfInstitutionTooLong),
    dateFrom: z.string().min(1, FORMATION_MESSAGES.dateFromRequired).refine((value) => !isFutureIsoDate(value), FORMATION_MESSAGES.formationDateInFuture),
    dateTo: z.string().min(1, FORMATION_MESSAGES.dateToRequired).refine((value) => !isFutureIsoDate(value), FORMATION_MESSAGES.formationDateInFuture),
    place: z.string().trim().max(FORMATION_FIELD_LIMITS.place, FORMATION_MESSAGES.placeTooLong),
  })
  .refine((values) => inOrder(values.dateFrom, values.dateTo), { path: ['dateTo'], message: FORMATION_MESSAGES.formationDateOrder })

/** The assignment form; `needsMember` when it is opened from the Assignments page (the member is chosen there). */
export const assignmentSchema = (needsMember: boolean) =>
  z
    .object({
      memberId: z.string(),
      assignmentKind: z.string().refine((value) => [...LIST_KINDS, ...PLACE_KINDS].includes(value), ASSIGNMENT_MESSAGES.kindInvalid),
      targetId: z.string(),
      placeName: z.string().trim().max(ASSIGNMENT_FIELD_LIMITS.placeName, ASSIGNMENT_MESSAGES.placeNameTooLong),
      placeCity: z.string().trim().max(ASSIGNMENT_FIELD_LIMITS.city, ASSIGNMENT_MESSAGES.cityTooLong),
      placeCountryId: z.string(),
      roleId: z.string(),
      roleNote: z.string().trim().max(ASSIGNMENT_FIELD_LIMITS.roleNote, ASSIGNMENT_MESSAGES.roleNoteTooLong),
      isTemporary: z.boolean(),
      expectedEndDate: z.string(),
      startDate: z.string().min(1, ASSIGNMENT_MESSAGES.startDateRequired),
      notes: z.string().trim().max(ASSIGNMENT_FIELD_LIMITS.notes, ASSIGNMENT_MESSAGES.notesTooLong),
    })
    .refine((values) => !needsMember || values.memberId !== '', { path: ['memberId'], message: ASSIGNMENT_MESSAGES.memberRequired })
    .refine((values) => !LIST_KINDS.includes(values.assignmentKind) || values.targetId !== '', { path: ['targetId'], message: ASSIGNMENT_MESSAGES.placeRequired })
    .refine((values) => !PLACE_KINDS.includes(values.assignmentKind) || values.placeName.trim() !== '', { path: ['placeName'], message: ASSIGNMENT_MESSAGES.placeRequired })
    .refine((values) => values.assignmentKind === INSTITUTION_KIND || values.roleId !== '', { path: ['roleId'], message: ASSIGNMENT_MESSAGES.roleRequired })
    .refine((values) => values.assignmentKind !== INSTITUTION_KIND || values.roleId !== '', { path: ['roleId'], message: ASSIGNMENT_MESSAGES.jobRoleRequired })
    .refine((values) => values.assignmentKind === INSTITUTION_KIND || values.roleId !== ROLE_OTHER || values.roleNote.trim() !== '', { path: ['roleNote'], message: ASSIGNMENT_MESSAGES.roleNoteRequired })
    .refine((values) => !values.isTemporary || values.expectedEndDate !== '', { path: ['expectedEndDate'], message: ASSIGNMENT_MESSAGES.expectedEndDateRequired })
    .refine((values) => !values.isTemporary || inOrder(values.startDate, values.expectedEndDate), { path: ['expectedEndDate'], message: ASSIGNMENT_MESSAGES.expectedEndDateBeforeStart })

/** The End Assignment dialog: the end date is required, not in the future and not before the assignment's start date. */
export const assignmentEndSchema = (startDate: string) =>
  z.object({
    endDate: z
      .string()
      .min(1, ASSIGNMENT_MESSAGES.endDateRequired)
      .refine((value) => !isFutureIsoDate(value), ASSIGNMENT_MESSAGES.endDateInFuture)
      .refine((value) => inOrder(startDate, value), ASSIGNMENT_MESSAGES.endDateBeforeStart),
  })

/** The absence form; `needsMember` when it is opened from the Away & Abroad page. */
export const absenceSchema = (needsMember: boolean) =>
  z
    .object({
      memberId: z.string(),
      absencePurposeId: z.string().min(1, ASSIGNMENT_MESSAGES.purposeRequired),
      countryId: z.string().min(1, ASSIGNMENT_MESSAGES.countryRequired),
      city: z.string().trim().min(1, ASSIGNMENT_MESSAGES.cityRequired).max(ASSIGNMENT_FIELD_LIMITS.city, ASSIGNMENT_MESSAGES.cityTooLong),
      hostInstitution: z.string().trim().max(ASSIGNMENT_FIELD_LIMITS.hostInstitution, ASSIGNMENT_MESSAGES.hostInstitutionTooLong),
      addressAbroad: z.string().trim().max(ASSIGNMENT_FIELD_LIMITS.address, ASSIGNMENT_MESSAGES.addressTooLong),
      contactPhone: z.string().trim().refine((value) => value === '' || PHONE_PATTERN.test(value), ASSIGNMENT_MESSAGES.phoneInvalid),
      contactEmail: optionalEmail(ASSIGNMENT_MESSAGES.emailInvalid),
      startDate: z.string().min(1, ASSIGNMENT_MESSAGES.startDateRequired),
      expectedReturnDate: z.string(),
      returnDate: notFuture(ASSIGNMENT_MESSAGES.returnDateInFuture),
      notes: z.string().trim().max(ASSIGNMENT_FIELD_LIMITS.notes, ASSIGNMENT_MESSAGES.notesTooLong),
    })
    .refine((values) => !needsMember || values.memberId !== '', { path: ['memberId'], message: ASSIGNMENT_MESSAGES.memberRequired })
    .refine((values) => inOrder(values.startDate, values.expectedReturnDate), { path: ['expectedReturnDate'], message: ASSIGNMENT_MESSAGES.expectedReturnBeforeStart })
    .refine((values) => inOrder(values.startDate, values.returnDate), { path: ['returnDate'], message: ASSIGNMENT_MESSAGES.returnBeforeStart })

/** The Record Return dialog: the return date is required, not in the future and not before the absence's start date. */
export const absenceReturnSchema = (startDate: string) =>
  z.object({
    returnDate: z
      .string()
      .min(1, ASSIGNMENT_MESSAGES.returnDateRequired)
      .refine((value) => !isFutureIsoDate(value), ASSIGNMENT_MESSAGES.returnDateInFuture)
      .refine((value) => inOrder(startDate, value), ASSIGNMENT_MESSAGES.returnBeforeStart),
  })

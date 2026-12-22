import { z } from 'zod'
import { isFutureIsoDate } from '@app/utilities/dateFormat'
import { containsHtmlTag, isCityName, isPossibleZipCode, isUsPhoneNumber, isWebsiteAddress } from '@app/utilities/textRules'

/*
 * Form rules of the Religious Men / Women Congregations screens: a preview of the DPCommon validators (`CongregationPresenceDTOValidator`, `CongregationRequestDTOValidator`, both
 * authoritative). Whether the congregation is still free in the diocese, whether the province belongs to it and whether a request is already pending is decided by the server.
 */

/** Column sizes of dbo.CongregationRequest (script 142) and the number of masters one search returns. */
export const CONGREGATION_FIELD_LIMITS = Object.freeze({
  name: 250,
  abbreviation: 20,
  provinceName: 150,
  website: 255,
  /** Every notes field of the Diocese menu allows 500 text characters (a limit of the form; the server's columns hold more). */
  notes: 500,
} as const)

/** The texts of the form rules: sentence-case sentences that name the field. */
export const CONGREGATION_MESSAGES = Object.freeze({
  congregationRequired: 'Congregation is required.',
  arrivedOnInFuture: 'Arrived on cannot be in the future.',
  nameRequired: 'Congregation name is required.',
  nameTooLong: 'Congregation name must be 250 characters or fewer.',
  abbreviationTooLong: 'Abbreviation must be 20 characters or fewer.',
  provinceNameTooLong: 'Province name must be 150 characters or fewer.',
  websiteInvalid: 'Enter A Full Website Address, For Example https://www.example.org.',
  nameHtml: 'Congregation Name Must Not Contain HTML Tags.',
  abbreviationHtml: 'Abbreviation Must Not Contain HTML Tags.',
  provinceNameHtml: 'Province Name Must Not Contain HTML Tags.',
  notesTooLong: 'Notes must be 500 characters or fewer.',
  rightRequired: 'Canonical right is required.',
  formRequired: 'Form is required.',
  clericalRequired: "Clerical or lay is required for a men's congregation.",
} as const)

/** A plain-text rule: the text carries no HTML tag (never used on a rich-text field). */
const hasNoHtmlTag = (value: string) => !containsHtmlTag(value)

/** The values the right, form and clerical controls of the request may hold (the API's stored values). */
const REQUEST_RIGHT_VALUES: readonly string[] = ['1', '2']
const REQUEST_FORM_VALUES: readonly string[] = ['1', '2']
const REQUEST_CLERICAL_VALUES: readonly string[] = ['true', 'false']
/** The canonical right value of a Diocesan congregation: the requesting diocese becomes its home diocese on approval. */
export const REQUEST_DIOCESAN = '2'

/** The Add Congregation dialog: a congregation of the master, an optional province and an optional arrival date not in the future. */
export const congregationPresenceSchema = z.object({
  congregationId: z.string().min(1, CONGREGATION_MESSAGES.congregationRequired),
  provinceId: z.string(),
  arrivedOn: z.string().refine((value) => value === '' || !isFutureIsoDate(value), CONGREGATION_MESSAGES.arrivedOnInFuture),
})

/**
 * The Request New Congregation dialog: the name is required, the other fields fit their columns and the website is an http or https address; the canonical right and the
 * form are required; Clerical or Lay is required on the Men menu (`isMen`) and not asked on the Women menu (the server checks it against the menu's type).
 */
export const congregationRequestSchema = (isMen: boolean) => z.object({
  name: z.string().trim().min(1, CONGREGATION_MESSAGES.nameRequired).max(CONGREGATION_FIELD_LIMITS.name, CONGREGATION_MESSAGES.nameTooLong).refine(hasNoHtmlTag, CONGREGATION_MESSAGES.nameHtml),
  abbreviation: z.string().trim().max(CONGREGATION_FIELD_LIMITS.abbreviation, CONGREGATION_MESSAGES.abbreviationTooLong).refine(hasNoHtmlTag, CONGREGATION_MESSAGES.abbreviationHtml),
  provinceName: z.string().trim().max(CONGREGATION_FIELD_LIMITS.provinceName, CONGREGATION_MESSAGES.provinceNameTooLong).refine(hasNoHtmlTag, CONGREGATION_MESSAGES.provinceNameHtml),
  website: z.string().trim().max(CONGREGATION_FIELD_LIMITS.website, CONGREGATION_MESSAGES.websiteInvalid).refine(isWebsiteAddress, CONGREGATION_MESSAGES.websiteInvalid),
  notes: z.string().trim().max(CONGREGATION_FIELD_LIMITS.notes, CONGREGATION_MESSAGES.notesTooLong),
  canonicalRight: z.string().refine((value) => REQUEST_RIGHT_VALUES.includes(value), CONGREGATION_MESSAGES.rightRequired),
  instituteForm: z.string().refine((value) => REQUEST_FORM_VALUES.includes(value), CONGREGATION_MESSAGES.formRequired),
  isClerical: z.string().refine((value) => !isMen || REQUEST_CLERICAL_VALUES.includes(value), CONGREGATION_MESSAGES.clericalRequired),
})

/*
 * RC1: the edit form of a presence and the dialogs of the Houses, Parishes and Documents tabs. Previews of the DPCommon validators (`CongregationPresenceUpdateDTOValidator`,
 * `CongregationHouseDTOValidator`, `CongregationParishDTOValidator`, `CongregationParishEndDTOValidator`, `CongregationDocumentDTOValidator`), which are authoritative; whether a
 * parish is in the diocese, a house name is free, a parish is already entrusted or linked is decided by the server.
 */

/** Column sizes of dbo.CongregationPresence, dbo.CongregationHouse, dbo.CongregationParish and dbo.CongregationDocument (scripts 142, 149). */
export const CONGREGATION_DETAIL_LIMITS = Object.freeze({
  contactName: 150,
  email: 255,
  phone: 20,
  presenceNotes: 500,
  houseName: 200,
  address: 255,
  city: 100,
  zip: 10,
  notes: 500,
  documentTitle: 200,
} as const)

/** The document upload: PDF, JPEG or PNG, at most 5 MB (README 5.3). */
export const CONGREGATION_DOCUMENT_FILE_LIMITS = Object.freeze({ maxSizeMb: 5, maxBytes: 5 * 1024 * 1024, extensions: ['pdf', 'jpg', 'jpeg', 'png'] } as const)

/** The texts of the RC1 form rules, the same as the server's. */
export const CONGREGATION_DETAIL_MESSAGES = Object.freeze({
  statusInvalid: 'Enter A Valid Status.',
  withdrawnOnRequired: 'Withdrawn On Is Required When The Status Is Withdrawn.',
  withdrawnOnInFuture: 'Withdrawn On Cannot Be In The Future.',
  agreementOrder: 'Agreement Valid To Cannot Be Before Agreement Signed On.',
  contactNameTooLong: 'Contact Name Must Be 150 Characters Or Fewer.',
  emailInvalid: 'Enter A Valid Email Address.',
  phoneTooLong: 'Phone Must Be 20 Characters Or Fewer.',
  phoneInvalid: 'Enter A Phone Number As (999) 999-9999.',
  contactNameHtml: 'Contact Name Must Not Contain HTML Tags.',
  houseNameHtml: 'House Name Must Not Contain HTML Tags.',
  addressHtml: 'An Address Line Must Not Contain HTML Tags.',
  cityInvalid: 'City Must Start With A Letter And Contain Only Letters, Spaces, Periods, Apostrophes And Hyphens.',
  titleHtml: 'Title Must Not Contain HTML Tags.',
  zipInvalid: 'Enter A Valid Zip Code.',
  zipImpossible: 'Enter A Valid Zip Code, For Example 45202.',
  presenceNotesTooLong: 'Notes must be 500 characters or fewer.',
  houseNameRequired: 'House Name Is Required.',
  houseNameTooLong: 'House Name Must Be 200 Characters Or Fewer.',
  houseTypeRequired: 'House Type Is Required.',
  closedBeforeEstablished: 'Closed On Cannot Be Before Established On.',
  establishedOnInFuture: 'Established On Cannot Be In The Future.',
  bishopConsentOnInFuture: 'Bishop Consent On Cannot Be In The Future.',
  addressTooLong: 'An Address Line Must Be 255 Characters Or Fewer.',
  cityTooLong: 'City Must Be 100 Characters Or Fewer.',
  zipTooLong: 'Zip Code Must Be 10 Characters Or Fewer.',
  notesTooLong: 'Notes must be 500 characters or fewer.',
  parishRequired: 'Parish Is Required.',
  linkKindInvalid: 'Select A Valid Link.',
  startedOnRequired: 'Started On Is Required.',
  agreementBeforeStart: 'Agreement Valid To Cannot Be Before Started On.',
  agreementOnlyEntrusted: 'Agreement Valid To Applies Only To An Entrusted Parish.',
  endedOnRequired: 'Ended On Is Required.',
  endedOnBeforeStart: 'Ended On Cannot Be Before Started On.',
  documentTypeRequired: 'Document Type Is Required.',
  titleRequired: 'Title Is Required.',
  titleTooLong: 'Title Must Be 200 Characters Or Fewer.',
  validToBeforeDate: 'Valid To Cannot Be Before The Document Date.',
  fileRequired: 'Choose A File To Upload.',
  fileTooLarge: 'The File Must Be 5 MB Or Smaller.',
  fileInvalidType: 'The File Must Be A PDF, JPEG Or PNG.',
} as const)

/** The Entrusted link kind: the agreement date applies only to it. */
const LINK_KIND_ENTRUSTED = '2'

/** The Withdrawn status: it needs a withdrawal date. */
const PRESENCE_STATUS_WITHDRAWN = '2'

const notFuture = (message: string) => z.string().refine((value) => value === '' || !isFutureIsoDate(value), message)

const optionalEmail = z
  .string()
  .trim()
  .max(CONGREGATION_DETAIL_LIMITS.email, CONGREGATION_DETAIL_MESSAGES.emailInvalid)
  .refine((value) => value === '' || z.email().safeParse(value).success, CONGREGATION_DETAIL_MESSAGES.emailInvalid)

/** A US zip code as the form shapes it while it is typed: `12345` or `12345-6789`. */
const ZIP_PATTERN = /^\d{5}(-\d{4})?$/

/** An optional phone: at most `maxLength` characters, and a possible US number when filled. */
const optionalPhone = (maxLength: number, tooLongMessage: string) =>
  z
    .string()
    .trim()
    .max(maxLength, tooLongMessage)
    .refine(isUsPhoneNumber, CONGREGATION_DETAIL_MESSAGES.phoneInvalid)

/** `later` is not before `earlier` when both are filled (`yyyy-MM-dd` compares as text). */
const inOrder = (earlier: string, later: string) => earlier === '' || later === '' || later >= earlier

/** The edit form of a presence. */
export const congregationPresenceEditSchema = z
  .object({
    provinceId: z.string(),
    arrivedOn: notFuture(CONGREGATION_MESSAGES.arrivedOnInFuture),
    status: z.string().refine((value) => value === '1' || value === PRESENCE_STATUS_WITHDRAWN, CONGREGATION_DETAIL_MESSAGES.statusInvalid),
    withdrawnOn: notFuture(CONGREGATION_DETAIL_MESSAGES.withdrawnOnInFuture),
    agreementSignedOn: z.string(),
    agreementValidTo: z.string(),
    contactName: z.string().trim().max(CONGREGATION_DETAIL_LIMITS.contactName, CONGREGATION_DETAIL_MESSAGES.contactNameTooLong).refine(hasNoHtmlTag, CONGREGATION_DETAIL_MESSAGES.contactNameHtml),
    contactEmail: optionalEmail,
    contactPhone: optionalPhone(CONGREGATION_DETAIL_LIMITS.phone, CONGREGATION_DETAIL_MESSAGES.phoneTooLong),
    notes: z.string().trim().max(CONGREGATION_DETAIL_LIMITS.presenceNotes, CONGREGATION_DETAIL_MESSAGES.presenceNotesTooLong),
  })
  .refine((values) => values.status !== PRESENCE_STATUS_WITHDRAWN || values.withdrawnOn !== '', { path: ['withdrawnOn'], message: CONGREGATION_DETAIL_MESSAGES.withdrawnOnRequired })
  .refine((values) => inOrder(values.agreementSignedOn, values.agreementValidTo), { path: ['agreementValidTo'], message: CONGREGATION_DETAIL_MESSAGES.agreementOrder })

/** The house dialog. */
export const congregationHouseSchema = z
  .object({
    name: z.string().trim().min(1, CONGREGATION_DETAIL_MESSAGES.houseNameRequired).max(CONGREGATION_DETAIL_LIMITS.houseName, CONGREGATION_DETAIL_MESSAGES.houseNameTooLong).refine(hasNoHtmlTag, CONGREGATION_DETAIL_MESSAGES.houseNameHtml),
    houseTypeId: z.string().min(1, CONGREGATION_DETAIL_MESSAGES.houseTypeRequired),
    parishId: z.string(),
    bishopConsentOn: notFuture(CONGREGATION_DETAIL_MESSAGES.bishopConsentOnInFuture),
    establishedOn: notFuture(CONGREGATION_DETAIL_MESSAGES.establishedOnInFuture),
    closedOn: z.string(),
    addressLine1: z.string().trim().max(CONGREGATION_DETAIL_LIMITS.address, CONGREGATION_DETAIL_MESSAGES.addressTooLong).refine(hasNoHtmlTag, CONGREGATION_DETAIL_MESSAGES.addressHtml),
    addressLine2: z.string().trim().max(CONGREGATION_DETAIL_LIMITS.address, CONGREGATION_DETAIL_MESSAGES.addressTooLong).refine(hasNoHtmlTag, CONGREGATION_DETAIL_MESSAGES.addressHtml),
    city: z.string().trim().max(CONGREGATION_DETAIL_LIMITS.city, CONGREGATION_DETAIL_MESSAGES.cityTooLong).refine(isCityName, CONGREGATION_DETAIL_MESSAGES.cityInvalid),
    zipCode: z.string().trim().max(CONGREGATION_DETAIL_LIMITS.zip, CONGREGATION_DETAIL_MESSAGES.zipTooLong).refine((value) => value === '' || ZIP_PATTERN.test(value), CONGREGATION_DETAIL_MESSAGES.zipInvalid).refine(isPossibleZipCode, CONGREGATION_DETAIL_MESSAGES.zipImpossible),
    phone: optionalPhone(CONGREGATION_DETAIL_LIMITS.phone, CONGREGATION_DETAIL_MESSAGES.phoneTooLong),
    email: optionalEmail,
    notes: z.string().trim().max(CONGREGATION_DETAIL_LIMITS.notes, CONGREGATION_DETAIL_MESSAGES.notesTooLong),
    isActive: z.boolean(),
  })
  .refine((values) => inOrder(values.establishedOn, values.closedOn), { path: ['closedOn'], message: CONGREGATION_DETAIL_MESSAGES.closedBeforeEstablished })

/** Add House (the + beside House on Upload Document and Add Assignment): the name and the type, with the rules of the house dialog. */
export const congregationHouseQuickAddSchema = z.object({
  name: z.string().trim().min(1, CONGREGATION_DETAIL_MESSAGES.houseNameRequired).max(CONGREGATION_DETAIL_LIMITS.houseName, CONGREGATION_DETAIL_MESSAGES.houseNameTooLong).refine(hasNoHtmlTag, CONGREGATION_DETAIL_MESSAGES.houseNameHtml),
  houseTypeId: z.string().min(1, CONGREGATION_DETAIL_MESSAGES.houseTypeRequired),
})

/** The parish link dialog. */
export const congregationParishSchema = z
  .object({
    parishId: z.string().min(1, CONGREGATION_DETAIL_MESSAGES.parishRequired),
    linkKind: z.string().refine((value) => value === '1' || value === LINK_KIND_ENTRUSTED, CONGREGATION_DETAIL_MESSAGES.linkKindInvalid),
    startedOn: z.string().min(1, CONGREGATION_DETAIL_MESSAGES.startedOnRequired),
    agreementValidTo: z.string(),
    notes: z.string().trim().max(CONGREGATION_DETAIL_LIMITS.notes, CONGREGATION_DETAIL_MESSAGES.notesTooLong),
  })
  .refine((values) => values.agreementValidTo === '' || values.linkKind === LINK_KIND_ENTRUSTED, { path: ['agreementValidTo'], message: CONGREGATION_DETAIL_MESSAGES.agreementOnlyEntrusted })
  .refine((values) => inOrder(values.startedOn, values.agreementValidTo), { path: ['agreementValidTo'], message: CONGREGATION_DETAIL_MESSAGES.agreementBeforeStart })

/** The End Link dialog: the end date is required and not before the link's start date. */
export const congregationParishEndSchema = (startedOn: string) =>
  z.object({
    endedOn: z
      .string()
      .min(1, CONGREGATION_DETAIL_MESSAGES.endedOnRequired)
      .refine((value) => inOrder(startedOn, value), CONGREGATION_DETAIL_MESSAGES.endedOnBeforeStart),
  })

/** The Upload Document dialog (the file is checked apart, by `validateCongregationDocument`). */
export const congregationDocumentSchema = z
  .object({
    documentTypeId: z.string().min(1, CONGREGATION_DETAIL_MESSAGES.documentTypeRequired),
    title: z.string().trim().min(1, CONGREGATION_DETAIL_MESSAGES.titleRequired).max(CONGREGATION_DETAIL_LIMITS.documentTitle, CONGREGATION_DETAIL_MESSAGES.titleTooLong).refine(hasNoHtmlTag, CONGREGATION_DETAIL_MESSAGES.titleHtml),
    houseId: z.string(),
    documentDate: z.string(),
    validTo: z.string(),
  })
  .refine((values) => inOrder(values.documentDate, values.validTo), { path: ['validTo'], message: CONGREGATION_DETAIL_MESSAGES.validToBeforeDate })

/** The file of a document: missing, too large, or not a PDF, JPEG or PNG by its extension (the server also reads its first bytes). */
export const validateCongregationDocument = (file: File | undefined): string | undefined => {
  if (!file) return CONGREGATION_DETAIL_MESSAGES.fileRequired
  const extension = file.name.toLowerCase().split('.').pop() ?? ''
  if (!(CONGREGATION_DOCUMENT_FILE_LIMITS.extensions as readonly string[]).includes(extension)) return CONGREGATION_DETAIL_MESSAGES.fileInvalidType
  return file.size > CONGREGATION_DOCUMENT_FILE_LIMITS.maxBytes ? CONGREGATION_DETAIL_MESSAGES.fileTooLarge : undefined
}

/*
 * RC2: the member fields (Add Member dialog, Details tab of the Member Details page). A preview of the DPCommon validators (`CongregationMemberDTOValidator`,
 * `CongregationMemberUpdateDTOValidator`), which are authoritative; whether the person is of the diocese and of the menu's type and not yet a member is decided by the server.
 */

/** Column size of dbo.CongregationMember.Notes (script 153). */
export const CONGREGATION_MEMBER_LIMITS = Object.freeze({ notes: 500 } as const)

/** The texts of the member rules, the same as the server's. */
export const CONGREGATION_MEMBER_MESSAGES = Object.freeze({
  personRequired: 'Person Is Required.',
  statusInvalid: 'Select A Valid Status.',
  entryDateInFuture: 'Entry Date Cannot Be In The Future.',
  firstProfessionInFuture: 'First Profession Date Cannot Be In The Future.',
  perpetualProfessionInFuture: 'Perpetual Profession Date Cannot Be In The Future.',
  statusDateInFuture: 'Status Date Cannot Be In The Future.',
  firstProfessionBeforeEntry: 'First Profession Date Cannot Be Before Entry Date.',
  perpetualProfessionBeforeFirst: 'Perpetual Profession Date Cannot Be Before First Profession Date.',
  perpetualProfessionBeforeEntry: 'Perpetual Profession Date Cannot Be Before Entry Date.',
  notesTooLong: 'Notes must be 500 characters or fewer.',
} as const)

const memberFieldsShape = {
  entryDate: notFuture(CONGREGATION_MEMBER_MESSAGES.entryDateInFuture),
  firstProfessionDate: notFuture(CONGREGATION_MEMBER_MESSAGES.firstProfessionInFuture),
  perpetualProfessionDate: notFuture(CONGREGATION_MEMBER_MESSAGES.perpetualProfessionInFuture),
  memberStatus: z.string().refine((value) => /^[1-7]$/.test(value), CONGREGATION_MEMBER_MESSAGES.statusInvalid),
  statusDate: notFuture(CONGREGATION_MEMBER_MESSAGES.statusDateInFuture),
  notes: z.string().trim().max(CONGREGATION_MEMBER_LIMITS.notes, CONGREGATION_MEMBER_MESSAGES.notesTooLong),
}

/** The Details tab of the Member Details page: the dates are in order (entry, first profession, perpetual profession). */
export const congregationMemberSchema = z
  .object(memberFieldsShape)
  .refine((values) => inOrder(values.entryDate, values.firstProfessionDate), { path: ['firstProfessionDate'], message: CONGREGATION_MEMBER_MESSAGES.firstProfessionBeforeEntry })
  .refine((values) => inOrder(values.firstProfessionDate, values.perpetualProfessionDate), { path: ['perpetualProfessionDate'], message: CONGREGATION_MEMBER_MESSAGES.perpetualProfessionBeforeFirst })
  .refine((values) => inOrder(values.entryDate, values.perpetualProfessionDate), { path: ['perpetualProfessionDate'], message: CONGREGATION_MEMBER_MESSAGES.perpetualProfessionBeforeEntry })

/** The Add Member dialog: a person is chosen, and the member fields with the same date order. */
export const congregationMemberAddSchema = z
  .object({ ...memberFieldsShape, person: z.string().min(1, CONGREGATION_MEMBER_MESSAGES.personRequired) })
  .refine((values) => inOrder(values.entryDate, values.firstProfessionDate), { path: ['firstProfessionDate'], message: CONGREGATION_MEMBER_MESSAGES.firstProfessionBeforeEntry })
  .refine((values) => inOrder(values.firstProfessionDate, values.perpetualProfessionDate), { path: ['perpetualProfessionDate'], message: CONGREGATION_MEMBER_MESSAGES.perpetualProfessionBeforeFirst })
  .refine((values) => inOrder(values.entryDate, values.perpetualProfessionDate), { path: ['perpetualProfessionDate'], message: CONGREGATION_MEMBER_MESSAGES.perpetualProfessionBeforeEntry })

/*
 * RC4: the assignment, End Assignment, absence and Record Return dialogs. Previews of the DPCommon validators (`CongregationAssignmentDTOValidator`,
 * `CongregationAssignmentEndDTOValidator`, `CongregationAbsenceDTOValidator`, `CongregationAbsenceReturnDTOValidator`), which are authoritative; whether the place is in the
 * diocese, the role fits the kind, the job role belongs to the institution (kind 2, IN1), the member already has a current residence or holds the job role, or the absence
 * overlaps another is decided by the server.
 */

/** Column sizes of dbo.CongregationAssignment and dbo.CongregationAbsence (script 302). */
export const CONGREGATION_ASSIGNMENT_LIMITS = Object.freeze({ placeName: 200, city: 100, roleNote: 100, hostInstitution: 200, address: 255, phone: 20, email: 255, notes: 500 } as const)

/** The texts of the RC4 rules, the same as the server's. */
export const CONGREGATION_ASSIGNMENT_MESSAGES = Object.freeze({
  memberRequired: 'Member Is Required.',
  kindRequired: 'Kind is required.',
  kindInvalid: 'Select A Valid Assignment Kind.',
  placeRequired: 'Place Is Required.',
  placeNameTooLong: 'Place Name Must Be 200 Characters Or Fewer.',
  cityTooLong: 'City Must Be 100 Characters Or Fewer.',
  cityInvalid: 'City Must Start With A Letter And Contain Only Letters, Spaces, Periods, Apostrophes And Hyphens.',
  placeNameHtml: 'Place Name Must Not Contain HTML Tags.',
  roleNoteHtml: 'Role Note Must Not Contain HTML Tags.',
  hostInstitutionHtml: 'Host Institution Must Not Contain HTML Tags.',
  addressHtml: 'Address Must Not Contain HTML Tags.',
  roleRequired: 'Role Is Required.',
  jobRoleRequired: 'Job Role Is Required.',
  roleNoteRequired: 'Role Note Is Required For The Role Other.',
  roleNoteTooLong: 'Role Note Must Be 100 Characters Or Fewer.',
  startDateRequired: 'Start Date Is Required.',
  expectedEndDateRequired: 'Expected End Date Is Required For A Temporary Assignment.',
  expectedEndDateBeforeStart: 'Expected End Date Cannot Be Before Start Date.',
  notesTooLong: 'Notes must be 500 characters or fewer.',
  endDateRequired: 'End Date Is Required.',
  endDateInFuture: 'End Date Cannot Be In The Future.',
  endDateBeforeStart: 'End Date Cannot Be Before Start Date.',
  purposeRequired: 'Purpose Is Required.',
  countryRequired: 'Country Is Required.',
  cityRequired: 'City Is Required.',
  hostInstitutionTooLong: 'Host Institution Must Be 200 Characters Or Fewer.',
  addressTooLong: 'Address Must Be 255 Characters Or Fewer.',
  phoneTooLong: 'Phone Must Be 20 Characters Or Fewer.',
  emailInvalid: 'Enter A Valid Email Address.',
  expectedReturnBeforeStart: 'Expected Return Date Cannot Be Before Start Date.',
  returnBeforeStart: 'Return Date Cannot Be Before Start Date.',
  returnDateRequired: 'Return Date Is Required.',
  returnDateInFuture: 'Return Date Cannot Be In The Future.',
} as const)

const LIST_KINDS = ['1', '2', '4']
const INSTITUTION_KIND = '2'
const PLACE_KINDS = ['5', '6']

/** The assignment dialog; `needsMember` when it is opened from Congregation Details (the member is chosen there). */
export const congregationAssignmentSchema = (needsMember: boolean) =>
  z
    .object({
      memberId: z.string(),
      assignmentKind: z.string().min(1, CONGREGATION_ASSIGNMENT_MESSAGES.kindRequired).refine((value) => [...LIST_KINDS, ...PLACE_KINDS].includes(value), CONGREGATION_ASSIGNMENT_MESSAGES.kindInvalid),
      targetId: z.string(),
      placeName: z.string().trim().max(CONGREGATION_ASSIGNMENT_LIMITS.placeName, CONGREGATION_ASSIGNMENT_MESSAGES.placeNameTooLong).refine(hasNoHtmlTag, CONGREGATION_ASSIGNMENT_MESSAGES.placeNameHtml),
      placeCity: z.string().trim().max(CONGREGATION_ASSIGNMENT_LIMITS.city, CONGREGATION_ASSIGNMENT_MESSAGES.cityTooLong).refine(isCityName, CONGREGATION_ASSIGNMENT_MESSAGES.cityInvalid),
      placeCountryId: z.string(),
      roleId: z.string(),
      roleNote: z.string().trim().max(CONGREGATION_ASSIGNMENT_LIMITS.roleNote, CONGREGATION_ASSIGNMENT_MESSAGES.roleNoteTooLong).refine(hasNoHtmlTag, CONGREGATION_ASSIGNMENT_MESSAGES.roleNoteHtml),
      isTemporary: z.boolean(),
      expectedEndDate: z.string(),
      startDate: z.string().min(1, CONGREGATION_ASSIGNMENT_MESSAGES.startDateRequired),
      notes: z.string().trim().max(CONGREGATION_ASSIGNMENT_LIMITS.notes, CONGREGATION_ASSIGNMENT_MESSAGES.notesTooLong),
    })
    .refine((values) => !needsMember || values.memberId !== '', { path: ['memberId'], message: CONGREGATION_ASSIGNMENT_MESSAGES.memberRequired })
    .refine((values) => !LIST_KINDS.includes(values.assignmentKind) || values.targetId !== '', { path: ['targetId'], message: CONGREGATION_ASSIGNMENT_MESSAGES.placeRequired })
    .refine((values) => !PLACE_KINDS.includes(values.assignmentKind) || values.placeName.trim() !== '', { path: ['placeName'], message: CONGREGATION_ASSIGNMENT_MESSAGES.placeRequired })
    .refine((values) => values.assignmentKind === INSTITUTION_KIND || values.roleId !== '', { path: ['roleId'], message: CONGREGATION_ASSIGNMENT_MESSAGES.roleRequired })
    .refine((values) => values.assignmentKind !== INSTITUTION_KIND || values.roleId !== '', { path: ['roleId'], message: CONGREGATION_ASSIGNMENT_MESSAGES.jobRoleRequired })
    .refine((values) => values.assignmentKind === INSTITUTION_KIND || values.roleId !== '19' || values.roleNote.trim() !== '', { path: ['roleNote'], message: CONGREGATION_ASSIGNMENT_MESSAGES.roleNoteRequired })
    .refine((values) => !values.isTemporary || values.expectedEndDate !== '', { path: ['expectedEndDate'], message: CONGREGATION_ASSIGNMENT_MESSAGES.expectedEndDateRequired })
    .refine((values) => !values.isTemporary || inOrder(values.startDate, values.expectedEndDate), { path: ['expectedEndDate'], message: CONGREGATION_ASSIGNMENT_MESSAGES.expectedEndDateBeforeStart })

/** The End Assignment dialog: the end date is required, not in the future and not before the assignment's start date. */
export const congregationAssignmentEndSchema = (startDate: string) =>
  z.object({
    endDate: z
      .string()
      .min(1, CONGREGATION_ASSIGNMENT_MESSAGES.endDateRequired)
      .refine((value) => !isFutureIsoDate(value), CONGREGATION_ASSIGNMENT_MESSAGES.endDateInFuture)
      .refine((value) => inOrder(startDate, value), CONGREGATION_ASSIGNMENT_MESSAGES.endDateBeforeStart),
  })

/** The absence dialog; `needsMember` when it is opened from Congregation Details. */
export const congregationAbsenceSchema = (needsMember: boolean) =>
  z
    .object({
      memberId: z.string(),
      absencePurposeId: z.string().min(1, CONGREGATION_ASSIGNMENT_MESSAGES.purposeRequired),
      countryId: z.string().min(1, CONGREGATION_ASSIGNMENT_MESSAGES.countryRequired),
      city: z.string().trim().min(1, CONGREGATION_ASSIGNMENT_MESSAGES.cityRequired).max(CONGREGATION_ASSIGNMENT_LIMITS.city, CONGREGATION_ASSIGNMENT_MESSAGES.cityTooLong).refine(isCityName, CONGREGATION_ASSIGNMENT_MESSAGES.cityInvalid),
      hostInstitution: z.string().trim().max(CONGREGATION_ASSIGNMENT_LIMITS.hostInstitution, CONGREGATION_ASSIGNMENT_MESSAGES.hostInstitutionTooLong).refine(hasNoHtmlTag, CONGREGATION_ASSIGNMENT_MESSAGES.hostInstitutionHtml),
      addressAbroad: z.string().trim().max(CONGREGATION_ASSIGNMENT_LIMITS.address, CONGREGATION_ASSIGNMENT_MESSAGES.addressTooLong).refine(hasNoHtmlTag, CONGREGATION_ASSIGNMENT_MESSAGES.addressHtml),
      contactPhone: optionalPhone(CONGREGATION_ASSIGNMENT_LIMITS.phone, CONGREGATION_ASSIGNMENT_MESSAGES.phoneTooLong),
      contactEmail: optionalEmail,
      startDate: z.string().min(1, CONGREGATION_ASSIGNMENT_MESSAGES.startDateRequired),
      expectedReturnDate: z.string(),
      returnDate: notFuture(CONGREGATION_ASSIGNMENT_MESSAGES.returnDateInFuture),
      notes: z.string().trim().max(CONGREGATION_ASSIGNMENT_LIMITS.notes, CONGREGATION_ASSIGNMENT_MESSAGES.notesTooLong),
    })
    .refine((values) => !needsMember || values.memberId !== '', { path: ['memberId'], message: CONGREGATION_ASSIGNMENT_MESSAGES.memberRequired })
    .refine((values) => inOrder(values.startDate, values.expectedReturnDate), { path: ['expectedReturnDate'], message: CONGREGATION_ASSIGNMENT_MESSAGES.expectedReturnBeforeStart })
    .refine((values) => inOrder(values.startDate, values.returnDate), { path: ['returnDate'], message: CONGREGATION_ASSIGNMENT_MESSAGES.returnBeforeStart })

/** The Record Return dialog: the return date is required, not in the future and not before the absence's start date. */
export const congregationAbsenceReturnSchema = (startDate: string) =>
  z.object({
    returnDate: z
      .string()
      .min(1, CONGREGATION_ASSIGNMENT_MESSAGES.returnDateRequired)
      .refine((value) => !isFutureIsoDate(value), CONGREGATION_ASSIGNMENT_MESSAGES.returnDateInFuture)
      .refine((value) => inOrder(startDate, value), CONGREGATION_ASSIGNMENT_MESSAGES.returnBeforeStart),
  })

/** The note of an approval decision (RC8, `CongregationApprovalDecisionDTOValidator` / `CongregationApprovalDeclineDTOValidator`): at most 1000 characters, required to decline. */
export const CONGREGATION_APPROVAL_LIMITS = Object.freeze({ approvalNote: 1000 })

/** Preview messages of the Approve / Decline dialog (the same texts as the DPCommon catalog). */
export const CONGREGATION_APPROVAL_MESSAGES = Object.freeze({
  noteRequired: 'Enter A Note To Decline This Item.',
  noteTooLong: 'The Note Must Not Exceed 1000 Characters.',
  noteHtml: 'Note Must Not Contain HTML Tags.',
})

/** The Approve (`required` false) and Decline (`required` true) dialog. */
export const congregationApprovalSchema = (required: boolean) =>
  z.object({
    approvalNote: z
      .string()
      .trim()
      .max(CONGREGATION_APPROVAL_LIMITS.approvalNote, CONGREGATION_APPROVAL_MESSAGES.noteTooLong)
      .refine(hasNoHtmlTag, CONGREGATION_APPROVAL_MESSAGES.noteHtml)
      .refine((value) => !required || value.length > 0, CONGREGATION_APPROVAL_MESSAGES.noteRequired),
  })
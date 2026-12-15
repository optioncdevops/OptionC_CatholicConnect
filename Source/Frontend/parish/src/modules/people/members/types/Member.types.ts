import type { PageQuery } from '@app/api/unwrapEnvelope'

/** One row of the members grid (`Member/GetMembers`). */
export interface MemberRow {
  id: number
  code: string
  fullName: string
  familyId: number
  familyCode: string
  familyName: string
  mobile: string
  registeredOn: string
  isActive: boolean
  hasPortalAccess: boolean
  isHead: boolean
}

/** One member for the edit form (`Member/GetMember`, `member`): every column with the names of the lookups; never the password or a file path. */
export interface Member {
  id: number
  code: string
  familyId: number
  familyCode: string
  familyName: string
  isHead: boolean
  prefixId: number | null
  prefixName: string | null
  firstName: string
  middleName: string | null
  lastName: string
  dateOfBirth: string
  gender: number
  isHispanic: boolean | null
  ethnicityId: number
  ethnicityName: string
  relationshipTypeId: number
  relationshipName: string
  email: string | null
  mobile: string
  bloodGroupId: number | null
  bloodGroupName: string | null
  maritalStatus: number | null
  studyLevelId: number | null
  studyLevelName: string | null
  programId: number | null
  programName: string | null
  occupationId: number | null
  occupationName: string | null
  annualIncome: number | null
  hasPortalAccess: boolean
  loginEmail: string | null
  isActive: boolean
  isArchived: boolean
  hasPhoto: boolean
  registeredOn: string
}

/** The free-text sacrament summary of a member (`Member/GetMember`, `sacrament`): the five blocks of the form, every value optional. */
export interface MemberSacrament {
  memberId: number
  baptismDate: string | null
  baptismGodfather: string | null
  baptismGodmother: string | null
  baptismParish: string | null
  baptismPastor: string | null
  baptismPlace: string | null
  eucharistDate: string | null
  eucharistParish: string | null
  eucharistPastor: string | null
  eucharistPlace: string | null
  confirmationDate: string | null
  confirmationParish: string | null
  confirmationPastor: string | null
  confirmationPlace: string | null
  confirmationSponsor: string | null
  matrimonyDate: string | null
  matrimonyHusband: string | null
  matrimonyWife: string | null
  matrimonyParish: string | null
  matrimonyPastor: string | null
  matrimonyPlace: string | null
  matrimonyWitness1: string | null
  matrimonyWitness2: string | null
  anointingDate: string | null
  anointingPlace: string | null
  anointingParish: string | null
  anointingPastor: string | null
  burialPlace: string | null
  burialRites: string | null
}

/** The answer of `Member/GetMember`: the member and its sacrament summary in one call. */
export interface MemberDetail {
  member: Member
  sacrament: MemberSacrament
}

/** A lookup row of the selects (prefix, ethnicity, relationship, study level, occupation). */
export interface MemberLookupOption {
  id: number
  name: string
}

/** A family of the Family select (`Member/GetMemberOptions`); a member cannot be added to an inactive family. */
export interface MemberFamilyOption {
  id: number
  code: string
  name: string
  isActive: boolean
}

/** A blood group of the form (`Member/GetMemberOptions`): the code shown in the select and the name. */
export interface MemberBloodGroupOption {
  id: number
  code: string
  name: string
}

/** A program of the Program select with its study level (`Member/GetMemberOptions`). */
export interface MemberProgramOption {
  id: number
  name: string
  studyLevelId: number | null
}

/** The code setting of the member form (`Member/GetMemberOptions`, `setting`): with automatic codes the Id field is hidden on an add. */
export interface MemberSetting {
  isAutoCode: boolean
  memberCodePrefix: string | null
}

/** The lists of the member form a + can add to (the form field each one fills): Study Level, Program and Occupation of Data Acquisition. */
export type MemberQuickAddList = 'studyLevelId' | 'programId' | 'occupationId'

/** The body of a quick add (Parish API `SupportData/SaveSupportData`): the Data Acquisition list, the name and, for a program, its study level. */
export interface MemberSupportDataInput {
  supportDataId: number
  name: string
  studyLevelId?: number
}

/** The values of Add Program (the + of Program): the name and the study level the program belongs to. */
export interface MemberProgramQuickAddValues {
  name: string
  studyLevelId: string
}

/** The answer of `Member/GetMemberOptions`: the lists of the member form in one call. */
export interface MemberOptions {
  families: MemberFamilyOption[]
  prefixes: MemberLookupOption[]
  ethnicities: MemberLookupOption[]
  bloodGroups: MemberBloodGroupOption[]
  relationshipTypes: MemberLookupOption[]
  studyLevels: MemberLookupOption[]
  programs: MemberProgramOption[]
  occupations: MemberLookupOption[]
  setting: MemberSetting
}

/** The query of the grid: the shared paging, search (prefix of the last name, first name, code or family name) and sort (`code`, `name`, `familyName`, `familyCode`, `registeredOn`, `status`). */
export type MemberQuery = PageQuery

/** The member fields an add and an update both send, as the fields of the multipart form (`Member/SaveMember`, `Member/UpdateMember`). */
export interface MemberBaseInput {
  familyId: number
  prefixId?: number
  firstName: string
  middleName?: string
  lastName: string
  dateOfBirth: string
  gender: number
  isHispanic?: boolean
  ethnicityId: number
  relationshipTypeId: number
  email?: string
  mobile: string
  /** Optional since script 894. */
  bloodGroupId?: number
  maritalStatus?: number
  studyLevelId?: number
  programId?: number
  occupationId?: number
  annualIncome?: number
  isActive: boolean
  hasPortalAccess: boolean
  loginEmail?: string
  password?: string
  confirmPassword?: string
  photo?: File
  baptismDate?: string
  baptismGodfather?: string
  baptismGodmother?: string
  baptismParish?: string
  baptismPastor?: string
  baptismPlace?: string
  eucharistDate?: string
  eucharistParish?: string
  eucharistPastor?: string
  eucharistPlace?: string
  confirmationDate?: string
  confirmationParish?: string
  confirmationPastor?: string
  confirmationPlace?: string
  confirmationSponsor?: string
  matrimonyDate?: string
  matrimonyHusband?: string
  matrimonyWife?: string
  matrimonyParish?: string
  matrimonyPastor?: string
  matrimonyPlace?: string
  matrimonyWitness1?: string
  matrimonyWitness2?: string
  anointingDate?: string
  anointingPlace?: string
  anointingParish?: string
  anointingPastor?: string
  burialPlace?: string
  burialRites?: string
}

/** The body of `Member/SaveMember` (multipart): the member fields and the code when the parish types its ids. */
export interface MemberInput extends MemberBaseInput {
  code?: string
}

/** The body of `Member/UpdateMember` (multipart): the member fields plus the id and the photo removal switch (the code never changes). */
export interface MemberUpdateInput extends MemberBaseInput {
  id: number
  removePhoto: boolean
}

/** The values of the add and edit member form: every text as text, the selects as id text (empty when none), the photo as the file list of the upload control. */
/** A tab of the Sacraments section of the member form (2026-12-11): one tab per sacrament, the burial fields on the Anointing Of The Sick tab. */
export type MemberSacramentTab = 'baptism' | 'eucharist' | 'confirmation' | 'matrimony' | 'anointing'

export interface MemberFormValues {
  code: string
  familyId: string
  prefixId: string
  firstName: string
  middleName: string
  lastName: string
  dateOfBirth: string
  gender: string
  isHispanic: string
  ethnicityId: string
  relationshipTypeId: string
  email: string
  mobile: string
  bloodGroupId: string
  maritalStatus: string
  studyLevelId: string
  programId: string
  occupationId: string
  annualIncome?: number
  isActive: boolean
  hasPortalAccess: boolean
  loginEmail: string
  password: string
  confirmPassword: string
  photo: File[]
  removePhoto: boolean
  baptismDate: string
  baptismGodfather: string
  baptismGodmother: string
  baptismParish: string
  baptismPastor: string
  baptismPlace: string
  eucharistDate: string
  eucharistParish: string
  eucharistPastor: string
  eucharistPlace: string
  confirmationDate: string
  confirmationParish: string
  confirmationPastor: string
  confirmationPlace: string
  confirmationSponsor: string
  matrimonyDate: string
  matrimonyHusband: string
  matrimonyWife: string
  matrimonyParish: string
  matrimonyPastor: string
  matrimonyPlace: string
  matrimonyWitness1: string
  matrimonyWitness2: string
  anointingDate: string
  anointingPlace: string
  anointingParish: string
  anointingPastor: string
  burialPlace: string
  burialRites: string
}

/** One note of a member (`MemberNote/GetNotes`, latest first). */
export interface MemberNote {
  id: number
  memberId: number
  noteDate: string
  title: string | null
  notes: string
  createdAt: string
}

/** The body of `MemberNote/SaveNote`: the member, the date, the optional title and the text. */
export interface MemberNoteInput {
  memberId: number
  noteDate: string
  title?: string
  notes: string
}

/** The body of `MemberNote/UpdateNote`: the same fields plus the id (the member never changes). */
export interface MemberNoteUpdateInput extends MemberNoteInput {
  id: number
}

/** The values of the note dialog: the date as `yyyy-MM-dd`. */
export interface MemberNoteFormValues {
  noteDate: string
  title: string
  notes: string
}

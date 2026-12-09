import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The letterhead of a printed report (`ReportHeaderResult`): the parish, its address, the diocese, the pastor, the logo (base64) and the caller's name. */
export interface ReportHeader {
  parishName: string
  addressLine1: string
  addressLine2?: string | null
  city: string
  stateName?: string | null
  zipCode: string
  countryName?: string | null
  dioceseName: string
  pastorName?: string | null
  logo?: string | null
  logoContentType?: string | null
  printedBy?: string | null
}

/** A report ready to print (`ReportPrintResult`): the letterhead, the title, the filter lines, every row (at most 2,000) and the time it was read (UTC). */
export interface ReportPrint<T> {
  header: ReportHeader
  title: string
  filterLines: string[]
  rows: T[]
  totalCount: number
  printedOn: string
}

/** A row every member report shares (`MemberReportRowResult`); the birthday report has these columns only. */
export interface MemberReportRow {
  id: number
  code: string
  fullName: string
  familyId: number
  familyCode: string
  familyName: string
  dateOfBirth: string
  mobile: string
  email?: string | null
}

/** A row of the Member Statistics and Parish Member reports (`MemberListReportResult`). */
export interface MemberListReportRow extends MemberReportRow {
  registeredOn: string
  city: string
  isActive: boolean
  gender: number
  maritalStatus?: number | null
}

/** A row of the Member Notes report (`MemberNoteReportResult`): the member and one dated note. */
export interface MemberNoteReportRow extends MemberReportRow {
  noteId: number
  noteDate: string
  title?: string | null
  notes: string
}

/** The directory types of the API (`DirectoryType`): 1 active members, 2 inactive members, 3 religious men, 4 religious women, 5 clergy, 6 families. */
export type DirectoryType = 1 | 2 | 3 | 4 | 5 | 6

/** A row of the member directory (`DirectoryEntryResult`): one shape for every type; a column the type does not have is null. */
export interface DirectoryEntry {
  id: number
  code?: string | null
  name: string
  familyName?: string | null
  headName?: string | null
  gender?: number | null
  maritalStatus?: number | null
  position?: string | null
  mobile?: string | null
  email?: string | null
  dateOfBirth?: string | null
  memberCount?: number | null
  registeredOn?: string | null
  isActive: boolean
}

/** A member of a family of the directory (`DirectoryFamilyMemberResult`). */
export interface DirectoryFamilyMember {
  id: number
  code: string
  name: string
  dateOfBirth: string
  gender: number
  relationship: string
  mobile: string
  email?: string | null
  isActive: boolean
  isHead: boolean
}

/** A family of the directory with its live members (`DirectoryFamilyResult`). */
export interface DirectoryFamily {
  id: number
  code: string
  name: string
  headName?: string | null
  homePhone: string
  email: string
  registeredOn: string
  isActive: boolean
  members: DirectoryFamilyMember[]
}

/** An identifier and a name (a church of the family statistics, a ministry of the ministry members report). */
export interface ReportOption {
  id: number
  name: string
}

/**
 * The lists of the family statistics filters (`FamilyStatisticsOptionsResult`): the years, latest first; the churches (the parish first, then its mission parishes)
 * are not shown: the Parish app offers no mission parish (owner decision), so the report always covers every family.
 */
export interface FamilyStatisticsOptions {
  years: number[]
  churches: ReportOption[]
}

/** One month of the family statistics (`FamilyStatisticsMonthResult`). */
export interface FamilyStatisticsMonth {
  monthNumber: number
  newFamilies: number
  activeFamilies: number
  inactiveFamilies: number
  deletedFamilies: number
  transferredFamilies: number
}

/** The family statistics of a year (`FamilyStatisticsResult`): the church name (null for every family) and the months that have started. */
export interface FamilyStatistics {
  year: number
  churchName?: string | null
  months: FamilyStatisticsMonth[]
}

/** The ministry kinds of the API (`MinistryKind`): 1 association, 2 council, 4 community. */
export type MinistryKind = 1 | 2 | 4

/** A row of the ministry members report (`MinistryMemberReportResult`); the status is 1 Active, 2 Inactive, 3 Exit. */
export interface MinistryMemberReportRow {
  id: number
  ministryId: number
  ministryName: string
  personName: string
  personTypeName: string
  managementRoleName: string
  dateFrom: string
  dateTo?: string | null
  status: number
}

/** A row of the parish ministries report (`MinistryReportResult`). */
export interface MinistryReportRow {
  id: number
  kind: MinistryKind
  name: string
  directorNames?: string | null
  establishedOn: string
  isActive: boolean
  activeMemberCount: number
}

/** The filters of the family statistics: the year (the API's optional church is never sent, so every family is counted). */
export interface FamilyStatisticsFilter {
  year: number
}

/** The filters of the ministry members report: the kind and optionally one ministry. */
export interface MinistryMemberReportFilter {
  kind: MinistryKind
  ministryId?: number
  search?: string
  sortBy?: string
  sortDescending?: boolean
}

/** The filters of the parish ministries report: optionally one kind. */
export interface MinistryReportFilter {
  kind?: MinistryKind
  search?: string
  sortBy?: string
  sortDescending?: boolean
}

/** The query of one page of the ministry members report. */
export type MinistryMemberReportQuery = PageQuery & MinistryMemberReportFilter

/** The query of one page of the parish ministries report. */
export type MinistryReportQuery = PageQuery & MinistryReportFilter

/** The filters of a report over a date range (birthdays, registered members, member notes, the sacramental reports): `yyyy-MM-dd` days, both required. */
export interface ReportRangeFilter {
  fromDate: string
  toDate: string
  search?: string
  sortBy?: string
  sortDescending?: boolean
}

/** The filters of the parish member report, each optional; the gender (0, 1) and the marital status (1, 2) are numbers or absent for all. */
export interface ParishMemberReportFilter {
  fromDate?: string
  toDate?: string
  birthFromDate?: string
  birthToDate?: string
  gender?: number
  maritalStatus?: number
  search?: string
  sortBy?: string
  sortDescending?: boolean
}

/** The filter of the member directory. */
export interface DirectoryFilter {
  type: DirectoryType
  search?: string
  sortBy?: string
  sortDescending?: boolean
}

/** The query of one page of a range report. */
export type ReportRangeQuery = PageQuery & ReportRangeFilter

/** The query of one page of the parish member report. */
export type ParishMemberReportQuery = PageQuery & ParishMemberReportFilter

/** The query of one page of the member directory. */
export type DirectoryQuery = PageQuery & DirectoryFilter

/** The values of the range filter form. */
export interface ReportRangeFormValues {
  fromDate: string
  toDate: string
}

/** The values of the parish member filter form; the selects hold text (`''` for all). */
export interface ParishMemberReportFormValues {
  fromDate: string
  toDate: string
  birthFromDate: string
  birthToDate: string
  gender: string
  maritalStatus: string
}

/** The columns every sacramental report shares (`SacramentReportRowResult`): the entry, its code, the place, the minister and the register book reference. */
export interface SacramentReportRowBase {
  id: number
  code: string
  place: string
  ministerName: string
  bookNumber?: string | null
  bookPage?: string | null
  entryNumber?: string | null
}

/** The columns of a sacramental report about one person: the member's family (none for a non-member) and "Last, First Middle". */
export interface SacramentPersonReportRow extends SacramentReportRowBase {
  familyName?: string | null
  personName: string
}

/** A row of the Baptism Report (`BaptismReportResult`, feature 79). */
export interface BaptismReportRow extends SacramentPersonReportRow {
  baptismName: string
  fatherName: string
  motherName: string
  godfatherName?: string | null
  godmotherName?: string | null
  dateOfBirth?: string | null
  baptismDate: string
}

/** A row of the Holy Eucharist Report (`EucharistReportResult`, feature 80). */
export interface EucharistReportRow extends SacramentPersonReportRow {
  fatherName?: string | null
  motherName?: string | null
  eucharistDate: string
  reconciliationDate?: string | null
}

/** A row of the Confirmation Report (`ConfirmationReportResult`, feature 81). */
export interface ConfirmationReportRow extends SacramentPersonReportRow {
  confirmationName?: string | null
  fatherName?: string | null
  motherName?: string | null
  sponsorName?: string | null
  confirmationDate: string
}

/** A row of the Matrimony Report (`MatrimonyReportResult`, feature 82). */
export interface MatrimonyReportRow extends SacramentReportRowBase {
  groomName: string
  groomFatherName?: string | null
  groomMotherName?: string | null
  brideName: string
  brideFatherName?: string | null
  brideMotherName?: string | null
  marriageDate: string
  firstWitnessName: string
  secondWitnessName: string
}

/** A row of the Bereavement And Funeral Report (`FuneralReportResult`, feature 83). */
export interface FuneralReportRow extends SacramentPersonReportRow {
  dateOfDeath: string
  placeOfDeath: string
  causeOfDeath?: string | null
  spouseName?: string | null
  burialDate: string
  burialPlace?: string | null
}

/** The five sacramental reports (features 79 to 83). */
export type SacramentReportKind = 'baptisms' | 'eucharists' | 'confirmations' | 'matrimonies' | 'funerals'

/** Who gets a mailing label (`MailingLabelTarget`): 1 families, 2 members, 3 staff, 4 clergy, 5 religious men, 6 religious women. */
export type MailingLabelTarget = 1 | 2 | 3 | 4 | 5 | 6

/** What a mailing label says (`MailingLabelFormat`, the five legacy formats; 1, 4 and 5 give one label per family). */
export type MailingLabelFormat = 1 | 2 | 3 | 4 | 5

/** The query of the mailing labels (feature 71). */
export interface MailingLabelQuery {
  target: MailingLabelTarget
  format: MailingLabelFormat
}

/** One mailing label (`MailingLabelResult`): the addressee and, for formats 1 and 2, the address lines (the country only when it is not the parish's). */
export interface MailingLabel {
  id: number
  addressTo: string
  addressLine1?: string | null
  addressLine2?: string | null
  cityLine?: string | null
  countryName?: string | null
}

/** A row of the Mass Request Report (`MassRequestListResult`, feature 75); the status is 1 Requested, 2 Approved, 3 Rejected. */
export interface MassRequestReportRow {
  id: number
  churchName: string
  familyName?: string | null
  requesterName: string
  email: string
  mobile: string
  dedicatedTo?: string | null
  intention: string
  firstChoiceDate: string
  secondChoiceDate?: string | null
  status: number
  requestedAt: string
}

/** The filters of the Mass Request Report: the request date range (both required, like the legacy page) and optionally one status. */
export interface MassRequestReportFilter extends ReportRangeFilter {
  status?: number
}

/** The query of one page of the Mass Request Report. */
export type MassRequestReportQuery = PageQuery & MassRequestReportFilter

/** The values of the Mass Request Report filter form; the status select holds text (`''` for all). */
export interface MassRequestReportFormValues extends ReportRangeFormValues {
  status: string
}
/** The report a print or an export is for, with its filters (the paging is not sent: the API reads every row up to its limit). */
export type ReportRequest =
  | { kind: 'birthdays' | 'registeredMembers' | 'memberNotes'; filter: ReportRangeFilter }
  | { kind: 'parishMembers'; filter: ParishMemberReportFilter }
  | { kind: 'directory'; filter: DirectoryFilter }
  | { kind: 'familyStatistics'; filter: FamilyStatisticsFilter }
  | { kind: 'ministryMembers'; filter: MinistryMemberReportFilter }
  | { kind: 'ministries'; filter: MinistryReportFilter }
  | { kind: SacramentReportKind; filter: ReportRangeFilter }
  | { kind: 'massRequests'; filter: MassRequestReportFilter }

/** What the print page receives in `location.state`: the report and the page to go back to. */
export interface ReportPrintState {
  request: ReportRequest
  backTo: string
}

/** The answer of a print, tagged with its report so the print page picks the matching columns. */
export type ReportPrintData =
  | { kind: 'birthdays'; print: ReportPrint<MemberReportRow> }
  | { kind: 'registeredMembers' | 'parishMembers'; print: ReportPrint<MemberListReportRow> }
  | { kind: 'memberNotes'; print: ReportPrint<MemberNoteReportRow> }
  | { kind: 'directory'; type: DirectoryType; print: ReportPrint<DirectoryEntry> }
  | { kind: 'familyStatistics'; print: ReportPrint<FamilyStatisticsMonth> }
  | { kind: 'ministryMembers'; print: ReportPrint<MinistryMemberReportRow> }
  | { kind: 'ministries'; print: ReportPrint<MinistryReportRow> }
  | { kind: 'baptisms'; print: ReportPrint<BaptismReportRow> }
  | { kind: 'eucharists'; print: ReportPrint<EucharistReportRow> }
  | { kind: 'confirmations'; print: ReportPrint<ConfirmationReportRow> }
  | { kind: 'matrimonies'; print: ReportPrint<MatrimonyReportRow> }
  | { kind: 'funerals'; print: ReportPrint<FuneralReportRow> }
  | { kind: 'massRequests'; print: ReportPrint<MassRequestReportRow> }

/**
 * A template a sacrament's certificate can be printed with (Parish API `GetCertificateTemplateOptions`, `CertificateTemplateResult`): a built-in layout or one of the
 * parish's own designs (Report Settings); `isSelected` marks the one the parish prints by default.
 */
export interface CertificateTemplateOption {
  sacramentType: number
  code: string
  name: string
  isSelected: boolean
}

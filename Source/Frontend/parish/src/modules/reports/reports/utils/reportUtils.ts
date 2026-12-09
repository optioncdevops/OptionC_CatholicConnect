import type { Datum } from '@app/components/charts'
import type { TableState } from '@app/components/dataTable'
import type { FieldOption } from '@app/components/formControls'
import type { LabelSheetItem, PrintableTableColumn } from '@app/components/ui'
import { formatDate, formatDateTime, monthEndIsoDate, monthName, monthStartIsoDate, shiftIsoDate, todayIsoDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, intToText, joinFilled, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  BaptismReportRow,
  ConfirmationReportRow,
  DirectoryEntry,
  DirectoryFilter,
  DirectoryQuery,
  DirectoryType,
  EucharistReportRow,
  FamilyStatisticsFilter,
  FamilyStatisticsMonth,
  FuneralReportRow,
  MailingLabel,
  MailingLabelFormat,
  MailingLabelTarget,
  MassRequestReportFilter,
  MassRequestReportFormValues,
  MassRequestReportQuery,
  MassRequestReportRow,
  MatrimonyReportRow,
  MemberListReportRow,
  MemberNoteReportRow,
  MemberReportRow,
  MinistryKind,
  MinistryMemberReportFilter,
  MinistryMemberReportQuery,
  MinistryMemberReportRow,
  MinistryReportFilter,
  MinistryReportQuery,
  MinistryReportRow,
  ParishMemberReportFilter,
  ParishMemberReportFormValues,
  ParishMemberReportQuery,
  ReportHeader,
  ReportPrint,
  ReportPrintState,
  ReportRangeFilter,
  ReportRangeFormValues,
  ReportRangeQuery,
  ReportRequest,
  SacramentReportRowBase,
  CertificateTemplateOption,
} from '../types/Report.types'
import { REPORT_CHOICES } from '../validators/Report.validator'

/** The routes of the reports (the `RoutePath` values of script 054) and of the two pages they open. */
export const REPORT_PATHS = Object.freeze({
  birthdays: '/birthday-report',
  registeredMembers: '/member-statistics',
  memberNotes: '/member-notes-report',
  parishMembers: '/parish-member-report',
  directory: '/member-directory',
  directoryFamily: '/directory-family',
  familyStatistics: '/family-statistics',
  ministryMembers: '/tags',
  ministries: '/parish-ministry-report',
  baptisms: '/baptism-report',
  eucharists: '/eucharist-report',
  confirmations: '/confirmation-report',
  matrimonies: '/matrimony-report',
  funerals: '/funeral-report',
  mailingLabels: '/mailing-labels',
  massRequests: '/mass-request-report',
  print: '/report-print',
  baptismCertificate: '/baptism-report-certificate',
  holyCommunionCertificate: '/holy-communion-report-certificate',
  confirmationCertificate: '/confirmation-report-certificate',
  matrimonyCertificate: '/matrimony-report-certificate',
} as const)

/** The titles of the reports (the API's `ReportTexts`), used for the page titles of the print and the names of the Excel files. */
export const REPORT_TITLES = Object.freeze({
  birthdays: 'Birthday Report',
  registeredMembers: 'Member Statistics Report',
  parishMembers: 'Parish Member Report',
  memberNotes: 'Member Notes Report',
  familyStatistics: 'Family Statistics Report',
  ministryMembers: 'Ministry Members Report',
  ministries: 'Parish Ministries Report',
  baptisms: 'Baptism Report',
  eucharists: 'Holy Eucharist Report',
  confirmations: 'Confirmation Report',
  matrimonies: 'Matrimony Report',
  funerals: 'Bereavement And Funeral Report',
  massRequests: 'Mass Request Report',
} as const)

/** Who gets a mailing label (`MailingLabelTarget`), in the order of the select. */
export const MAILING_LABEL_TARGET_OPTIONS: readonly { value: string; label: string }[] = [
  { value: '1', label: 'All Families' },
  { value: '2', label: 'All Members' },
  { value: '3', label: 'All Staff' },
  { value: '4', label: 'All Clergy' },
  { value: '5', label: 'All Religious Men' },
  { value: '6', label: 'All Religious Women' },
]

/** The five label formats (`MailingLabelFormat`, the legacy texts); 1, 4 and 5 are family formats. */
export const MAILING_LABEL_FORMAT_OPTIONS: readonly { value: string; label: string }[] = [
  { value: '1', label: 'To The [Family Name] Family' },
  { value: '2', label: '[First Name] [Last Name]' },
  { value: '3', label: '[First Name] [Last Name] Only (No Address)' },
  { value: '4', label: 'To The [Family Name] Family (No Address)' },
  { value: '5', label: '[Family Name] (No Address)' },
]

/** The family formats: one label per family, for the families and the members only (the API refuses them for the other targets). */
const FAMILY_LABEL_FORMATS: readonly string[] = ['1', '4', '5']

/** The label formats a target offers: every format for the families and the members, the person formats for the others. */
export const mailingLabelFormatOptions = (target: string): readonly { value: string; label: string }[] =>
  target === '1' || target === '2' ? MAILING_LABEL_FORMAT_OPTIONS : MAILING_LABEL_FORMAT_OPTIONS.filter((option) => !FAMILY_LABEL_FORMATS.includes(option.value))

/** The label target of a select text, or the families for an empty or unknown one. */
export const toMailingLabelTarget = (value: string): MailingLabelTarget => {
  const target = toNumberOrUndefined(value)
  return target === 2 || target === 3 || target === 4 || target === 5 || target === 6 ? target : 1
}

/** The label format of a select text, or format 1 for an empty or unknown one. */
export const toMailingLabelFormat = (value: string): MailingLabelFormat => {
  const format = toNumberOrUndefined(value)
  return format === 2 || format === 3 || format === 4 || format === 5 ? format : 1
}

/** The labels of the API as label sheet items: the addressee, the address lines, "City, State Zip" and a foreign country. */
export const mailingLabelItems = (labels: readonly MailingLabel[]): LabelSheetItem[] =>
  labels.map((label) => ({ key: intToText(label.id), lines: [label.addressTo, label.addressLine1, label.addressLine2, label.cityLine, label.countryName] }))

/** The directory types with their titles, in the order of the select. */
export const DIRECTORY_TYPE_OPTIONS: readonly { value: string; label: string }[] = [
  { value: '1', label: 'Active Members' },
  { value: '2', label: 'Inactive Members' },
  { value: '3', label: 'Religious Men' },
  { value: '4', label: 'Religious Women' },
  { value: '5', label: 'Clergy' },
  { value: '6', label: 'Families' },
]

/** The gender choices of the parish member report (empty = all). */
export const GENDER_FILTER_OPTIONS = [{ value: REPORT_CHOICES.male, label: 'Male' }, { value: REPORT_CHOICES.female, label: 'Female' }]

/** The marital status choices of the parish member report (empty = all). */
export const MARITAL_FILTER_OPTIONS = [{ value: REPORT_CHOICES.single, label: 'Single' }, { value: REPORT_CHOICES.married, label: 'Married' }]

/** The ministry kinds of the API (`MinistryKind`) with their words, in the order of the select. */
export const MINISTRY_KIND_OPTIONS: readonly { value: string; label: string }[] = [
  { value: '2', label: 'Council' },
  { value: '1', label: 'Association' },
  { value: '4', label: 'Community' },
]

/** The ministry member statuses of the API (1 Active, 2 Inactive, 3 Exit). */
export const MINISTRY_MEMBER_STATUS_OPTIONS: readonly { value: string; label: string }[] = [
  { value: '1', label: 'Active' },
  { value: '2', label: 'Inactive' },
  { value: '3', label: 'Exit' },
]

/** The ministry kind of a select text, or `undefined` for an empty or unknown one. */
export const toMinistryKind = (value: string): MinistryKind | undefined => {
  const kind = toNumberOrUndefined(value)
  return kind === 1 || kind === 2 || kind === 4 ? kind : undefined
}

/** "Association", "Council", "Community" or an empty text. */
export const ministryKindText = (kind: number | null | undefined): string => MINISTRY_KIND_OPTIONS.find((option) => option.value === intToText(kind))?.label ?? ''

/** "Active", "Inactive", "Exit" or an empty text. */
export const ministryMemberStatusText = (status: number | null | undefined): string => MINISTRY_MEMBER_STATUS_OPTIONS.find((option) => option.value === intToText(status))?.label ?? ''

/** The directory type of a select text, or Active Members for an unknown one. */
export const toDirectoryType = (value: string): DirectoryType => {
  const type = toNumberOrUndefined(value)
  return type === 2 || type === 3 || type === 4 || type === 5 || type === 6 ? type : 1
}

/** The title of a directory type. */
export const directoryTitle = (type: DirectoryType): string => DIRECTORY_TYPE_OPTIONS.find((option) => option.value === intToText(type))?.label ?? ''

/** The birthday filters of this month (the first to the last day). */
export const defaultBirthdayFilters = (): ReportRangeFormValues => ({ fromDate: monthStartIsoDate(todayIsoDate()), toDate: monthEndIsoDate(todayIsoDate()) })

/** The filters of the last six months (the legacy default of the member statistics and notes reports). */
export const defaultRecentFilters = (): ReportRangeFormValues => ({ fromDate: shiftIsoDate(todayIsoDate(), -6), toDate: todayIsoDate() })

/** The filters of the last twelve months (the sacramental reports). */
export const defaultYearFilters = (): ReportRangeFormValues => ({ fromDate: shiftIsoDate(todayIsoDate(), -12), toDate: todayIsoDate() })

/** The parish member filters: added in the last six months, every other filter for all. */
export const defaultParishMemberFilters = (): ParishMemberReportFormValues => ({ ...defaultRecentFilters(), birthFromDate: '', birthToDate: '', gender: '', maritalStatus: '' })

/** The search and sort of the table, sent with the filters to a page, a print and an export. */
const tableOrder = (state: TableState) => ({ search: emptyToUndefined(state.search), sortBy: state.sorting[0]?.id, sortDescending: state.sorting[0]?.desc })

/** The paging of the table. */
const tablePage = (state: TableState) => ({ pageNumber: state.pageIndex + 1, pageSize: state.pageSize })

/** The filter of a range report from the applied form values and the table (search, sort). */
export const toRangeFilter = (values: ReportRangeFormValues, state: TableState): ReportRangeFilter => ({ fromDate: values.fromDate, toDate: values.toDate, ...tableOrder(state) })

/** The query of one page of a range report. */
export const toRangeQuery = (values: ReportRangeFormValues, state: TableState): ReportRangeQuery => ({ ...toRangeFilter(values, state), ...tablePage(state) })

/** The filter of the parish member report: an empty field is not sent (all). */
export const toParishMemberFilter = (values: ParishMemberReportFormValues, state: TableState): ParishMemberReportFilter => ({
  fromDate: emptyToUndefined(values.fromDate),
  toDate: emptyToUndefined(values.toDate),
  birthFromDate: emptyToUndefined(values.birthFromDate),
  birthToDate: emptyToUndefined(values.birthToDate),
  gender: toNumberOrUndefined(values.gender),
  maritalStatus: toNumberOrUndefined(values.maritalStatus),
  ...tableOrder(state),
})

/** The query of one page of the parish member report. */
export const toParishMemberQuery = (values: ParishMemberReportFormValues, state: TableState): ParishMemberReportQuery => ({ ...toParishMemberFilter(values, state), ...tablePage(state) })

/** The filter of a directory type. */
export const toDirectoryFilter = (type: DirectoryType, state: TableState): DirectoryFilter => ({ type, ...tableOrder(state) })

/** The query of one page of a directory type. */
export const toDirectoryQuery = (type: DirectoryType, state: TableState): DirectoryQuery => ({ ...toDirectoryFilter(type, state), ...tablePage(state) })

/** The family statistics filter of a year and a church select text (empty = every family); `undefined` while no year is known. */
export const toFamilyStatisticsFilter = (year: number | undefined, churchId: string): FamilyStatisticsFilter | undefined =>
  year === undefined ? undefined : { year, churchId: toNumberOrUndefined(churchId) }

/** The filter of the ministry members report: the kind and the ministry select text (empty = every ministry of the kind). */
export const toMinistryMemberFilter = (kind: MinistryKind, ministryId: string, state: TableState): MinistryMemberReportFilter => ({ kind, ministryId: toNumberOrUndefined(ministryId), ...tableOrder(state) })

/** The query of one page of the ministry members report. */
export const toMinistryMemberQuery = (kind: MinistryKind, ministryId: string, state: TableState): MinistryMemberReportQuery => ({ ...toMinistryMemberFilter(kind, ministryId, state), ...tablePage(state) })

/** The filter of the parish ministries report: the kind select text (empty = every kind). */
export const toMinistryFilter = (kind: string, state: TableState): MinistryReportFilter => ({ kind: toMinistryKind(kind), ...tableOrder(state) })

/** The query of one page of the parish ministries report. */
export const toMinistryQuery = (kind: string, state: TableState): MinistryReportQuery => ({ ...toMinistryFilter(kind, state), ...tablePage(state) })

/** One figure of the family statistics per month for a chart (the short month name and the value). */
export const familyStatisticsChart = (months: FamilyStatisticsMonth[], pick: (month: FamilyStatisticsMonth) => number): Datum[] =>
  months.map((month) => ({ name: monthName(month.monthNumber, 'short'), value: pick(month) }))

/** The name of the Excel file of a report. */
export const exportFileName = (request: ReportRequest): string =>
  `${request.kind === 'directory' ? directoryTitle(request.filter.type) : REPORT_TITLES[request.kind]}.xlsx`

/** "Male", "Female" or `''`. */
export const genderText = (gender: number | null | undefined): string => GENDER_FILTER_OPTIONS.find((option) => option.value === intToText(gender))?.label ?? ''

/** "Single", "Married" or `''`. */
export const maritalStatusText = (status: number | null | undefined): string => MARITAL_FILTER_OPTIONS.find((option) => option.value === intToText(status))?.label ?? ''

/** "Active" or "Inactive". */
export const statusText = (isActive: boolean): string => (isActive ? 'Active' : 'Inactive')

/** The letterhead lines of a print: the parish, its address, the diocese. */
export const reportLetterhead = (header: ReportHeader): string[] => [
  header.parishName,
  joinFilled([header.addressLine1, header.addressLine2, header.city, header.stateName, header.zipCode, header.countryName]),
  header.dioceseName,
]

/** The line under a print: the time it was read (local time) and the caller. */
export const printedLine = (print: ReportPrint<unknown>): string =>
  print.header.printedBy ? `Printed On ${formatDateTime(print.printedOn)} By ${print.header.printedBy}` : `Printed On ${formatDateTime(print.printedOn)}`

/** The report and the page to go back to that the print page received in `location.state`, or `undefined` when the state is missing or not a report. */
export const reportPrintStateFrom = (state: unknown): ReportPrintState | undefined => {
  if (typeof state !== 'object' || state === null || !('request' in state) || !('backTo' in state) || typeof state.backTo !== 'string') return undefined
  const { request } = state
  if (typeof request !== 'object' || request === null || !('kind' in request) || !('filter' in request) || typeof request.filter !== 'object' || request.filter === null) return undefined
  const kinds: readonly unknown[] = ['birthdays', 'registeredMembers', 'memberNotes', 'parishMembers', 'directory', 'familyStatistics', 'ministryMembers', 'ministries', 'baptisms', 'eucharists', 'confirmations', 'matrimonies', 'funerals', 'massRequests']
  return kinds.includes(request.kind) ? (state as ReportPrintState) : undefined
}

/** The statuses of the Mass Request Report filter (`MassRequestStatus`: 1 Requested, 2 Approved, 3 Rejected). */
export const MASS_REQUEST_STATUS_FILTER_OPTIONS: readonly { value: string; label: string }[] = [
  { value: '1', label: 'Requested' },
  { value: '2', label: 'Approved' },
  { value: '3', label: 'Rejected' },
]

/** "Requested", "Approved", "Rejected" or `''`. */
export const massRequestStatusText = (status: number | null | undefined): string => MASS_REQUEST_STATUS_FILTER_OPTIONS.find((option) => option.value === intToText(status))?.label ?? ''

/** The Mass Request Report filters shown first: the last six months (the legacy default), every status. */
export const defaultMassRequestFilters = (): MassRequestReportFormValues => ({ ...defaultRecentFilters(), status: '' })

/** The filter of a Mass Request Report print or export: the range, the status that is set and the table's search and sort. */
export const toMassRequestFilter = (values: MassRequestReportFormValues, state: TableState): MassRequestReportFilter => ({
  fromDate: values.fromDate,
  toDate: values.toDate,
  status: toNumberOrUndefined(values.status),
  ...tableOrder(state),
})

/** The query of one page of the Mass Request Report. */
export const toMassRequestQuery = (values: MassRequestReportFormValues, state: TableState): MassRequestReportQuery => ({ ...toMassRequestFilter(values, state), ...tablePage(state) })

/** The family id the drill-down received in `location.state` (`{ id }`), or `undefined`. */
export const familyIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' && Number.isSafeInteger(state.id) && state.id > 0 ? state.id : undefined
}

/** The print columns of the Birthday Report. */
export const BIRTHDAY_PRINT_COLUMNS: PrintableTableColumn<MemberReportRow>[] = [
  { key: 'code', header: 'Id', cell: (row) => row.code },
  { key: 'name', header: 'Member Name', cell: (row) => row.fullName },
  { key: 'familyName', header: 'Family Name', cell: (row) => row.familyName },
  { key: 'dateOfBirth', header: 'Date Of Birth', cell: (row) => formatDate(row.dateOfBirth) },
  { key: 'mobile', header: 'Mobile Number', cell: (row) => row.mobile },
  { key: 'email', header: 'Email', cell: (row) => row.email },
]

/** The print columns of the Member Statistics report, and with the gender and marital status those of the Parish Member report. */
export const memberListPrintColumns = (withProfile: boolean): PrintableTableColumn<MemberListReportRow>[] => [
  { key: 'code', header: 'Id', cell: (row) => row.code },
  { key: 'name', header: 'Member Name', cell: (row) => row.fullName },
  { key: 'familyName', header: 'Family Name', cell: (row) => row.familyName },
  ...(withProfile
    ? [
        { key: 'gender', header: 'Gender', cell: (row: MemberListReportRow) => genderText(row.gender) },
        { key: 'maritalStatus', header: 'Marital Status', cell: (row: MemberListReportRow) => maritalStatusText(row.maritalStatus) },
      ]
    : []),
  { key: 'email', header: 'Email', cell: (row) => row.email },
  { key: 'mobile', header: 'Mobile Number', cell: (row) => row.mobile },
  { key: 'dateOfBirth', header: 'Date Of Birth', cell: (row) => formatDate(row.dateOfBirth) },
  { key: 'registeredOn', header: 'Registered Date', cell: (row) => formatDate(row.registeredOn) },
  { key: 'city', header: 'City', cell: (row) => row.city },
  { key: 'status', header: 'Status', cell: (row) => statusText(row.isActive) },
]

/** The print columns of the Member Notes report. */
export const MEMBER_NOTE_PRINT_COLUMNS: PrintableTableColumn<MemberNoteReportRow>[] = [
  { key: 'code', header: 'Id', cell: (row) => row.code },
  { key: 'name', header: 'Member Name', cell: (row) => row.fullName },
  { key: 'mobile', header: 'Mobile Number', cell: (row) => row.mobile },
  { key: 'noteDate', header: 'Note Date', cell: (row) => formatDate(row.noteDate) },
  { key: 'title', header: 'Title', cell: (row) => row.title },
  { key: 'notes', header: 'Notes', cell: (row) => row.notes },
]

/** The print columns of a directory type (members, religious people, clergy or families). */
export const directoryPrintColumns = (type: DirectoryType): PrintableTableColumn<DirectoryEntry>[] => {
  if (type === 3 || type === 4)
    return [
      { key: 'name', header: 'Name', cell: (row) => row.name },
      { key: 'position', header: 'Position', cell: (row) => row.position },
      { key: 'mobile', header: 'Mobile Number', cell: (row) => row.mobile },
      { key: 'email', header: 'Email', cell: (row) => row.email },
      { key: 'dateOfBirth', header: 'Date Of Birth', cell: (row) => formatDate(row.dateOfBirth) },
    ]
  if (type === 5)
    return [
      { key: 'name', header: 'Name', cell: (row) => row.name },
      { key: 'position', header: 'Position', cell: (row) => row.position },
      { key: 'mobile', header: 'Mobile Number', cell: (row) => row.mobile },
      { key: 'email', header: 'Email', cell: (row) => row.email },
    ]
  if (type === 6)
    return [
      { key: 'code', header: 'Id', cell: (row) => row.code },
      { key: 'name', header: 'Family Name', cell: (row) => row.name },
      { key: 'headName', header: 'Head Of Family', cell: (row) => row.headName },
      { key: 'memberCount', header: 'Total Members', align: 'end', cell: (row) => intToText(row.memberCount) },
      { key: 'mobile', header: 'Home Phone', cell: (row) => row.mobile },
      { key: 'email', header: 'Email', cell: (row) => row.email },
      { key: 'registeredOn', header: 'Registered Date', cell: (row) => formatDate(row.registeredOn) },
      { key: 'status', header: 'Status', cell: (row) => statusText(row.isActive) },
    ]
  return [
    { key: 'code', header: 'Id', cell: (row) => row.code },
    { key: 'name', header: 'Member Name', cell: (row) => row.name },
    { key: 'familyName', header: 'Family Name', cell: (row) => row.familyName },
    { key: 'gender', header: 'Gender', cell: (row) => genderText(row.gender) },
    { key: 'maritalStatus', header: 'Marital Status', cell: (row) => maritalStatusText(row.maritalStatus) },
    { key: 'mobile', header: 'Mobile Number', cell: (row) => row.mobile },
    { key: 'email', header: 'Email', cell: (row) => row.email },
    { key: 'dateOfBirth', header: 'Date Of Birth', cell: (row) => formatDate(row.dateOfBirth) },
    { key: 'status', header: 'Status', cell: (row) => statusText(row.isActive) },
  ]
}

/** The print columns of the family statistics. */
export const FAMILY_STATISTICS_PRINT_COLUMNS: PrintableTableColumn<FamilyStatisticsMonth>[] = [
  { key: 'month', header: 'Month', cell: (row) => monthName(row.monthNumber) },
  { key: 'newFamilies', header: 'New Families', align: 'end', cell: (row) => intToText(row.newFamilies) },
  { key: 'activeFamilies', header: 'Active Families', align: 'end', cell: (row) => intToText(row.activeFamilies) },
  { key: 'inactiveFamilies', header: 'Inactive Families', align: 'end', cell: (row) => intToText(row.inactiveFamilies) },
  { key: 'deletedFamilies', header: 'Deleted Families', align: 'end', cell: (row) => intToText(row.deletedFamilies) },
  { key: 'transferredFamilies', header: 'Transferred Families', align: 'end', cell: (row) => intToText(row.transferredFamilies) },
]

/** The print columns of the ministry members report. */
export const MINISTRY_MEMBER_PRINT_COLUMNS: PrintableTableColumn<MinistryMemberReportRow>[] = [
  { key: 'ministryName', header: 'Ministry Name', cell: (row) => row.ministryName },
  { key: 'name', header: 'Name', cell: (row) => row.personName },
  { key: 'personType', header: 'Person Type', cell: (row) => row.personTypeName },
  { key: 'role', header: 'Role', cell: (row) => row.managementRoleName },
  { key: 'dateFrom', header: 'Date Of Joining', cell: (row) => formatDate(row.dateFrom) },
  { key: 'dateTo', header: 'Date Of Exit', cell: (row) => (row.dateTo ? formatDate(row.dateTo) : '') },
  { key: 'status', header: 'Status', cell: (row) => ministryMemberStatusText(row.status) },
]

/** The print columns of the parish ministries report. */
export const MINISTRY_PRINT_COLUMNS: PrintableTableColumn<MinistryReportRow>[] = [
  { key: 'kind', header: 'Ministry Type', cell: (row) => ministryKindText(row.kind) },
  { key: 'name', header: 'Ministry Name', cell: (row) => row.name },
  { key: 'directorNames', header: 'Ministry Head', cell: (row) => row.directorNames },
  { key: 'establishedOn', header: 'Date Established', cell: (row) => formatDate(row.establishedOn) },
  { key: 'status', header: 'Status', cell: (row) => statusText(row.isActive) },
  { key: 'activeMemberCount', header: 'Active Members', align: 'end', cell: (row) => intToText(row.activeMemberCount) },
]

/** The register book reference of an entry ("Book 4, Page 12, Entry 7"), `-` when none is recorded. */
export const registerReference = (row: SacramentReportRowBase): string =>
  joinFilled([row.bookNumber ? `Book ${row.bookNumber}` : '', row.bookPage ? `Page ${row.bookPage}` : '', row.entryNumber ? `Entry ${row.entryNumber}` : ''])

/** "Godfather / Godmother" of a baptism, the one recorded when there is one. */
export const godparentNames = (row: BaptismReportRow): string => joinFilled([row.godfatherName, row.godmotherName], ' / ')

/** The print columns of the Baptism Report. */
export const BAPTISM_PRINT_COLUMNS: PrintableTableColumn<BaptismReportRow>[] = [
  { key: 'code', header: 'Baptism Id', cell: (row) => row.code },
  { key: 'name', header: 'Name', cell: (row) => row.personName },
  { key: 'familyName', header: 'Family Name', cell: (row) => row.familyName },
  { key: 'baptismName', header: 'Baptism Name', cell: (row) => row.baptismName },
  { key: 'fatherName', header: 'Father Name', cell: (row) => row.fatherName },
  { key: 'motherName', header: 'Mother Name', cell: (row) => row.motherName },
  { key: 'godparents', header: 'Godparents', cell: (row) => godparentNames(row) },
  { key: 'dateOfBirth', header: 'Date Of Birth', cell: (row) => formatDate(row.dateOfBirth) },
  { key: 'baptismDate', header: 'Baptism Date', cell: (row) => formatDate(row.baptismDate) },
  { key: 'place', header: 'Place', cell: (row) => row.place },
  { key: 'ministerName', header: 'Minister', cell: (row) => row.ministerName },
  { key: 'register', header: 'Register', cell: (row) => registerReference(row) },
]

/** The print columns of the Holy Eucharist Report. */
export const EUCHARIST_PRINT_COLUMNS: PrintableTableColumn<EucharistReportRow>[] = [
  { key: 'code', header: 'Holy Eucharist Id', cell: (row) => row.code },
  { key: 'name', header: 'Name', cell: (row) => row.personName },
  { key: 'familyName', header: 'Family Name', cell: (row) => row.familyName },
  { key: 'fatherName', header: 'Father Name', cell: (row) => row.fatherName },
  { key: 'motherName', header: 'Mother Name', cell: (row) => row.motherName },
  { key: 'eucharistDate', header: 'Holy Eucharist Date', cell: (row) => formatDate(row.eucharistDate) },
  { key: 'reconciliationDate', header: 'First Reconciliation Date', cell: (row) => formatDate(row.reconciliationDate) },
  { key: 'place', header: 'Place', cell: (row) => row.place },
  { key: 'ministerName', header: 'Minister', cell: (row) => row.ministerName },
  { key: 'register', header: 'Register', cell: (row) => registerReference(row) },
]

/** The print columns of the Confirmation Report. */
export const CONFIRMATION_PRINT_COLUMNS: PrintableTableColumn<ConfirmationReportRow>[] = [
  { key: 'code', header: 'Confirmation Id', cell: (row) => row.code },
  { key: 'name', header: 'Name', cell: (row) => row.personName },
  { key: 'familyName', header: 'Family Name', cell: (row) => row.familyName },
  { key: 'confirmationName', header: 'Confirmation Name', cell: (row) => row.confirmationName },
  { key: 'fatherName', header: 'Father Name', cell: (row) => row.fatherName },
  { key: 'motherName', header: 'Mother Name', cell: (row) => row.motherName },
  { key: 'sponsorName', header: 'Sponsor Name', cell: (row) => row.sponsorName },
  { key: 'confirmationDate', header: 'Confirmation Date', cell: (row) => formatDate(row.confirmationDate) },
  { key: 'place', header: 'Place', cell: (row) => row.place },
  { key: 'ministerName', header: 'Minister', cell: (row) => row.ministerName },
  { key: 'register', header: 'Register', cell: (row) => registerReference(row) },
]

/** The print columns of the Matrimony Report (the parents of the spouses are in the export). */
export const MATRIMONY_PRINT_COLUMNS: PrintableTableColumn<MatrimonyReportRow>[] = [
  { key: 'code', header: 'Matrimony Id', cell: (row) => row.code },
  { key: 'groomName', header: 'Bridegroom', cell: (row) => row.groomName },
  { key: 'brideName', header: 'Bride', cell: (row) => row.brideName },
  { key: 'marriageDate', header: 'Marriage Date', cell: (row) => formatDate(row.marriageDate) },
  { key: 'firstWitnessName', header: 'First Witness', cell: (row) => row.firstWitnessName },
  { key: 'secondWitnessName', header: 'Second Witness', cell: (row) => row.secondWitnessName },
  { key: 'place', header: 'Place', cell: (row) => row.place },
  { key: 'ministerName', header: 'Minister', cell: (row) => row.ministerName },
  { key: 'register', header: 'Register', cell: (row) => registerReference(row) },
]

/** The print columns of the Bereavement And Funeral Report. */
export const FUNERAL_PRINT_COLUMNS: PrintableTableColumn<FuneralReportRow>[] = [
  { key: 'code', header: 'Funeral Id', cell: (row) => row.code },
  { key: 'name', header: 'Name', cell: (row) => row.personName },
  { key: 'familyName', header: 'Family Name', cell: (row) => row.familyName },
  { key: 'dateOfDeath', header: 'Date Of Death', cell: (row) => formatDate(row.dateOfDeath) },
  { key: 'placeOfDeath', header: 'Place Of Death', cell: (row) => row.placeOfDeath },
  { key: 'causeOfDeath', header: 'Cause Of Death', cell: (row) => row.causeOfDeath },
  { key: 'spouseName', header: 'Spouse Name', cell: (row) => row.spouseName },
  { key: 'burialDate', header: 'Burial Date', cell: (row) => formatDate(row.burialDate) },
  { key: 'burialPlace', header: 'Burial Place', cell: (row) => row.burialPlace },
  { key: 'ministerName', header: 'Minister', cell: (row) => row.ministerName },
  { key: 'register', header: 'Register', cell: (row) => registerReference(row) },
]

/** The print columns of the Mass Request Report (the legacy columns, with the church, the status and the request date). */
export const MASS_REQUEST_PRINT_COLUMNS: PrintableTableColumn<MassRequestReportRow>[] = [
  { key: 'familyName', header: 'Family Name', cell: (row) => row.familyName },
  { key: 'requesterName', header: 'Member Name', cell: (row) => row.requesterName },
  { key: 'dedicatedTo', header: 'Dedicated To', cell: (row) => row.dedicatedTo },
  { key: 'email', header: 'Email', cell: (row) => row.email },
  { key: 'mobile', header: 'Mobile Number', cell: (row) => row.mobile },
  { key: 'intention', header: 'Mass Intention', cell: (row) => row.intention },
  { key: 'churchName', header: 'Parish', cell: (row) => row.churchName },
  { key: 'firstChoiceDate', header: 'First Choice Date', cell: (row) => formatDate(row.firstChoiceDate) },
  { key: 'secondChoiceDate', header: 'Second Choice Date', cell: (row) => formatDate(row.secondChoiceDate) },
  { key: 'status', header: 'Status', cell: (row) => massRequestStatusText(row.status) },
  { key: 'requestedAt', header: 'Request Date', cell: (row) => formatDate(row.requestedAt) },
]

/**
 * The report names and URL parameter names of the Report API (its `PrintCatalog`; the backend names are the contract). A report URL is
 * `{Name}?{parameter}={value}`, read by the DevExpress viewer endpoint `DXXRDV`.
 */
export const REPORT_VIEWER = Object.freeze({
  baptismCertificate: 'BaptismCertificate',
  holyCommunionCertificate: 'HolyCommunionCertificate',
  confirmationCertificate: 'ConfirmationCertificate',
  matrimonyCertificate: 'MatrimonyCertificate',
  idParameter: 'id',
  templateParameter: 'template',
  ticketParameter: 'ticket',
} as const)

/** The name of a sacrament certificate report of the Report API (`REPORT_VIEWER`, without the parameter names). */
export type CertificateReportName = Exclude<(typeof REPORT_VIEWER)[keyof typeof REPORT_VIEWER], typeof REPORT_VIEWER.idParameter | typeof REPORT_VIEWER.templateParameter | typeof REPORT_VIEWER.ticketParameter>

/** The sacrament of each certificate report (Parish API `CertificateSacrament`), to find the parish's template for it (Report Settings). */
const CERTIFICATE_SACRAMENT: Readonly<Record<CertificateReportName, number>> = Object.freeze({
  [REPORT_VIEWER.baptismCertificate]: 1,
  [REPORT_VIEWER.holyCommunionCertificate]: 2,
  [REPORT_VIEWER.confirmationCertificate]: 3,
  [REPORT_VIEWER.matrimonyCertificate]: 4,
})

/** The templates this certificate can be printed with (built-in and the parish's own, Report Settings), as the choices of the page's Template select (the code is the value). */
export const certificateTemplateChoices = (templates: readonly CertificateTemplateOption[] | undefined, reportName: CertificateReportName): FieldOption[] =>
  (templates ?? []).filter((template) => template.sacramentType === CERTIFICATE_SACRAMENT[reportName]).map((template) => ({ value: template.code, label: template.name }))

/** The template code the parish prints this certificate with by default (Report Settings), or `undefined` when it is not known (the Report API then uses its standard layout). */
export const defaultCertificateTemplateCode = (templates: readonly CertificateTemplateOption[] | undefined, reportName: CertificateReportName): string | undefined =>
  templates?.find((template) => template.sacramentType === CERTIFICATE_SACRAMENT[reportName] && template.isSelected)?.code

/** The report URL of a sacrament certificate of one entry in the parish's template (`ConfirmationCertificate?id=7&template=Standard`); without a template, only the id. */
export const toCertificateReportUrl = (reportName: CertificateReportName, id: number, template?: string): string => {
  const parameters = new URLSearchParams({ [REPORT_VIEWER.idParameter]: intToText(id) })
  if (template) parameters.set(REPORT_VIEWER.templateParameter, template)
  return `${reportName}?${parameters.toString()}`
}

/** What the one-time certificate view received in `location.state` from the member's Certificate Requests page: the report of the kind, the ticket, the layout and the page to return to. */
export interface CertificateTicketView {
  reportName: CertificateReportName
  ticket: string
  template?: string
  backTo: string
}

/** The report URL of a certificate a member views once through a single-use ticket (`BaptismCertificate?ticket=...&template=Standard`): the Report API takes the entry from the claimed ticket. */
export const toCertificateTicketReportUrl = (view: CertificateTicketView): string => {
  const parameters = new URLSearchParams({ [REPORT_VIEWER.ticketParameter]: view.ticket })
  if (view.template) parameters.set(REPORT_VIEWER.templateParameter, view.template)
  return `${view.reportName}?${parameters.toString()}`
}

/** A path of this app (`/x`), never a protocol-relative or backslash address (`//host`, `/\host`): the only return targets the certificate view accepts. */
const SAME_APP_PATH = /^\/(?![/\\])/

/** The one-time view in `location.state` (`{ kind, ticket, template, backTo }`), or `undefined` when the state is missing, the kind is not a certificate or the ticket is empty. */
export const certificateTicketFromState = (state: unknown): CertificateTicketView | undefined => {
  if (typeof state !== 'object' || state === null || !('kind' in state) || !('ticket' in state)) return undefined
  const reportName = (Object.keys(CERTIFICATE_SACRAMENT) as CertificateReportName[]).find((name) => CERTIFICATE_SACRAMENT[name] === state.kind)
  if (reportName === undefined || typeof state.ticket !== 'string' || state.ticket === '') return undefined
  const template = 'template' in state && typeof state.template === 'string' && state.template !== '' ? state.template : undefined
  const backTo = 'backTo' in state && typeof state.backTo === 'string' && SAME_APP_PATH.test(state.backTo) ? state.backTo : '/certificate-requests'
  return { reportName, ticket: state.ticket, template, backTo }
}

/** The entry id the certificate page received in `location.state` (`{ id }`), or `undefined` when the state is missing or holds no positive id. */
export const certificateIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}
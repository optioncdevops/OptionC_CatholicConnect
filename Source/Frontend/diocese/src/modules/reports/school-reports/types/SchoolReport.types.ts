/**
 * Types of the School Reports pages (menu "School Reports", feature 58). The data comes from the legacy OptionC Diocese API
 * (`ReportsController`) through the Diocese API's guarded forwarder (`/diocese/api/v1/Legacy/Reports/...`); see
 * Doc/Migration/OptionCDioceseApi/Inventory/H_school_reports.md. The legacy answers come in five kinds:
 * - XML turned into JSON: PascalCase names, every value text, a missing value left out, a one-item list as the item itself, and an
 *   empty answer as HTTP 204 with no body (the service turns it into `null`);
 * - tabular: `{ columns, rows }` with the SQL column aliases as keys (spaces included) and every value as text, never 204;
 * - multi-table: `{ tables: [tabular, tabular] }`;
 * - Excel file: `{ fileName, contentBase64, mimeType }`, the file base64 inside the JSON envelope;
 * - ad hoc results (see `AdHocReport.types.ts`).
 * The `Legacy*` types describe those answers; the other types are what the pages show (built in `utils/`).
 */

/** A legacy list that holds one item as the item itself and two or more as an array. */
export type OneOrMany<T> = T | T[]

/** One legacy `SelectOption` (`Value` and `Display`; `IsSelected` is `"1"` for the preselected one). */
export interface LegacySelectOption {
  Value?: string
  Display?: string
  IsSelected?: string
  DispOrder?: string
}

/** A legacy list of `SelectOption`s. */
export interface LegacySelectList {
  SelectOption?: OneOrMany<LegacySelectOption>
}

/** One legacy `SelectJson` of the school filter page (`id`, `text`). */
export interface LegacySelectJson {
  id?: string
  text?: string
  DispOrder?: string
}

/** One category of the legacy catalogue (`Display` is `"{DisplayCategory} ({count})"`, counted from another table than the list: not shown). */
export interface LegacyReportCategory {
  Value?: string
  DisplayCategory?: string
  Display?: string
}

/** One legacy catalogue row: a standard report (`URL` is its legacy path) or an ad hoc report (`URL` is its type, 1 to 4). */
export interface LegacyReportRow {
  ID?: string
  IsAdHoc?: string
  Category?: string
  Name?: string
  Description?: string | null
  URL?: string | null
}

/** The legacy `Reports/GetReportListPage` answer (root `ListPage`). */
export interface LegacyReportListPage {
  Categories?: { SelectOption?: OneOrMany<LegacyReportCategory> }
  Reports?: { Report?: OneOrMany<LegacyReportRow> }
}

/** The legacy `Reports/GetGenericReportPage` answer: the shared filter lists of the reports. */
export interface LegacyGenericReportPage {
  /** The schools that share their data, `-1` "All Schools" first. */
  Schools?: LegacySelectList
  /** `G{SchoolGroupID}` for a school group, `O{OrganizationID}` for a school. */
  SchoolsAndGroups?: LegacySelectList
  GradeLevels?: LegacySelectList
  /** `Value` is the start year (`2024`), `Display` the school year (`2024 - 2025`); the newest is selected. */
  Years?: LegacySelectList
}

/** The legacy `Reports/GetSchoolFilterAjaxPage` answer: the terms and grade levels of one school. */
export interface LegacySchoolFilterPage {
  Terms?: { SelectJson?: OneOrMany<LegacySelectJson> }
  GradeLevels?: { SelectJson?: OneOrMany<LegacySelectJson> }
}

/** The legacy `Reports/GetStaffListPage` answer: the staff of one school. */
export interface LegacyStaffListPage {
  Staff?: LegacySelectList
}

/** A legacy tabular answer: the column aliases in order and one object per row keyed by them, every value as text. */
export interface LegacyTabularReport {
  columns?: string[] | null
  rows?: Record<string, unknown>[] | null
}

/** A legacy multi-table answer. */
export interface LegacyMultiTableReport {
  tables?: LegacyTabularReport[] | null
}

/** A legacy Excel file: base64 inside the JSON envelope. */
export interface LegacyExcelFile {
  fileName?: string | null
  contentBase64?: string | null
  mimeType?: string | null
}

/** One row of a legacy XML table: PascalCase names, every value text (`null` for an empty text, absent for `NULL`). */
export type LegacyXmlRow = Record<string, unknown>

/** A legacy XML number or text series (`<XAxis><string>..</string></XAxis>`, `<Enrollment><int>..</int></Enrollment>`). */
export interface LegacySeries {
  string?: OneOrMany<string>
  int?: OneOrMany<string>
  decimal?: OneOrMany<string>
}

/** The legacy `Reports/GetSafeguardingVirtusReportData` answer (root `VirtusReportAjaxPage`). */
export interface LegacyVirtusReport {
  TotalSchools?: string
  TotalPeople?: string
  TotalVirtusCertified?: string
  TotalVirtusCodeOfConduct?: string
  TotalFingerPrinted?: string
  TotalStateCheck?: string
  TotalAPCertified?: string
  VirtusCertifiedPercentage?: string
  VirtusCodeOfConductPercentage?: string
  FingerPrintedPercentage?: string
  StateCheckPercentage?: string
  APCertifiedPercentage?: string
  DetailTableData?: { VirtusReportDetailTableData?: OneOrMany<LegacyXmlRow> }
  OrganizationTableData?: { VirtusReportOrganizationTableData?: OneOrMany<LegacyXmlRow> }
}

/** The legacy `Reports/GetSchoolAttendanceReportData` answer (root `AttendanceReportAjaxPage`). */
export interface LegacyAttendanceReport {
  SchoolStat?: string
  AttendanceStat?: string
  AbsentStat?: string
  TardyStat?: string
  AbsentPercentage?: string
  TardyPercentage?: string
  XAxis?: LegacySeries
  Attendance?: LegacySeries
  Absent?: LegacySeries
  Tardy?: LegacySeries
  TableData?: { AttendanceReportTableData?: OneOrMany<LegacyXmlRow> }
}

/** The legacy `Reports/GetSchoolEnrollmentTrendData` answer (root `EnrollmentTrendReportAjaxPage`). */
export interface LegacyEnrollmentTrendReport {
  TotalSchoolsStat?: string
  AverageEnrollmentStat?: string
  HighestEnrollmentStat?: string
  EnrollmentChangeStat?: string
  CurrentYear?: string
  XAxis?: LegacySeries
  Enrollment?: LegacySeries
  AverageEnrollment?: LegacySeries
  SchoolCount?: LegacySeries
  TableData?: { EnrollmentTrendReportTableData?: OneOrMany<LegacyXmlRow> }
}

/** The legacy `Reports/GetStudentRetentionSummaryData` answer (root `StudentRetentionSummaryAjaxPage`). */
export interface LegacyRetentionSummary {
  School?: string
  TargetSchoolYear?: string
  EnrolledThisYear?: string
  Remained?: string
  Withdrawn?: string
  PartialYear?: string
  New?: string
  Started?: string
  Graduated?: string
  AverageYears?: string
  /** Top 8: `Display` is the location or comment, `Value` the count. */
  NewLocations?: LegacySelectList
  WithdrawalLocations?: LegacySelectList
  WithdrawalComments?: LegacySelectList
  Students?: { StudentEnrollment?: OneOrMany<LegacyXmlRow> }
}

/** One school of the legacy School Days page. */
export interface LegacySchoolDaysSchool {
  ID?: string
  Name?: string
  Phone?: string | null
  InstructionDays?: string
  ProfessionalDays?: string
  ApprovalStatusID?: string
  ApprovalReason?: string | null
}

/** The legacy `Reports/GetSchoolDaysReportPage` answer (root `SchoolDaysReportPage`). */
export interface LegacySchoolDaysPage {
  Schools?: { SchoolDaysReportOrganization?: OneOrMany<LegacySchoolDaysSchool> }
  ApprovalStatuses?: LegacySelectList
}

/** The keys of the general school reports this portal offers (owner decision: no NYS, Terra Nova, Healthy High Five or Religious Ed export). */
export type SchoolReportKey =
  | 'professional-staff'
  | 'safeguarding-virtus'
  | 'school-classes-teachers'
  | 'school-archive'
  | 'prospect-contact-export'
  | 'school-attendance'
  | 'enrollment-grade-gender'
  | 'top-5-zip-codes'
  | 'prospect-counts'
  | 'bus-information'
  | 'c-star-grades'
  | 'ncea-export'
  | 'feature-usage-export'
  | 'free-reduced-meal'
  | 'missing-attendance'
  | 'student-profile-export'
  | 'school-registration-next-year'
  | 'school-enrollment-by-grade'
  | 'school-enrollment-trend'
  | 'parish-enrollment-by-grade'
  | 'non-report-card-courses'
  | 'student-retention-summary'
  | 'student-contact-export'
  | 'staff-professional-development'

/** The legacy report actions that answer data for a table (tabular, multi-table or XML). */
export type ReportDataAction =
  | 'GetProfessionalStaffReportData'
  | 'GetSafeguardingVirtusReportData'
  | 'GetSchoolClassesAndTeachersData'
  | 'GetSchoolAttendanceReportData'
  | 'GetEnrollmentByGradeGenderData'
  | 'GetTop5ZipCodesReportData'
  | 'GetSchoolProspectCountsReportData'
  | 'GetBusInformationReportData'
  | 'GetCStarGradesReportData'
  | 'GetFreeOrReducedMealsReportData'
  | 'GetMissingAttendanceReportData'
  | 'GetEnrollmentNextYearGradeSummaryReportData'
  | 'GetEnrollmentNextYearReportData'
  | 'GetSchoolEnrollmentByGradeData'
  | 'GetSchoolEnrollmentTrendData'
  | 'GetSchoolEnrollmentByParishAndGradeData'
  | 'GetNonReportCardCourseReportData'
  | 'GetStudentRetentionSummaryData'
  | 'GetStaffProfessionalDevelopmentReportData'

/** The legacy report actions that answer an Excel file. */
export type ReportFileAction =
  | 'ExportSchoolArchiveData'
  | 'ExportProspectContactData'
  | 'ExportNceaData'
  | 'ExportFeatureUsageData'
  | 'ExportStudentProfileData'
  | 'ExportNonReportCardCourseData'
  | 'ExportStudentContactData'

/** How a legacy data answer is read into tables, figures and charts. */
export type ReportMapper = 'tabular' | 'multiTable' | 'virtus' | 'attendance' | 'enrollmentTrend' | 'retention'

/**
 * The filters a report screen can show:
 * `school` a school or "All Schools" (`-1`); `singleSchool` one school; `schoolOrGroup` a school (`O{id}`) or a school group (`G{id}`);
 * `reportDate` one date; `dateRange` a start and an end date; `year` a school year; `gradeLevels` the diocese's grade levels;
 * `schoolGradeLevels` and `term` the grade levels and terms of the chosen school; `gradeRange` a minimum and maximum grade;
 * `transportationType`, `mealType`, `monthCount`, `profile` (section, group, disabled users) and `staff` the report's own choices.
 */
export type ReportFilterKind =
  | 'school'
  | 'singleSchool'
  | 'schoolOrGroup'
  | 'reportDate'
  | 'dateRange'
  | 'year'
  | 'gradeLevels'
  | 'schoolGradeLevels'
  | 'term'
  | 'gradeRange'
  | 'transportationType'
  | 'mealType'
  | 'monthCount'
  | 'profile'
  | 'staff'

/**
 * The values of a report's filters as the screen keeps them. `undefined` for `year`, `gradeLevels`, `schoolGradeLevels` and `termId`
 * means "not changed yet": the default of the loaded options is used (the selected year, every grade level, the newest term).
 * Dates are ISO text (`yyyy-MM-dd`).
 */
export interface ReportFilterValues {
  schoolId: string
  orgOrGroupId: string
  reportDate: string
  startDate: string
  endDate: string
  year: string | undefined
  gradeLevels: string[] | undefined
  schoolGradeLevels: string[] | undefined
  termId: string | undefined
  minGrade: string
  maxGrade: string
  transportationType: string
  mealType: string
  monthCount: string
  profileType: string
  studentType: string
  disabledType: string
  staffIds: string[]
}

/** The filter values with every default filled in (what the screen shows and validates). */
export interface EffectiveReportFilters extends Omit<ReportFilterValues, 'year' | 'gradeLevels' | 'schoolGradeLevels' | 'termId'> {
  year: string
  gradeLevels: string[]
  schoolGradeLevels: string[]
  termId: string
}

/** A filter field of the screen. */
export type ReportFilterField = keyof ReportFilterValues

/** The messages of the filter fields that refused a run. */
export type ReportFilterErrors = Partial<Record<ReportFilterField, string>>

/** The filter values as the legacy query reads them: lists joined with commas, plus the label of the chosen year. */
export interface ResolvedReportFilters {
  schoolId: string
  orgOrGroupId: string
  reportDate: string
  startDate: string
  endDate: string
  year: string
  yearLabel: string
  gradeLevels: string
  schoolGradeLevels: string
  termId: string
  minGrade: string
  maxGrade: string
  transportationType: string
  mealType: string
  monthCount: string
  profileType: string
  studentType: string
  disabledType: string
  staffIds: string
}

/** The query string of one legacy report call. */
export type ReportParams = Record<string, string>

/** One column of a report table: the key of the legacy row and the Title Case header. */
export interface ReportColumn {
  key: string
  header: string
}

/** A table row: a key built from its values (the legacy rows carry no id), its cells as text, and the filters of the report it opens. */
export interface ReportRow {
  key: string
  cells: Record<string, string>
  link?: Partial<ReportFilterValues>
}

/** A report a table row opens (School Enrollment Trend opens the school's Student Retention Summary). */
export interface ReportLink {
  report: SchoolReportKey
  label: string
}

/** How one table of a report is shown: its id, title, known columns (the real legacy aliases) and the columns it hides. */
export interface ReportTableSpec {
  id: string
  title?: string
  columns: ReportColumn[]
  hidden?: readonly string[]
  link?: ReportLink
}

/** One legacy data call of a report and how its answer is read. */
export interface ReportSource {
  action: ReportDataAction
  mapper: ReportMapper
  params: (filters: ResolvedReportFilters) => ReportParams
  tables: ReportTableSpec[]
}

/** The Excel download of a report. */
export interface ReportFileSource {
  action: ReportFileAction
  params: (filters: ResolvedReportFilters) => ReportParams
}

/** One general school report: its key, title, legacy catalogue paths, filters, data calls and file download. */
export interface SchoolReportDefinition {
  key: SchoolReportKey
  title: string
  /** The legacy catalogue paths (`URL` of `DioceseNew.Reports`) that open it, without the `/reports` prefix. */
  urls: readonly string[]
  filters: readonly ReportFilterKind[]
  /** The data shown on screen (empty for a file-only report). */
  sources: readonly ReportSource[]
  /** The Excel file of the report, when it has one. */
  file?: ReportFileSource
}

/** One figure above a report's tables. */
export interface ReportStat {
  id: string
  label: string
  value: string
}

/** One point of a report chart. */
export interface ReportChartPoint {
  name: string
  value: number
}

/** One chart of a report. */
export interface ReportChart {
  id: string
  title: string
  kind: 'bar' | 'area'
  data: ReportChartPoint[]
}

/** A table read from a legacy answer before its columns are named: the column keys the answer listed (when it lists them) and the rows. */
export interface MappedTable {
  columnKeys?: string[]
  rows: ReportRow[]
}

/** One legacy answer read into figures, charts and tables. */
export interface MappedSource {
  stats: ReportStat[]
  charts: ReportChart[]
  tables: MappedTable[]
}

/** A table of the report screen. */
export interface ReportTable {
  id: string
  title?: string
  columns: ReportColumn[]
  rows: ReportRow[]
  link?: ReportLink
}

/** What a report screen shows after a run. */
export interface ReportResult {
  stats: ReportStat[]
  charts: ReportChart[]
  tables: ReportTable[]
}

/** A select option of the pages. */
export interface ReportOption {
  value: string
  label: string
}

/** The filter lists shared by the reports (legacy `GetGenericReportPage`). */
export interface ReportFilterOptions {
  /** Schools with "All Schools" (`-1`) first. */
  schools: ReportOption[]
  /** Schools only (no "All Schools"). */
  singleSchools: ReportOption[]
  schoolsAndGroups: ReportOption[]
  gradeLevels: ReportOption[]
  years: ReportOption[]
  /** The preselected (newest) year. */
  defaultYear: string
}

/** The terms and grade levels of one school (legacy `GetSchoolFilterAjaxPage`). */
export interface SchoolFilterOptions {
  terms: ReportOption[]
  gradeLevels: ReportOption[]
}

/** The option lists a report screen may need; a list that is not loaded is empty. */
export interface ReportOptionLists extends ReportFilterOptions {
  terms: ReportOption[]
  schoolGradeLevels: ReportOption[]
  staff: ReportOption[]
}

/** Where a catalogue row leads. */
export type CatalogueTarget =
  | { kind: 'report'; report: SchoolReportKey }
  | { kind: 'schoolDays' }
  | { kind: 'adHoc'; id: number; typeId: number }

/** One catalogue row the portal can open. */
export interface CatalogueReport {
  key: string
  id: number
  name: string
  category: string
  type: string
  description: string
  target: CatalogueTarget
}

/** The catalogue page: its categories and the reports the portal offers. */
export interface ReportCatalogue {
  categories: ReportOption[]
  reports: CatalogueReport[]
}

/** The state the report screen is opened with: the report and, from a row of another report, the filters to run it with at once. */
export interface SchoolReportState {
  report: SchoolReportKey
  filters?: Partial<ReportFilterValues>
}

/** A file to save, decoded from a legacy Excel answer. */
export interface ReportFile {
  content: Blob
  fileName: string
}

/** One school of the School Days page. */
export interface SchoolDaysRow {
  id: number
  name: string
  phone: string
  instructionDays: number
  professionalDays: number
  statusId: string
  status: string
  reason: string
}

/** The School Days page: the schools and the approval statuses. */
export interface SchoolDaysPage {
  schools: SchoolDaysRow[]
  statuses: ReportOption[]
}

/** The School Days approval dialog's values. */
export interface SchoolDaysApprovalFormValues {
  statusId: string
  reason: string
}

/** The query of a legacy approval save (`POST UpdateSchoolDaysApprovalStatus?schoolId&statusId&reason`, no body). */
export interface SchoolDaysApprovalInput {
  schoolId: number
  statusId: number
  reason: string
}

/** A run: the filters as the legacy API reads them and its number (running again asks the API again). */
export interface ReportRun {
  filters: ResolvedReportFilters
  run: number
}

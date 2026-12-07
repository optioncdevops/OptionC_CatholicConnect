import { base64ToBytes } from '@app/utilities/fileDownload'
import { formatDate, isoDatePart, shiftIsoDate, todayIsoDate } from '@app/utilities/dateFormat'
import { flagToBoolean, toArray, toNumberOrUndefined, toPositiveInt, valueToText } from '@app/utilities/valueConvert'
import type {
  CatalogueReport,
  CatalogueTarget,
  EffectiveReportFilters,
  LegacyAttendanceReport,
  LegacyEnrollmentTrendReport,
  LegacyExcelFile,
  LegacyGenericReportPage,
  LegacyMultiTableReport,
  LegacyReportListPage,
  LegacyReportRow,
  LegacyRetentionSummary,
  LegacySchoolDaysPage,
  LegacySchoolFilterPage,
  LegacySelectJson,
  LegacySelectList,
  LegacySeries,
  LegacyStaffListPage,
  LegacyTabularReport,
  LegacyVirtusReport,
  LegacyXmlRow,
  MappedSource,
  MappedTable,
  OneOrMany,
  ReportCatalogue,
  ReportChart,
  ReportColumn,
  ReportFile,
  ReportFilterOptions,
  ReportFilterValues,
  ReportMapper,
  ReportOption,
  ReportOptionLists,
  ReportResult,
  ReportRow,
  ReportStat,
  ReportTable,
  ReportTableSpec,
  ResolvedReportFilters,
  SchoolDaysApprovalFormValues,
  SchoolDaysApprovalInput,
  SchoolDaysPage,
  SchoolDaysRow,
  SchoolFilterOptions,
  SchoolReportDefinition,
  SchoolReportState,
} from '../types/SchoolReport.types'
import { ALL_VALUE } from '../validators/SchoolReport.validator'
import { toReportHeader } from './reportHeader'
import { SCHOOL_REPORTS, findSchoolReport } from './schoolReportDefinitions'

//#region Paths and titles

/** The routes of the School Reports pages (rule F-22): the report and the ad hoc identity travel in `location.state`. */
export const SCHOOL_REPORT_PATHS = Object.freeze({
  list: '/school-reports',
  report: '/school-report',
  schoolDays: '/school-days',
  adHocList: '/ad-hoc-reports',
  addAdHoc: '/add-ad-hoc-report',
  editAdHoc: '/edit-ad-hoc-report',
} as const)

/** The title of the catalogue page (the menu entry, feature 58). */
export const SCHOOL_REPORTS_TITLE = 'School Reports'

/** The title of the School Days page. */
export const SCHOOL_DAYS_TITLE = 'School Days Report'

/** The legacy catalogue path of the School Days page (opened as its own page, not as a report screen). */
const SCHOOL_DAYS_URL = '/school-days'

//#endregion

//#region Shared readers

/** The options of a legacy `SelectOption` list; an option without a value is left out, one without a label shows its value. */
export const toOptions = (list: LegacySelectList | null | undefined): ReportOption[] =>
  toArray(list?.SelectOption)
    .filter((option) => (option.Value ?? '').trim() !== '')
    .map((option) => ({ value: (option.Value ?? '').trim(), label: (option.Display ?? '').trim() || (option.Value ?? '').trim() }))

/** The options of a legacy `SelectJson` list (`id`, `text`). */
const toJsonOptions = (list: OneOrMany<LegacySelectJson> | undefined): ReportOption[] =>
  toArray(list)
    .filter((option) => (option.id ?? '').trim() !== '')
    .map((option) => ({ value: (option.id ?? '').trim(), label: (option.text ?? '').trim() || (option.id ?? '').trim() }))

/**
 * Table rows from legacy records. The legacy rows carry no id, so the key is built from the row's own values plus a counter for exact
 * duplicates (deterministic, never the position alone). `cellsOf` may reshape a record's cells (format a date).
 */
const toRows = (records: readonly Record<string, unknown>[], cellsOf?: (cells: Record<string, string>) => Record<string, string>, linkOf?: (record: Record<string, unknown>) => ReportRow['link']): ReportRow[] => {
  const seen = new Map<string, number>()
  return records.map((record) => {
    const raw: Record<string, string> = {}
    for (const [key, value] of Object.entries(record)) raw[key] = valueToText(value)
    const cells = cellsOf ? cellsOf(raw) : raw
    const base = Object.values(cells).join('|')
    const count = (seen.get(base) ?? 0) + 1
    seen.set(base, count)
    return { key: `${base}|${String(count)}`, cells, link: linkOf?.(record) }
  })
}

/** The numbers of a legacy XML series (`<int>`, `<decimal>`); a value that is not a number counts as 0. */
const seriesNumbers = (series: LegacySeries | undefined): number[] => toArray(series?.int ?? series?.decimal ?? series?.string).map((value) => toNumberOrUndefined(value) ?? 0)

/** The labels of a legacy XML text series (`<string>`). */
const seriesLabels = (series: LegacySeries | undefined): string[] => toArray(series?.string).map((value) => valueToText(value))

/** A chart from the labels and the numbers of two legacy series (no chart when there is no label). */
const seriesChart = (id: string, title: string, kind: ReportChart['kind'], labels: readonly string[], values: readonly number[]): ReportChart[] =>
  labels.length === 0 ? [] : [{ id, title, kind, data: labels.map((name, index) => ({ name, value: values[index] ?? 0 })) }]

/** A figure: the legacy text, `0` when missing; with a percentage, `"12 (40%)"`. */
const stat = (id: string, label: string, value: string | undefined, percentage?: string): ReportStat => {
  const count = (value ?? '').trim() || '0'
  const rawPercent = (percentage ?? '').trim()
  const parsed = Number(rawPercent)
  const percent = rawPercent !== '' && Number.isFinite(parsed) ? parsed.toFixed(2) : rawPercent
  return { id, label, value: percent === '' ? count : `${count} (${percent}%)` }
}

//#endregion

//#region Catalogue

/** A legacy catalogue path as a key: lower case, without host, query, trailing slash or the `/reports` prefix of the old React routes. */
const normalizeReportUrl = (url: string | null | undefined): string =>
  (url ?? '')
    .trim()
    .toLowerCase()
    .replace(/^https?:\/\/[^/]+/, '')
    .split(/[?#]/)[0]
    ?.replace(/\/+$/, '')
    .replace(/^\/reports(?=\/)/, '') ?? ''

/** Where a catalogue row leads; undefined for a report the portal does not offer (no API, or left out by the owner). */
const catalogueTarget = (row: LegacyReportRow): CatalogueTarget | undefined => {
  if (flagToBoolean(row.IsAdHoc)) {
    const id = toPositiveInt(row.ID)
    const typeId = toPositiveInt(row.URL)
    return id !== undefined && typeId !== undefined ? { kind: 'adHoc', id, typeId } : undefined
  }
  const path = normalizeReportUrl(row.URL)
  if (path === SCHOOL_DAYS_URL) return { kind: 'schoolDays' }
  const report = SCHOOL_REPORTS.find((definition) => definition.urls.includes(path))
  return report ? { kind: 'report', report: report.key } : undefined
}

/**
 * The catalogue from the legacy answer: the categories (their legacy counts are left out: they are counted from another table than the
 * list) and the reports the portal can open, by name. A standard report the portal does not offer is shown nowhere (owner decision).
 */
export const toReportCatalogue = (data: LegacyReportListPage | null | undefined): ReportCatalogue => ({
  categories: toArray(data?.Categories?.SelectOption)
    .filter((category) => (category.Value ?? '').trim() !== '' && category.Value !== ALL_VALUE)
    .map((category) => ({ value: (category.Value ?? '').trim(), label: (category.DisplayCategory ?? category.Display ?? '').trim() })),
  reports: toArray(data?.Reports?.Report).flatMap((row): CatalogueReport[] => {
    const target = catalogueTarget(row)
    if (!target) return []
    const adHoc = target.kind === 'adHoc'
    return [{
      key: `${adHoc ? 'A' : 'S'}${row.ID ?? ''}`,
      id: toPositiveInt(row.ID) ?? 0,
      name: (row.Name ?? '').trim(),
      category: (row.Category ?? '').trim(),
      type: adHoc ? 'Ad Hoc' : 'Standard',
      description: (row.Description ?? '').trim(),
      target,
    }]
  }),
})

//#endregion

//#region Filters

/** The defaults of the report filters (the legacy pages' defaults). */
const FILTER_DEFAULTS = Object.freeze({ minGrade: '93', maxGrade: '100', mealType: '0', monthCount: '6', profileType: 'main', studentType: 'students', disabledType: 'no' } as const)

/** The shared filter lists from the legacy answer; the default year is the selected (newest) one. */
export const toReportFilterOptions = (data: LegacyGenericReportPage | null | undefined): ReportFilterOptions => {
  const schools = toOptions(data?.Schools)
  const yearOptions = toArray(data?.Years?.SelectOption)
  const years = toOptions(data?.Years)
  return {
    schools,
    singleSchools: schools.filter((school) => school.value !== ALL_VALUE),
    schoolsAndGroups: toOptions(data?.SchoolsAndGroups),
    gradeLevels: toOptions(data?.GradeLevels),
    years,
    defaultYear: (yearOptions.find((year) => flagToBoolean(year.IsSelected))?.Value ?? years[0]?.value ?? '').trim(),
  }
}

/** The terms (newest first) and grade levels of one school from the legacy answer. */
export const toSchoolFilterOptions = (data: LegacySchoolFilterPage | null | undefined): SchoolFilterOptions => ({
  terms: toJsonOptions(data?.Terms?.SelectJson),
  gradeLevels: toJsonOptions(data?.GradeLevels?.SelectJson),
})

/** The staff of one school with "All Staff Members" (`-1`) first, as the legacy page offered them. */
export const toStaffOptions = (data: LegacyStaffListPage | null | undefined): ReportOption[] => [{ value: ALL_VALUE, label: 'All Staff Members' }, ...toOptions(data?.Staff)]

/**
 * The staff picked after a change of the Staff Members list: "All Staff Members" and individual staff exclude each other. Picking All clears the
 * individuals; picking an individual while All is on drops All.
 */
export const toStaffSelection = (previous: readonly string[], next: readonly string[]): string[] => {
  if (!next.includes(ALL_VALUE)) return [...next]
  return previous.includes(ALL_VALUE) ? next.filter((value) => value !== ALL_VALUE) : [ALL_VALUE]
}

/** The starting filters of a report:"All Schools" where the report allows it, today's date, the last month for a range, the legacy defaults, then the preset. */
export const initialReportFilters = (definition: SchoolReportDefinition, preset?: Partial<ReportFilterValues>): ReportFilterValues => {
  const today = todayIsoDate()
  return {
    schoolId: definition.filters.includes('school') ? ALL_VALUE : '',
    orgOrGroupId: '',
    reportDate: today,
    startDate: shiftIsoDate(today, -1),
    endDate: today,
    year: undefined,
    gradeLevels: undefined,
    schoolGradeLevels: undefined,
    termId: undefined,
    minGrade: FILTER_DEFAULTS.minGrade,
    maxGrade: FILTER_DEFAULTS.maxGrade,
    transportationType: ALL_VALUE,
    mealType: FILTER_DEFAULTS.mealType,
    monthCount: FILTER_DEFAULTS.monthCount,
    profileType: FILTER_DEFAULTS.profileType,
    studentType: FILTER_DEFAULTS.studentType,
    disabledType: FILTER_DEFAULTS.disabledType,
    staffIds: [ALL_VALUE],
    ...preset,
  }
}

/** The values after a school change: the school's own lists (terms, grades, staff) go back to their defaults. */
export const withSchool = (values: ReportFilterValues, schoolId: string): ReportFilterValues => ({ ...values, schoolId, schoolGradeLevels: undefined, termId: undefined, staffIds: [ALL_VALUE] })

/** The picked staff that the loaded list of the school still has, or "All Staff Members" when none is left (a school change); the pick as it is while the list loads. */
const availableStaff = (picked: readonly string[], staff: readonly ReportOption[]): string[] => {
  if (staff.length === 0) return [...picked]
  const kept = picked.filter((id) => staff.some((option) => option.value === id))
  return kept.length > 0 ? kept : [ALL_VALUE]
}

/** The filters with the defaults of the loaded lists filled in: the selected year, every grade level, the newest term, the staff of the school. */
export const effectiveReportFilters = (values: ReportFilterValues, lists: ReportOptionLists): EffectiveReportFilters => ({
  ...values,
  year: values.year ?? lists.defaultYear,
  gradeLevels: values.gradeLevels ?? lists.gradeLevels.map((option) => option.value),
  schoolGradeLevels: values.schoolGradeLevels ?? lists.schoolGradeLevels.map((option) => option.value),
  termId: values.termId ?? lists.terms[0]?.value ?? '',
  staffIds: availableStaff(values.staffIds, lists.staff),
})

/** The filters as the legacy queries read them: lists joined with commas, "All Staff Members" as `-1`, and the label of the year. */
export const resolveReportFilters = (values: EffectiveReportFilters, years: readonly ReportOption[]): ResolvedReportFilters => ({
  schoolId: values.schoolId,
  orgOrGroupId: values.orgOrGroupId,
  reportDate: values.reportDate,
  startDate: values.startDate,
  endDate: values.endDate,
  year: values.year,
  yearLabel: years.find((year) => year.value === values.year)?.label ?? values.year,
  gradeLevels: values.gradeLevels.join(','),
  schoolGradeLevels: values.schoolGradeLevels.join(','),
  termId: values.termId,
  minGrade: values.minGrade.trim(),
  maxGrade: values.maxGrade.trim(),
  transportationType: values.transportationType,
  mealType: values.mealType,
  monthCount: values.monthCount.trim(),
  profileType: values.profileType,
  studentType: values.studentType,
  disabledType: values.disabledType,
  staffIds: values.staffIds.includes(ALL_VALUE) ? ALL_VALUE : values.staffIds.join(','),
})

/** The option lists of a report screen from the loaded answers (an unloaded list is empty). */
export const toReportOptionLists = (options: ReportFilterOptions | undefined, school: SchoolFilterOptions | undefined, staff: ReportOption[] | undefined): ReportOptionLists => ({
  schools: options?.schools ?? [],
  singleSchools: options?.singleSchools ?? [],
  schoolsAndGroups: options?.schoolsAndGroups ?? [],
  gradeLevels: options?.gradeLevels ?? [],
  years: options?.years ?? [],
  defaultYear: options?.defaultYear ?? '',
  terms: school?.terms ?? [],
  schoolGradeLevels: school?.gradeLevels ?? [],
  staff: staff ?? [],
})

/**
 * The filters of a run that starts with the screen: a report without filters (it runs on opening, as the legacy page did) or a report
 * opened from a row of another report with its filters (School Enrollment Trend opens the Student Retention Summary of a school and year).
 */
export const autoRunFilters = (definition: SchoolReportDefinition, values: ReportFilterValues, preset: Partial<ReportFilterValues> | undefined): ResolvedReportFilters | undefined =>
  definition.sources.length > 0 && (definition.filters.length === 0 || preset !== undefined)
    ? resolveReportFilters(effectiveReportFilters(values, toReportOptionLists(undefined, undefined, undefined)), [])
    : undefined

/** Whether the report needs the terms and grade levels of its school. */
export const needsSchoolFilters = (definition: SchoolReportDefinition): boolean => definition.filters.includes('term') || definition.filters.includes('schoolGradeLevels')

/** The report screen's state from `location.state` (`{ report, filters? }`); undefined when the report is missing or not offered. */
export const schoolReportStateFrom = (state: unknown): SchoolReportState | undefined => {
  if (typeof state !== 'object' || state === null || !('report' in state)) return undefined
  const definition = findSchoolReport(typeof state.report === 'string' ? state.report : undefined)
  if (!definition) return undefined
  const filters = 'filters' in state && typeof state.filters === 'object' && state.filters !== null ? state.filters : undefined
  const schoolId = filters && 'schoolId' in filters && typeof filters.schoolId === 'string' ? filters.schoolId : undefined
  const year = filters && 'year' in filters && typeof filters.year === 'string' ? filters.year : undefined
  return { report: definition.key, filters: schoolId !== undefined || year !== undefined ? { schoolId, year } : undefined }
}

//#endregion

//#region Results

/** A legacy tabular answer read into one table (the column keys it lists, in order). */
const tabularTable = (data: LegacyTabularReport | null | undefined): MappedTable => ({
  columnKeys: toArray(data?.columns).map((column) => valueToText(column)),
  rows: toRows(toArray(data?.rows)),
})

/** Rows of a legacy XML table (one row is an object, two or more an array). */
const xmlRecords = (rows: OneOrMany<LegacyXmlRow> | undefined): LegacyXmlRow[] => toArray(rows)

const mapTabular = (data: unknown): MappedSource => ({ stats: [], charts: [], tables: [tabularTable(data as LegacyTabularReport | null)] })

const mapMultiTable = (data: unknown): MappedSource => ({ stats: [], charts: [], tables: toArray((data as LegacyMultiTableReport | null)?.tables).map(tabularTable) })

const mapVirtus = (data: unknown): MappedSource => {
  const page = (data ?? {}) as LegacyVirtusReport
  return {
    stats: [
      stat('statTotalSchools', 'Total Schools', page.TotalSchools),
      stat('statTotalPeople', 'Total People', page.TotalPeople),
      stat('statVirtusCertified', 'Virtus Certified', page.TotalVirtusCertified, page.VirtusCertifiedPercentage),
      stat('statVirtusCocSigned', 'Virtus COC Signed', page.TotalVirtusCodeOfConduct, page.VirtusCodeOfConductPercentage),
      stat('statFingerprinted', 'Finger Printed', page.TotalFingerPrinted, page.FingerPrintedPercentage),
      stat('statStateChecked', 'State Checked', page.TotalStateCheck, page.StateCheckPercentage),
      stat('statAbusePrevention', 'Abuse Prevention Certified', page.TotalAPCertified, page.APCertifiedPercentage),
    ],
    charts: [],
    tables: [
      { rows: toRows(xmlRecords(page.DetailTableData?.VirtusReportDetailTableData)) },
      { rows: toRows(xmlRecords(page.OrganizationTableData?.VirtusReportOrganizationTableData)) },
    ],
  }
}

const mapAttendance = (data: unknown): MappedSource => {
  const page = (data ?? {}) as LegacyAttendanceReport
  const labels = seriesLabels(page.XAxis)
  const schools = stat('statTotalSchools', 'Total Schools', page.SchoolStat)
  return {
    stats: [
      // A single school makes the count of schools meaningless, so the tile is shown only for several.
      ...(Number(schools.value) > 1 ? [schools] : []),
      stat('statTotalAttendance', 'Total Attendance', page.AttendanceStat),
      stat('statAbsences', 'Absences', page.AbsentStat, page.AbsentPercentage),
      stat('statTardy', 'Tardy', page.TardyStat, page.TardyPercentage),
    ],
    charts: [
      ...seriesChart('chartAttendance', 'Attendance', 'bar', labels, seriesNumbers(page.Attendance)),
      ...seriesChart('chartAbsent', 'Absent', 'bar', labels, seriesNumbers(page.Absent)),
      ...seriesChart('chartTardy', 'Tardy', 'bar', labels, seriesNumbers(page.Tardy)),
    ],
    tables: [{ rows: toRows(xmlRecords(page.TableData?.AttendanceReportTableData)) }],
  }
}

const mapEnrollmentTrend = (data: unknown): MappedSource => {
  const page = (data ?? {}) as LegacyEnrollmentTrendReport
  const labels = seriesLabels(page.XAxis)
  const change = (page.EnrollmentChangeStat ?? '').trim()
  return {
    stats: [
      stat('statTotalSchools', 'Total Schools', page.TotalSchoolsStat),
      stat('statAverageEnrollment', 'Average Enrollment', page.AverageEnrollmentStat),
      stat('statHighestEnrollment', 'Highest Enrollment', page.HighestEnrollmentStat),
      { id: 'statEnrollmentChange', label: 'Total Enrollment Change', value: change === '' ? '0%' : `${change}%` },
    ],
    charts: [
      ...seriesChart('chartStudents', 'Students', 'area', labels, seriesNumbers(page.Enrollment)),
      ...seriesChart('chartSchoolCount', 'Number Of Schools', 'bar', labels, seriesNumbers(page.SchoolCount)),
      ...seriesChart('chartAverageEnrollment', 'Average Enrollment', 'area', labels, seriesNumbers(page.AverageEnrollment)),
    ],
    tables: [{
      rows: toRows(xmlRecords(page.TableData?.EnrollmentTrendReportTableData), undefined, (record) => {
        const schoolId = valueToText(record.ID)
        const year = valueToText(record.Year)
        return toPositiveInt(schoolId) !== undefined && toPositiveInt(year) !== undefined ? { schoolId, year } : undefined
      }),
    }],
  }
}

/** The bar chart of a legacy top-8 list (`Display` the location or comment, `Value` the count). */
const topListChart = (id: string, title: string, list: LegacySelectList | undefined): ReportChart[] => {
  const items = toArray(list?.SelectOption)
  return seriesChart(id, title, 'bar', items.map((item) => (item.Display ?? '').trim()), items.map((item) => toNumberOrUndefined(item.Value) ?? 0))
}

/** The date columns of the retention students (legacy date-times shown as dates). */
const RETENTION_DATE_COLUMNS = ['FirstAttendanceDate', 'WithdrawalDate'] as const

const mapRetention = (data: unknown): MappedSource => {
  const page = (data ?? {}) as LegacyRetentionSummary
  return {
    stats: [
      { id: 'statSchool', label: 'School', value: (page.School ?? '').trim() || '-' },
      { id: 'statTargetSchoolYear', label: 'Target School Year', value: (page.TargetSchoolYear ?? '').trim() || '-' },
      stat('statEnrolledThisYear', 'Enrolled This Year', page.EnrolledThisYear),
      stat('statRemained', 'Remained', page.Remained),
      stat('statWithdrawn', 'Withdrawn', page.Withdrawn),
      stat('statPartialYear', 'Partial Year', page.PartialYear),
      stat('statNew', 'New Students', page.New),
      stat('statStarted', 'Started', page.Started),
      stat('statGraduated', 'Graduated', page.Graduated),
      stat('statAverageYears', 'Average Years', page.AverageYears),
    ],
    charts: [
      ...topListChart('chartWithdrawalTransfers', 'Top Withdrawal Transfers', page.WithdrawalLocations),
      ...topListChart('chartNewStudentTransfers', 'Top New Student Transfers', page.NewLocations),
      ...topListChart('chartWithdrawalReasons', 'Top Withdrawal Reasons', page.WithdrawalComments),
    ],
    tables: [{
      rows: toRows(xmlRecords(page.Students?.StudentEnrollment), (cells) => {
        const shown = { ...cells }
        for (const column of RETENTION_DATE_COLUMNS) if (isoDatePart(shown[column]) !== '') shown[column] = formatDate(shown[column])
        return shown
      }),
    }],
  }
}

/** The reader of each kind of legacy answer. */
const MAPPERS: Record<ReportMapper, (data: unknown) => MappedSource> = {
  tabular: mapTabular,
  multiTable: mapMultiTable,
  virtus: mapVirtus,
  attendance: mapAttendance,
  enrollmentTrend: mapEnrollmentTrend,
  retention: mapRetention,
}

/** The columns of a table: those the answer lists (or the known ones when it lists none), without the hidden ones, named by the known headers. */
const resolveColumns = (spec: ReportTableSpec, columnKeys: readonly string[] | undefined): ReportColumn[] => {
  const keys = columnKeys && columnKeys.length > 0 ? columnKeys : spec.columns.map((column) => column.key)
  return keys
    .filter((key) => !(spec.hidden ?? []).includes(key))
    .map((key) => ({ key, header: spec.columns.find((column) => column.key === key)?.header ?? toReportHeader(key) }))
}

/** The tables of a report before its first answer: the known columns, no row. */
export const emptyReportTables = (definition: SchoolReportDefinition): ReportTable[] =>
  definition.sources.flatMap((source) => source.tables.map((spec) => ({ id: spec.id, title: spec.title, link: spec.link, columns: resolveColumns(spec, undefined), rows: [] })))

/** What a report screen shows, from the answers of the report's data calls (in the order of its sources). */
export const toReportResult = (definition: SchoolReportDefinition, answers: readonly unknown[]): ReportResult => {
  const result: ReportResult = { stats: [], charts: [], tables: [] }
  definition.sources.forEach((source, index) => {
    const mapped = MAPPERS[source.mapper](answers[index] ?? null)
    result.stats.push(...mapped.stats)
    result.charts.push(...mapped.charts)
    source.tables.forEach((spec, tableIndex) => {
      const mappedTable = mapped.tables[tableIndex] ?? { rows: [] }
      result.tables.push({ id: spec.id, title: spec.title, link: spec.link, columns: resolveColumns(spec, mappedTable.columnKeys), rows: mappedTable.rows })
    })
  })
  return result
}

//#endregion

//#region Files

/** The media type of a legacy Excel export, used when the answer names none. */
const EXCEL_MIME_TYPE = 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet'

/** The file of a legacy Excel answer (`{ fileName, contentBase64, mimeType }`); undefined when the answer holds no file. */
export const toReportFile = (data: LegacyExcelFile | null | undefined, fallbackName: string): ReportFile | undefined => {
  const base64 = (data?.contentBase64 ?? '').trim()
  const bytes = base64ToBytes(base64)
  if (!bytes) return undefined
  return { content: new Blob([bytes], { type: (data?.mimeType ?? '').trim() || EXCEL_MIME_TYPE }), fileName: (data?.fileName ?? '').trim() || fallbackName }
}

//#endregion

//#region School days

/** The School Days page from the legacy answer: one row per school of its current year, and the approval statuses. */
export const toSchoolDaysPage = (data: LegacySchoolDaysPage | null | undefined): SchoolDaysPage => {
  const statuses = toOptions(data?.ApprovalStatuses)
  const schools = toArray(data?.Schools?.SchoolDaysReportOrganization).map((school): SchoolDaysRow => {
    const statusId = (school.ApprovalStatusID ?? '').trim()
    return {
      id: toPositiveInt(school.ID) ?? 0,
      name: (school.Name ?? '').trim(),
      phone: (school.Phone ?? '').trim(),
      instructionDays: toNumberOrUndefined(school.InstructionDays) ?? 0,
      professionalDays: toNumberOrUndefined(school.ProfessionalDays) ?? 0,
      statusId,
      status: statuses.find((status) => status.value === statusId)?.label ?? statusId,
      reason: (school.ApprovalReason ?? '').trim(),
    }
  })
  return { schools, statuses }
}

/** The approval dialog's values for a school (its current status and reason). */
export const toSchoolDaysApprovalValues = (row: SchoolDaysRow): SchoolDaysApprovalFormValues => ({ statusId: row.statusId, reason: row.reason })

/** The query of the legacy approval save. */
export const toSchoolDaysApprovalInput = (schoolId: number, values: SchoolDaysApprovalFormValues): SchoolDaysApprovalInput => ({
  schoolId,
  statusId: toPositiveInt(values.statusId) ?? 0,
  reason: values.reason.trim(),
})

//#endregion

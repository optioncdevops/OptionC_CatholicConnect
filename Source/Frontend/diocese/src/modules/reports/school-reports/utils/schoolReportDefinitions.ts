import { toReportHeader } from './reportHeader'
import type { ReportColumn,ReportParams, ReportSource, ReportTableSpec, ResolvedReportFilters, SchoolReportDefinition, SchoolReportKey } from '../types/SchoolReport.types'

/**
 * The general school reports of the portal, one row per report: its key, title, legacy catalogue paths, filters, the legacy calls that
 * fill its tables and the Excel file it downloads (Inventory H, "Report families" and "Screens"). The owner kept only the general
 * reports: the NYS exports (Regents, Student Lite, Entry/Exit), Terra Nova, Healthy High Five and the Religious Ed enrolment are left
 * out, and so are the catalogue entries with no API (Philadelphia, Pennsylvania, Brooklyn, ID verification, prospect export, nutrition)
 * and the legacy ASPX screens with no API (NCEA Summary, the School Days calendar). The legacy API cannot page: every table is whole and
 * pages in the browser. The columns are the real legacy aliases; a table shows the columns the answer lists, named by these headers.
 */

/** A column whose header is its legacy alias, or a column with its own Title Case header. */
const col = (key: string, header: string = toReportHeader(key)): ReportColumn => ({ key, header })

/** One table spec. */
const table = (id: string, columns: ReportColumn[], extra: Omit<ReportTableSpec, 'id' | 'columns'> = {}): ReportTableSpec => ({ id, columns, ...extra })

/** A tabular source of one table. */
const tabular = (action: ReportSource['action'], params: ReportSource['params'], spec: ReportTableSpec): ReportSource => ({ action, mapper: 'tabular', params, tables: [spec] })

const schoolOnly = (filters: ResolvedReportFilters): ReportParams => ({ schoolId: filters.schoolId })
const schoolAndDate = (filters: ResolvedReportFilters): ReportParams => ({ schoolId: filters.schoolId, targetDate: filters.reportDate })
const noParams = (): ReportParams => ({})

/** The home address columns of the next-year student detail. */
const ADDRESS_COLUMNS = [col('Street'), col('City'), col('State'), col('Zip')]

export const SCHOOL_REPORTS: readonly SchoolReportDefinition[] = Object.freeze([
  {
    key: 'professional-staff',
    title: 'Professional Staff Report',
    urls: ['/professional-staff'],
    filters: ['school'],
    sources: [tabular('GetProfessionalStaffReportData', schoolOnly, table('professionalStaff', [col('First Name'), col('Last Name'), col('Email'), col('School'), col('School ID'), col('Full Time'), col('Religious Status')]))],
  },
  {
    key: 'safeguarding-virtus',
    title: 'Safeguarding / Virtus / Abuse Prevention Report',
    urls: ['/safeguarding-virtus-abuse'],
    filters: ['school'],
    sources: [{
      action: 'GetSafeguardingVirtusReportData',
      mapper: 'virtus',
      params: schoolOnly,
      tables: [
        table('abusePrevention', [
          col('OrganizationName', 'School'), col('FullName', 'Staff Member'), col('VirtusCertified', 'SV Cert'), col('VirtusCodeConductSigned', 'SV COC'),
          col('VirtusBackgroundCheckDate', 'SV BG Check'), col('VirtusTraining', 'SV Training'), col('AbusePreventionCertification', 'AP Cert'),
          col('ChildAbuseCertificationDate', 'Child Abuse Cert Date'), col('Fingerprinting', 'Finger Printed'), col('StateBackgroundCheckDate', 'State BG Date'),
        ], { title: 'Abuse Prevention Report' }),
        table('abusePreventionSchools', [
          col('OrganizationName', 'School'), col('TotalPeople', 'Staff Count'), col('VirtusCertified', 'SV Cert'), col('VirtusCertifiedPercentage', 'SV Cert %'),
          col('VirtusCodeOfConductSigned', 'SV COC'), col('VirtusCodeOfConductPercentage', 'SV COC %'), col('FingerPrinted', 'FP'), col('FingerPrintedPercentage', 'FP %'),
          col('StateCheck', 'State BG'), col('StateCheckPercentage', 'State BG %'), col('APCertified', 'AP Cert'), col('APCertifiedPercentage', 'AP Cert %'),
        ], { title: 'Abuse Prevention School Report' }),
      ],
    }],
  },
  {
    key: 'school-classes-teachers',
    title: 'School Classes List With Teachers',
    urls: ['/school-classes-teachers'],
    filters: ['school'],
    sources: [tabular('GetSchoolClassesAndTeachersData', schoolOnly, table('classesTeachers', [
      col('OrganizationID', 'School ID'), col('School'), col('Term'), col('Class ID'), col('Class'), col('Class Grade Level'), col('Teacher OptionC ID'),
      col('Teacher First Name'), col('Teacher Last Name'), col('Email Address'),
    ]))],
  },
  {
    key: 'school-archive',
    title: 'School Archive Report',
    urls: ['/school-archive-report'],
    filters: ['singleSchool'],
    sources: [],
    file: { action: 'ExportSchoolArchiveData', params: schoolOnly },
  },
  {
    key: 'prospect-contact-export',
    title: 'Prospect Contact Export Report',
    urls: ['/prospect-contact-export'],
    filters: ['school'],
    sources: [],
    file: { action: 'ExportProspectContactData', params: schoolOnly },
  },
  {
    key: 'school-attendance',
    title: 'School Attendance Report',
    urls: ['/school-attendance-report'],
    filters: ['school', 'dateRange'],
    sources: [{
      action: 'GetSchoolAttendanceReportData',
      mapper: 'attendance',
      params: (filters) => ({ schoolId: filters.schoolId, startDate: filters.startDate, endDate: filters.endDate }),
      tables: [table('attendance', [col('ID'), col('Name'), col('Attendance'), col('Absent', 'Absences'), col('AbsentPercentage', 'Absence %'), col('Tardy'), col('TardyPercentage', 'Tardy %')])],
    }],
  },
  {
    key: 'enrollment-grade-gender',
    title: 'Enrollment By Grade And Gender Report',
    urls: ['/enrollment-grade-gender'],
    filters: ['reportDate'],
    sources: [{
      action: 'GetEnrollmentByGradeGenderData',
      mapper: 'multiTable',
      params: (filters) => ({ targetDate: filters.reportDate }),
      // The columns are `School`, then "{Grade} - M" and "{Grade} - F" for each grade in use; the second table is the "Total" row.
      tables: [table('enrollmentGradeGender', [col('School')], { title: 'Enrollment' }), table('enrollmentGradeGenderTotal', [col('Label')], { title: 'Total' })],
    }],
  },
  {
    key: 'top-5-zip-codes',
    title: 'Top 5 Zip Codes',
    urls: ['/top-5-zips'],
    filters: [],
    sources: [tabular('GetTop5ZipCodesReportData', noParams, table('topZipCodes', [
      col('ID'), col('Name'), col('Zip1', 'Zip 1'), col('Zip 1 Count'), col('Zip2', 'Zip 2'), col('Zip 2 Count'), col('Zip3', 'Zip 3'), col('Zip 3 Count'),
      col('Zip4', 'Zip 4'), col('Zip 4 Count'), col('Zip5', 'Zip 5'), col('Zip 5 Count'),
    ]))],
  },
  {
    key: 'prospect-counts',
    title: 'Prospect Count Report',
    urls: ['/school-prospect-counts'],
    filters: [],
    sources: [tabular('GetSchoolProspectCountsReportData', noParams, table('prospectCounts', [col('ID'), col('School'), col('Prospect Count')]))],
  },
  {
    key: 'bus-information',
    title: 'Bus Information Report',
    urls: ['/bus-information'],
    filters: ['singleSchool', 'transportationType', 'schoolGradeLevels'],
    sources: [tabular('GetBusInformationReportData', (filters) => ({ schoolId: filters.schoolId, transportationType: filters.transportationType, gradeLevelList: filters.schoolGradeLevels }), table('busInformation', [
      col('FullName', 'Student'), col('Street'), col('City'), col('State'), col('Zip'), col('Phone'), col('BusUsed', 'Bus Used'), col('AssignedBusDistrict', 'Bus District'),
      col('TransportMode', 'Transport Mode'), col('SchoolDistrict', 'School District'), col('DOB', 'Date Of Birth'), col('GradeLevel', 'Grade Level'),
    ]))],
  },
  {
    key: 'c-star-grades',
    title: 'C* Grade Report',
    urls: ['/c-star-grades'],
    filters: ['singleSchool', 'gradeRange', 'term', 'schoolGradeLevels'],
    sources: [tabular('GetCStarGradesReportData', (filters) => ({
      schoolId: filters.schoolId, termId: filters.termId, gradeLevelList: filters.schoolGradeLevels, minGrade: filters.minGrade, maxGrade: filters.maxGrade,
    }), table('cStarGrades', [col('Grade', 'C* Grade'), col('ClassName', 'Class'), col('FullName', 'Student'), col('GradeLevel', 'Grade Level'), col('Phone'), col('Homeroom')]))],
  },
  {
    key: 'ncea-export',
    title: 'NCEA Export Report',
    urls: ['/ncea-data-export'],
    filters: ['year', 'gradeLevels'],
    sources: [],
    file: { action: 'ExportNceaData', params: (filters) => ({ schoolYear: filters.year, gradeLevels: filters.gradeLevels, yearName: filters.yearLabel }) },
  },
  {
    key: 'feature-usage-export',
    title: 'Feature Usage Export Report',
    urls: ['/feature-usage-export'],
    filters: ['monthCount'],
    sources: [],
    file: { action: 'ExportFeatureUsageData', params: (filters) => ({ monthCount: filters.monthCount }) },
  },
  {
    key: 'free-reduced-meal',
    title: 'Free/Reduced Meal Report',
    urls: ['/free-reduced-meal'],
    filters: ['singleSchool', 'mealType', 'schoolGradeLevels'],
    sources: [tabular('GetFreeOrReducedMealsReportData', (filters) => ({ schoolId: filters.schoolId, mealType: filters.mealType, gradeLevelList: filters.schoolGradeLevels }), table('freeReducedMeal', [
      col('ID'), col('FullName', 'Student'), col('GradeLevel', 'Grade Level'), col('Street'), col('City'), col('State'), col('Zip'), col('Breakfast'), col('Lunch'),
    ]))],
  },
  {
    key: 'missing-attendance',
    title: 'Missing Attendance Report',
    urls: ['/missing-attendance'],
    filters: ['singleSchool'],
    sources: [tabular('GetMissingAttendanceReportData', schoolOnly, table('missingAttendance', [
      col('OrganizationID', 'School ID'), col('OrganizationName', 'School Name'), col('ClassName', 'Class Name'), col('ClassDate', 'Class Date'), col('Term'), col('Teacher'), col('DeaneryName', 'Deanery'),
    ]))],
  },
  {
    key: 'student-profile-export',
    title: 'User Profile Export Report',
    urls: ['/student-profile-export', '/reportmanager/studentstatistics/studentprofileexport'],
    filters: ['singleSchool', 'profile'],
    sources: [],
    file: { action: 'ExportStudentProfileData', params: (filters) => ({ schoolId: filters.schoolId, profileType: filters.profileType, studentType: filters.studentType, disabledType: filters.disabledType }) },
  },
  {
    key: 'school-registration-next-year',
    title: 'School Registrations For Next Year',
    urls: ['/school-registration-next-year', '/enrollment-next-year', '/reportmanager/schoolinfo/schoolregistrationfornextyear'],
    filters: ['schoolOrGroup'],
    sources: [
      tabular('GetEnrollmentNextYearGradeSummaryReportData', (filters) => ({ orgOrGroupId: filters.orgOrGroupId }), table('gradeSummary', [
        col('Sort'), col('Next Year Grade'), col('Capacity'), col('Currently Enrolled'), col('Registered for Next Year', 'Registered For Next Year'), col('New'),
      ], { title: 'Grade Summary', hidden: ['Sort'] })),
      tabular('GetEnrollmentNextYearReportData', (filters) => ({ orgOrGroupId: filters.orgOrGroupId }), table('studentDetail', [
        col('School County'), col('School ID'), col('School'), col('Student ID'), col('Student First Name'), col('Student Last Name'), col('Mother Name'), col('Father Name'),
        ...ADDRESS_COLUMNS, col('Family Home Phone'), col('Family Home Email'), col('Religion'), col('Parish'), col('Next Year Grade Level'), col('New Student'), col('Retained'),
        col('Prospect'), col('Date of Birth', 'Date Of Birth'), col('Registration Date'),
      ], { title: 'Student Detail' })),
    ],
  },
  {
    key: 'school-enrollment-by-grade',
    title: 'School Enrollment By Grade',
    urls: ['/enrollment-by-grade'],
    filters: ['school', 'reportDate'],
    // One column per grade between `School` and `Total` (a pivot of the grade names in use).
    sources: [tabular('GetSchoolEnrollmentByGradeData', schoolAndDate, table('enrollmentByGrade', [col('ID'), col('School'), col('Total')]))],
  },
  {
    key: 'school-enrollment-trend',
    title: 'School Enrollment Trend Report',
    urls: ['/school-enrollment-trend'],
    filters: ['school', 'reportDate'],
    sources: [{
      action: 'GetSchoolEnrollmentTrendData',
      mapper: 'enrollmentTrend',
      params: schoolAndDate,
      tables: [table('enrollmentTrend', [col('ID'), col('Name'), col('Year'), col('Enrollment'), col('Change', '% Change')], { link: { report: 'student-retention-summary', label: 'View Retention Detail' } })],
    }],
  },
  {
    key: 'parish-enrollment-by-grade',
    title: 'School Enrollment By Parish And Grade Report',
    urls: ['/parish-enrollment-by-grade'],
    filters: ['school', 'reportDate'],
    // One column per grade between `City` and `Total`; a parish that is not set shows as "(not entered)".
    sources: [tabular('GetSchoolEnrollmentByParishAndGradeData', schoolAndDate, table('parishEnrollmentByGrade', [col('Parish'), col('City'), col('Total')]))],
  },
  {
    key: 'non-report-card-courses',
    title: 'Non Report Card Courses Report',
    urls: ['/non-report-card-courses-export'],
    filters: ['school', 'year'],
    sources: [tabular('GetNonReportCardCourseReportData', (filters) => ({ schoolId: filters.schoolId, year: filters.year }), table('nonReportCardCourses', [
      col('School'), col('Course'), col('Teacher Name'), col('Starting Term'), col('Student Count'),
    ]))],
    file: { action: 'ExportNonReportCardCourseData', params: (filters) => ({ schoolId: filters.schoolId, year: filters.year }) },
  },
  {
    key: 'student-retention-summary',
    title: 'Student Retention Summary Report',
    urls: ['/retention-summary'],
    filters: ['singleSchool', 'year'],
    sources: [{
      action: 'GetStudentRetentionSummaryData',
      mapper: 'retention',
      params: (filters) => ({ schoolId: filters.schoolId, targetYearStart: filters.year }),
      tables: [table('retentionStudents', [
        col('FirstName', 'First Name'), col('LastName', 'Last Name'), col('GradeLevel', 'Grade Level'), col('EnrollmentStatus', 'Enrollment Status'),
        col('FirstAttendanceDate', 'New Student Start Date'), col('TransferFrom', 'Transferred From'), col('WithdrawalDate', 'Withdrawal Date'),
        col('WithdrawalTo', 'Transferred To'), col('WithdrawalComment', 'Withdrawal Reason'),
      ])],
    }],
  },
  {
    key: 'student-contact-export',
    title: 'Student Contact Export Report',
    urls: ['/student-contact-export'],
    filters: ['school', 'gradeLevels'],
    sources: [],
    file: { action: 'ExportStudentContactData', params: (filters) => ({ schoolId: filters.schoolId, gradeLevelList: filters.gradeLevels }) },
  },
  {
    key: 'staff-professional-development',
    title: 'Staff Professional Development Report',
    urls: ['/staff-professional-development', '/reportmanager/staffinfo/staffprofessionaldevelopment'],
    filters: ['singleSchool', 'year', 'staff'],
    // The legacy page opened an ASPX screen and never called this endpoint; its columns (the second result set of
    // `Diocese.report_getStaffPDReportData`) are not documented, so the table shows the columns the answer lists.
    sources: [tabular('GetStaffProfessionalDevelopmentReportData', (filters) => ({ schoolId: filters.schoolId, startDate: filters.year, staffIds: filters.staffIds }), table('staffProfessionalDevelopment', []))],
  },
] satisfies SchoolReportDefinition[])

/** The definition of a report key; undefined for a key the portal does not offer. */
export const findSchoolReport = (key: SchoolReportKey | string | undefined): SchoolReportDefinition | undefined => SCHOOL_REPORTS.find((report) => report.key === key)

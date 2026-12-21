/**
 * Types of the Catholic Schools pages. The data comes from the legacy OptionC Diocese API through the Diocese API's forwarder
 * (`/diocese/api/v1/Legacy/...`). Inside `resultData` the legacy API sends the XML of its procedures turned into JSON
 * (Doc/Migration/OptionCDioceseApi/Inventory/C_catholic_schools.md): PascalCase names, every value as text, a missing value left out,
 * a one-item list as the item itself. The `Legacy*` types describe that answer; the other types are what the pages show (built in
 * `utils/catholicSchoolUtils.ts`).
 */

/** A legacy address (`Street` is `null` when the address is empty). */
export interface LegacyAddress {
  Street?: string | null
  City?: string
  State?: string
  Zip?: string
}

/** One legacy school row (`Schools.Organization` of GetList, `School` of GetDetails). */
export interface LegacySchool {
  ID: string
  Name?: string
  Phone?: string | null
  Fax?: string | null
  Principal?: string | null
  Enrollment?: string
  SharesDataWithDiocese?: string
  IsOptionCCustomer?: string
  LowGrade?: string
  HighGrade?: string
  AllowDioceseLogin?: string
  Address?: LegacyAddress | null
}

/** The legacy `CatholicSchool/GetList` answer (`[]` when the procedure returns nothing). */
export interface LegacySchoolListPage {
  TotalSchools?: string
  TotalSharingWithDiocese?: string
  TotalOptionCCustomer?: string
  TotalStudents?: string
  Schools?: { Organization?: LegacySchool | LegacySchool[] }
}

/** One grade of a school's current enrolment. */
export interface LegacyGradeLevel {
  Name?: string
  Enrollment?: string
}

/** The legacy `CatholicSchool/GetDetails` answer (`null` when the school is not one of the diocese's). */
export interface LegacySchoolDetailsPage {
  School?: LegacySchool | LegacySchool[]
  Enrollment?: { GradeLevel?: LegacyGradeLevel | LegacyGradeLevel[] }
}

/** One school year of the enrolment chart. */
export interface LegacyYearEnrollment {
  YearName?: string
  TotalStudents?: string
}

/** The legacy `CatholicSchool/GetEnrollmentChartData` answer (`null` when there is no data). */
export interface LegacyEnrollmentChart {
  ChartData?: { YearTotalEnrollment?: LegacyYearEnrollment | LegacyYearEnrollment[] }
}

/** One school of the directory's school list (`CatholicSchoolDirectory/GetSchools`, the one answer built in camelCase). */
export interface SchoolOption {
  id: number
  name: string
}

/** One legacy directory person. */
export interface LegacyContact {
  FirstName?: string
  LastName?: string
  Phone?: string
  UserRole?: string
  Email?: string
  Address?: LegacyAddress | null
  Prefix?: string
  Suffix?: string
}

/** The legacy `CatholicSchoolDirectory/GetContacts` answer (`null` when nobody is found). */
export interface LegacyDirectoryPage {
  DirectoryGroups?: { DirectoryGroup?: LegacyDirectoryGroup | (LegacyDirectoryGroup | null)[] | null } | null
}

/** One letter of the legacy directory. */
export interface LegacyDirectoryGroup {
  Name?: string
  Users?: { User?: LegacyContact | (LegacyContact | null)[] | null } | null
}

/** One legacy student search hit. */
export interface LegacyStudent {
  ID: string
  Name?: string
  Grade?: string | null
  OrganizationID?: string
  OrganizationName?: string
  DioceseUserID?: string
  Address1?: string
  City?: string
  DOB?: string
  Enrolled?: string
  DisabledDate?: string
  FathersName?: string
  MothersName?: string
  Status?: string
}

/** The legacy `StudentSearch/Search` answer (`null` when nothing matches). */
export interface LegacyStudentSearchPage {
  Students?: { StudentSearchResult?: LegacyStudent | LegacyStudent[] }
}

/** A school as the pages show it. */
export interface CatholicSchool {
  id: number
  name: string
  principal: string
  street: string
  city: string
  state: string
  zip: string
  phone: string
  fax: string
  /** Enabled students; shown only for an OptionC school that shares its data (as the legacy list did). */
  enrollment: number | undefined
  /** "PK - 8"; shown only for an OptionC school that shares its data. */
  grades: string
  isOptionCCustomer: boolean
  sharesData: boolean
}

/** The four figures above the school list. */
export interface SchoolSummary {
  totalSchools: number
  totalOptionCCustomer: number
  totalSharing: number
  totalStudents: number
}

/** The school list page. */
export interface CatholicSchoolList {
  summary: SchoolSummary
  schools: CatholicSchool[]
}

/** One grade of the current enrolment. */
export interface GradeEnrollment {
  name: string
  enrollment: number
}

/** The school details page; `school` is undefined when the school is not one of the diocese's. */
export interface CatholicSchoolDetails {
  school: CatholicSchool | undefined
  grades: GradeEnrollment[]
  totalEnrollment: number
}

/** One school year of the enrolment chart. */
export interface YearEnrollment {
  year: string
  students: number
}

/** The four directory kinds (the legacy `type` values). */
export type DirectoryKind = 'school-staff' | 'parents' | 'students' | 'school-alumni'

/** One person of the directory. */
export interface DirectoryContact {
  key: string
  name: string
  role: string
  phone: string
  email: string
  address: string
}

/** One student search hit. */
export interface StudentHit {
  id: number
  dioceseUserId: string
  name: string
  dateOfBirth: string
  grade: string
  status: string
  schoolId: number | undefined
  schoolName: string
  enabled: boolean
  disabledDate: string
  address: string
  city: string
  father: string
  mother: string
}

/** One U.S. diocese of the legacy `UsDioceseDirectory/GetDirectory` answer (built in C#, so camelCase; a missing value is `null`). */
export interface LegacyUsDiocese {
  lastName?: string | null
  workPhone?: string | null
  workFax?: string | null
  email?: string | null
  website?: string | null
  address?: { street?: string | null; city?: string | null; state?: string | null; zip?: string | null } | null
}

/** The legacy `UsDioceseDirectory/GetDirectory` answer: the dioceses grouped by first letter (204 with no body when there is none). */
export interface LegacyDioceseDirectory {
  directoryGroups?: { name?: string | null; users?: LegacyUsDiocese[] | null }[] | null
}

/** The kind of a U.S. diocese, read from its name; an eparchy, a military ordinariate or any other name is `other`. */
export type UsDioceseKind = 'diocese' | 'archdiocese' | 'other'

/** One U.S. diocese as the Diocese Directory shows it. */
export interface UsDiocese {
  key: string
  name: string
  kind: UsDioceseKind
  city: string
  state: string
  phone: string
  fax: string
  email: string
  website: string
  address: string
}

import { digitsOnly, formatUsPhone } from '@app/utilities/inputFormat'
import { flagToBoolean, joinFilled, toArray, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  CatholicSchool,
  CatholicSchoolDetails,
  CatholicSchoolList,
  DirectoryContact,
  LegacyContact,
  LegacyDioceseDirectory,
  LegacyDirectoryGroup,
  LegacyDirectoryPage,
  LegacyEnrollmentChart,
  LegacySchool,
  LegacySchoolDetailsPage,
  LegacySchoolListPage,
  LegacyStudentSearchPage,
  StudentHit,
  UsDiocese,
  YearEnrollment,
} from '../types/CatholicSchool.types'

/** Routes of the Catholic Schools pages (menu "Catholic Schools", features 47, 48 and 49). */
export const CATHOLIC_SCHOOL_PATHS = Object.freeze({
  list: '/catholic-schools',
  details: '/catholic-school-details',
  directory: '/catholic-school-directory',
  studentSearch: '/student-search',
  dioceseDirectory: '/diocese-directory',
} as const)

/** Digits of a US phone number: the legacy pages shaped a phone only when it had exactly ten. */
const US_PHONE_DIGITS = 10

/** The suffix the legacy chart's school year names carry once their spaces are removed (`"2011-2012SchoolYear"`). */
const SCHOOL_YEAR_SUFFIX = /SchoolYear$/i

/** A phone as the legacy pages showed it: `(555) 123-4567` for ten digits, else as sent. */
const phoneText = (phone: string | null | undefined): string => (digitsOnly(phone).length === US_PHONE_DIGITS ? formatUsPhone(phone) : (phone ?? '').trim())

/** The school id of the details page, from `location.state` (`{ id }`); undefined when missing or not a positive whole number. */
export const schoolIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** A legacy school as the pages show it. Enrolment and grades are kept only for an OptionC school that shares its data, as the legacy list did. */
export const toCatholicSchool = (row: LegacySchool): CatholicSchool => {
  const isOptionCCustomer = flagToBoolean(row.IsOptionCCustomer)
  const sharesData = flagToBoolean(row.SharesDataWithDiocese)
  const showsData = isOptionCCustomer && sharesData
  return {
    id: toPositiveInt(row.ID) ?? 0,
    name: row.Name ?? '',
    principal: row.Principal ?? '',
    street: row.Address?.Street ?? '',
    city: row.Address?.City ?? '',
    state: row.Address?.State ?? '',
    zip: row.Address?.Zip ?? '',
    phone: phoneText(row.Phone),
    fax: phoneText(row.Fax),
    enrollment: showsData ? toNumberOrUndefined(row.Enrollment) : undefined,
    grades: showsData ? joinFilled([row.LowGrade, row.HighGrade], ' - ') : '',
    isOptionCCustomer,
    sharesData,
  }
}

/** The school list page from the legacy answer (an empty list and zero totals for `[]` or `null`). */
export const toCatholicSchoolList = (data: LegacySchoolListPage | unknown[] | null | undefined): CatholicSchoolList => {
  const page = data && !Array.isArray(data) ? data : undefined
  return {
    summary: {
      totalSchools: toNumberOrUndefined(page?.TotalSchools) ?? 0,
      totalOptionCCustomer: toNumberOrUndefined(page?.TotalOptionCCustomer) ?? 0,
      totalSharing: toNumberOrUndefined(page?.TotalSharingWithDiocese) ?? 0,
      totalStudents: toNumberOrUndefined(page?.TotalStudents) ?? 0,
    },
    schools: toArray(page?.Schools?.Organization).map(toCatholicSchool),
  }
}

/** The school details page from the legacy answer: the first `School` (the legacy procedure repeats it for a second principal) and the grades. */
export const toCatholicSchoolDetails = (data: LegacySchoolDetailsPage | null | undefined): CatholicSchoolDetails => {
  const first = toArray(data?.School)[0]
  const grades = toArray(data?.Enrollment?.GradeLevel).map((grade) => ({ name: grade.Name ?? '', enrollment: toNumberOrUndefined(grade.Enrollment) ?? 0 }))
  return {
    school: first ? toCatholicSchool(first) : undefined,
    grades,
    totalEnrollment: grades.reduce((total, grade) => total + grade.enrollment, 0),
  }
}

/** The enrolment chart's years from the legacy answer, with `"2011-2012SchoolYear"` shown as `"2011-2012"`. */
export const toEnrollmentYears = (data: LegacyEnrollmentChart | null | undefined): YearEnrollment[] =>
  toArray(data?.ChartData?.YearTotalEnrollment).map((year) => ({ year: (year.YearName ?? '').replace(SCHOOL_YEAR_SUFFIX, ''), students: toNumberOrUndefined(year.TotalStudents) ?? 0 }))

/**
 * The directory people from the legacy answer, flattened from its letter groups in the legacy order (last name, first name). The legacy
 * rows carry no id, so the row key is built from the person's own values plus a counter for exact duplicates. An empty legacy element arrives
 * as `null` (a letter or a person with no value), and an answer with no row as `[]`: both are skipped instead of failing the whole tab.
 */
export const toDirectoryContacts = (data: LegacyDirectoryPage | unknown[] | null | undefined): DirectoryContact[] => {
  const page = data && !Array.isArray(data) ? data : undefined
  const seen = new Map<string, number>()
  const groups = toArray(page?.DirectoryGroups?.DirectoryGroup).filter((group): group is LegacyDirectoryGroup => group !== null)
  const people = groups.flatMap((group) => toArray(group.Users?.User)).filter((person): person is LegacyContact => person !== null)
  return people.map((person) => {
    const base = [person.LastName, person.FirstName, person.Email, person.Phone].map((part) => part ?? '').join('|')
    const count = (seen.get(base) ?? 0) + 1
    seen.set(base, count)
    return {
      key: `${base}|${String(count)}`,
      name: joinFilled([person.LastName, person.FirstName]),
      role: person.UserRole ?? '',
      phone: phoneText(person.Phone),
      email: person.Email ?? '',
      address: joinFilled([person.Address?.Street, person.Address?.City, person.Address?.Zip]),
    }
  })
}

/** The student search hits from the legacy answer, in the legacy order (an exact last name first, then by name). */
export const toStudentHits = (data: LegacyStudentSearchPage | null | undefined): StudentHit[] =>
  toArray(data?.Students?.StudentSearchResult).map((student) => ({
    id: toPositiveInt(student.ID) ?? 0,
    dioceseUserId: student.DioceseUserID ?? '',
    name: student.Name ?? '',
    dateOfBirth: student.DOB ?? '',
    grade: student.Grade ?? '',
    status: student.Status ?? '',
    schoolId: toPositiveInt(student.OrganizationID),
    schoolName: student.OrganizationName ?? '',
    enabled: flagToBoolean(student.Enrolled),
    disabledDate: student.DisabledDate ?? '',
    address: student.Address1 ?? '',
    city: student.City ?? '',
    father: student.FathersName ?? '',
    mother: student.MothersName ?? '',
  }))

/** The school list's options for the directory's school select. */
export const toSchoolSelectOptions = (schools: readonly { id: number; name: string }[]) => schools.map((school) => ({ value: String(school.id), label: school.name }))

/** A website as typed in the legacy data, with `https://` added when it has no scheme (as the legacy page linked it). */
const websiteText = (website: string | null | undefined): string => {
  const trimmed = (website ?? '').trim()
  if (trimmed === '') return ''
  return /^https?:\/\//i.test(trimmed) ? trimmed : `https://${trimmed}`
}

/** The U.S. dioceses from the legacy answer, in its order (by letter, then by name). The rows carry no id, so the key is the name plus a counter. */
export const toUsDioceses = (data: LegacyDioceseDirectory | null | undefined): UsDiocese[] => {
  const seen = new Map<string, number>()
  return (data?.directoryGroups ?? []).flatMap((group) => group.users ?? []).filter((diocese) => (diocese.lastName ?? '').trim() !== '').map((diocese) => {
    const name = (diocese.lastName ?? '').trim()
    const count = (seen.get(name) ?? 0) + 1
    seen.set(name, count)
    return {
      key: `${name}|${String(count)}`,
      name,
      phone: phoneText(diocese.workPhone),
      fax: phoneText(diocese.workFax),
      website: websiteText(diocese.website),
      address: joinFilled([diocese.address?.street, diocese.address?.city, joinFilled([diocese.address?.state, diocese.address?.zip], ' ')]),
    }
  })
}

/** How many diocese cards the Diocese Directory shows at first and adds with each Show More. */
export const DIOCESE_CARD_PAGE_SIZE = 24

/** Lowercase text without accents, for a search that ignores case and accents. */
const searchText = (value: string): string => value.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase()

/** The digits of a value (a phone number, a fax number or a zip code written with spaces, dashes or brackets). */
const digitsOf = (value: string): string => value.replace(/\D/g, '')

/**
 * The dioceses that match the search text, ignoring case and accents; every diocese when the text is empty. The text is looked for in the name and
 * the address (street, city, state and zip code); text that is only digits and phone punctuation (e.g. '(305) 555', '555-12', '33132') is also looked
 * for in the digits of the phone and fax numbers, so a number matches however it is written.
 */
export function filterDioceses(dioceses: UsDiocese[], text: string): UsDiocese[] {
  const words = searchText(text.trim())
  if (words === '') return dioceses
  const digits = /^[\d\s()+.-]+$/.test(words) ? digitsOf(words) : ''
  return dioceses.filter((diocese) => {
    if (searchText(diocese.name).includes(words) || searchText(diocese.address).includes(words)) return true
    if (digits === '') return false
    return digitsOf(diocese.phone).includes(digits) || digitsOf(diocese.fax).includes(digits) || digitsOf(diocese.address).includes(digits)
  })
}

/** The `tel:` address that dials a diocese phone number (the digits, with the leading plus kept), or an empty text when it has none. */
export const dioceseTelUrl = (phone: string): string => {
  const digits = digitsOf(phone)
  return digits === '' ? '' : `tel:${phone.trim().startsWith('+') ? '+' : ''}${digits}`
}

/** The map search address of a diocese address, or an empty text when it has none. */
export const dioceseMapUrl = (address: string): string =>
  address.trim() === '' ? '' : `https://www.google.com/maps/search/?api=1&query=${encodeURIComponent(address)}`

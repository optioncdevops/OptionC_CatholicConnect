import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type { DirectoryKind, LegacyDioceseDirectory, LegacyDirectoryPage, LegacyEnrollmentChart, LegacySchoolDetailsPage, LegacySchoolListPage, LegacyStudentSearchPage, SchoolOption } from '../types/CatholicSchool.types'

/** A route of the legacy OptionC Diocese API through the Diocese API's guarded forwarder (`/diocese/api/v1/Legacy/{Controller}/{Action}`). */
const legacy = (controller: string, action: string) => apiPath('diocese', `Legacy/${controller}`, action)

/**
 * The Catholic Schools pages' calls to the legacy school system. The Diocese API adds the diocese and the legacy user itself
 * (`dioceseId`, `siteLoginId`), so this service never sends them. Every method returns an `ApiResult` with the API's message (rule F-11);
 * the legacy answers are turned into the pages' types by `utils/catholicSchoolUtils.ts`.
 */
export const catholicSchoolService = {
  /** The diocese's Catholic schools and the four totals (legacy `CatholicSchool/GetList`; `[]` when there is none). */
  list: async (): Promise<ApiResult<LegacySchoolListPage | unknown[] | null>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LegacySchoolListPage | unknown[] | null>>(legacy('CatholicSchool', 'GetList'))),

  /** One school and its current enrolment by grade (legacy `CatholicSchool/GetDetails`; `null` when the school is not one of the diocese's). */
  details: async (schoolId: number): Promise<ApiResult<LegacySchoolDetailsPage | null>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LegacySchoolDetailsPage | null>>(legacy('CatholicSchool', 'GetDetails'), { params: { schoolId } })),

  /** A school's students per school year (legacy `CatholicSchool/GetEnrollmentChartData`; `null` when there is no data). */
  enrollmentChart: async (schoolId: number): Promise<ApiResult<LegacyEnrollmentChart | null>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LegacyEnrollmentChart | null>>(legacy('CatholicSchool', 'GetEnrollmentChartData'), { params: { schoolId } })),

  /** The schools of the directory's school list (legacy `CatholicSchoolDirectory/GetSchools`, which answers 204 with no body when there is none). */
  directorySchools: async (): Promise<ApiResult<SchoolOption[]>> => {
    const body = await httpClient.get<ApiResponse<SchoolOption[]> | undefined>(legacy('CatholicSchoolDirectory', 'GetSchools'))
    return body ? unwrapEnvelope(body) : { data: [], statusCode: 204, statusMessage: '' }
  },

  /**
   * The staff, parents, students or alumni of one school (legacy `CatholicSchoolDirectory/GetContacts`; `null` or `[]` when nobody is found). The legacy
   * API can also answer 204 with no body for a kind with nobody (as GetSchools does): that is an empty directory, not a failed call.
   */
  contacts: async (schoolId: number, type: DirectoryKind): Promise<ApiResult<LegacyDirectoryPage | unknown[] | null>> => {
    const body = await httpClient.get<ApiResponse<LegacyDirectoryPage | unknown[] | null> | undefined>(legacy('CatholicSchoolDirectory', 'GetContacts'), { params: { schoolId, type } })
    return body ? unwrapEnvelope(body) : { data: null, statusCode: 204, statusMessage: '' }
  },

  /** Every U.S. diocese with its phone, fax, website and address (legacy `UsDioceseDirectory/GetDirectory`, reference data of no diocese; 204 with no body when there is none). */
  dioceseDirectory: async (): Promise<ApiResult<LegacyDioceseDirectory | null>> => {
    const body = await httpClient.get<ApiResponse<LegacyDioceseDirectory> | undefined>(legacy('UsDioceseDirectory', 'GetDirectory'))
    return body ? unwrapEnvelope(body) : { data: null, statusCode: 204, statusMessage: '' }
  },

  /** Students, prospects and alumni by last name, "Last, First" or OptionC id (legacy `StudentSearch/Search`; `null` when nothing matches). */
  searchStudents: async (searchString: string): Promise<ApiResult<LegacyStudentSearchPage | null>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LegacyStudentSearchPage | null>>(legacy('StudentSearch', 'Search'), { params: { searchString } })),
}

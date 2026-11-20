import { unwrapEnvelope, type ApiResponse, type ApiResult } from '@app/api/unwrapEnvelope'
import { apiPath } from '@app/config/apiRoutes'
import { httpClient } from '@app/config/httpClient'
import type {
  CertificationPeriodInput,
  LegacyCertificationListPage,
  LegacyCertificationSchoolsPage,
  LegacyStaffLookupPage,
  LegacySubCategoryPage,
  LegacyTrainingAttendancePage,
  LegacyTrainingEventDetailsPage,
  LegacyTrainingEventListPage,
  LegacyTrainingRegistrationPage,
  RegisterUsersInput,
  TrainingEventInput,
  UpdateAttendanceInput,
  UpdateRegistrationInput,
  UpdateRegistrationSchoolInput,
} from '../types/Training.types'
import { NEW_TRAINING_EVENT_ID } from '../utils/trainingUtils'

/** A legacy route through the Diocese API's guarded forwarder (`/diocese/api/v1/Legacy/{Controller}/{Action}`). */
const legacy = (controller: string, action: string) => apiPath('diocese', `Legacy/${controller}`, action)

/** The legacy certification list reads `-1` as "every period length" (the parameter is unused by the procedure; the legacy page sent -1). */
const ANY_PERIOD_LENGTH = -1

/**
 * The Training pages' calls to the legacy school system (menu feature 55: training events, registrations, attendance, PD certification
 * periods). The Diocese API adds the diocese and the legacy user from the token (`dioceseId`, `siteLoginId`), so this service never sends
 * them, and checks the right (Read/Write for every change). Every method returns an `ApiResult` with the API's message (rule F-11).
 */
export const trainingService = {
  /** The diocese's events, all or those of the last months (legacy `Training/GetEventList`; `null` when there is none). The legacy API cannot page. */
  list: async (monthsBack: number): Promise<ApiResult<LegacyTrainingEventListPage | null>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LegacyTrainingEventListPage | null>>(legacy('Training', 'GetEventList'), { params: { monthsBack } })),

  /** One event with its sessions and the lookups (legacy `Training/GetEventDetails`; an add asks with -1 for the lookups only). */
  details: async (id: number | undefined): Promise<ApiResult<LegacyTrainingEventDetailsPage | null>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LegacyTrainingEventDetailsPage | null>>(legacy('Training', 'GetEventDetails'), { params: { eventId: id ?? NEW_TRAINING_EVENT_ID } })),

  /** The sub categories of one category (legacy `Training/GetSubCategories`; `null` when it has none). */
  subCategories: async (categoryId: number): Promise<ApiResult<LegacySubCategoryPage | null>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LegacySubCategoryPage | null>>(legacy('Training', 'GetSubCategories'), { params: { categoryId } })),

  /** Adds (`eventId` 0) or updates an event with its sessions (legacy `Training/SaveEvent`, JSON body). */
  save: async (input: TrainingEventInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(legacy('Training', 'SaveEvent'), input)),

  /** Deletes an event (legacy `Training/DeleteEvent`, a soft delete). */
  remove: async (id: number): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.delete<ApiResponse<null>>(legacy('Training', 'DeleteEvent'), { params: { eventId: id } })),

  /** The registrants of an event and the schools of the whole-school actions (legacy `Training/GetEventRegistrations`). */
  registrations: async (eventId: number): Promise<ApiResult<LegacyTrainingRegistrationPage | null>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LegacyTrainingRegistrationPage | null>>(legacy('Training', 'GetEventRegistrations'), { params: { eventId } })),

  /** Every enabled staff member of the diocese's schools (legacy `Training/GetStaffLookup`, searched in the browser: the legacy API takes no search). */
  staffLookup: async (): Promise<ApiResult<LegacyStaffLookupPage | null>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LegacyStaffLookupPage | null>>(legacy('Training', 'GetStaffLookup'))),

  /** Registers the chosen staff members (legacy `Training/RegisterUsers`). */
  registerUsers: async (input: RegisterUsersInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(legacy('Training', 'RegisterUsers'), input)),

  /** Unregisters one person, or adds a wait-listed or cancelled registration back (legacy `Training/UpdateEventRegistration`). */
  updateRegistration: async (input: UpdateRegistrationInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(legacy('Training', 'UpdateEventRegistration'), input)),

  /** Registers or removes the whole staff of one school (legacy `Training/UpdateEventRegistrationSchool`). */
  updateRegistrationSchool: async (input: UpdateRegistrationSchoolInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(legacy('Training', 'UpdateEventRegistrationSchool'), input)),

  /** The registrants of a session with whether each attended (legacy `Training/GetEventAttendance`). */
  attendance: async (sessionId: number): Promise<ApiResult<LegacyTrainingAttendancePage | null>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LegacyTrainingAttendancePage | null>>(legacy('Training', 'GetEventAttendance'), { params: { eventSessionId: sessionId } })),

  /** Marks one registrant (or every one, `userId` -1) as attended or not (legacy `Training/UpdateEventAttendance`, which also writes the school-side PD credit). */
  updateAttendance: async (input: UpdateAttendanceInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(legacy('Training', 'UpdateEventAttendance'), input)),

  /** The schools of the certification filter (legacy `CertificationPeriods/GetCertificationPeriodsList`; `null` when there is none). */
  certificationSchools: async (): Promise<ApiResult<LegacyCertificationSchoolsPage | null>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LegacyCertificationSchoolsPage | null>>(legacy('CertificationPeriods', 'GetCertificationPeriodsList'))),

  /** The staff's certification periods, of every school (-1) or one (legacy `CertificationPeriods/GetCertificationList`). The legacy API cannot page. */
  certificationList: async (organizationId: number): Promise<ApiResult<LegacyCertificationListPage | null>> =>
    unwrapEnvelope(await httpClient.get<ApiResponse<LegacyCertificationListPage | null>>(legacy('CertificationPeriods', 'GetCertificationList'), { params: { organizationId, periodLength: ANY_PERIOD_LENGTH } })),

  /** Saves one person's certification years (legacy `CertificationPeriods/UpdateCertificationPeriodsList`). */
  updateCertificationPeriod: async (input: CertificationPeriodInput): Promise<ApiResult<null>> =>
    unwrapEnvelope(await httpClient.post<ApiResponse<null>>(legacy('CertificationPeriods', 'UpdateCertificationPeriodsList'), input)),
}

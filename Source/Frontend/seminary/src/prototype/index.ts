/**
 * The prototype's in-memory Seminary API (Phase 0 of the prototype prompts): mock data, sign-in, rights and one controller per area. Module services
 * call these controllers where they will later call `httpClient`; nothing else in the app knows the data is mocked. State resets on reload.
 */
export * from './model'
export { TODAY, ACADEMIC_YEAR, CURRENT_SEMESTER } from './clock'
export { authApi, type PrototypeAccount, type SeminaryChoice, type SignInAnswer } from './api/authApi'
export { dashboardApi, type DashboardAnswer, type DashboardCard, type DashboardChartPoint, type DashboardTask, type MyHomeAnswer } from './api/dashboardApi'
export { notificationApi, type NotificationList } from './api/notificationApi'
export { profileApi, type MyProfile, type MyProfileInput } from './api/profileApi'
export { seminaryApi, type SeminaryProfileInput } from './api/seminaryApi'
export { staffApi, RIGHT_MENUS, type DirectoryPerson, type StaffInput, type StaffRow, type StaffStatus, type UserRightInput, type UserRightRow } from './api/staffApi'
export { settingsApi } from './api/settingsApi'
export { auditApi } from './api/auditApi'
export {
  admissionsApi, type AcceptInput, type AdmissionLookups, type ApplicationDetail, type ApplicationInput, type ApplicationRow, type ChecklistChange, type DuplicateMatch,
} from './api/admissionsApi'

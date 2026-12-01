/**
 * Types of the Data Request pages. The data comes from the legacy OptionC Diocese API (`DataRequest` controller) through the Diocese API's
 * forwarder (`/diocese/api/v1/Legacy/...`). Inside `resultData` the legacy API sends the XML of its procedures turned into JSON
 * (Doc/Migration/OptionCDioceseApi/Inventory/F_notifications_datarequests.md, sections 5 to 18): PascalCase names, every value as text, a
 * missing value left out, a one-item list as the item itself, `null` when there is nothing. The writes answer `{ rowsAffected }` built in C#
 * (camelCase). The `Legacy*` types describe the answers; the other types are what the pages show (built in `utils/dataRequestUtils.ts`).
 */

/** One option of a legacy select list. */
export interface LegacySelectOption {
  Value: string
  Display?: string
}

/** One legacy data request (the item of GetCategoryList, GetRequestList and GetArchivedRequestList). Dates are `MM/dd/yyyy`, flags `"1"` / `"0"`. */
export interface LegacyDataRequest {
  DataRequestID: string
  DateCreated?: string
  DateUpdated?: string
  DataRequestTypeID?: string
  DataRequestTypeName?: string
  IsSchoolRequest?: string
  IsReligiousEdRequest?: string
  IsComplete?: string
  IsMandatory?: string
  DataRequestName?: string
  DataRequestDescription?: string
  DueDate?: string
  NewSubmissions?: string
  SubmissionsAccepted?: string
  SubmissionsRejected?: string
  TotalParticipatingOrganizations?: string
  DataRequestCategoryID?: string
  DataRequestCategoryName?: string
  DataRequestCategoryDescription?: string
}

/** One legacy category (`DioceseID` absent for the global category, `DataRequests` absent when it has no active request). */
export interface LegacyDataRequestCategory {
  DataRequestCategoryID: string
  DataRequestCategoryName?: string
  DataRequestCategoryDescription?: string
  DioceseID?: string
  DataRequests?: { DataRequest?: LegacyDataRequest | LegacyDataRequest[] }
}

/** The legacy `DataRequest/GetCategoryList` answer. */
export interface LegacyCategoryListPage {
  DataRequestCategoryList?: { DataRequestCategory?: LegacyDataRequestCategory | LegacyDataRequestCategory[] }
}

/** The legacy `DataRequest/GetRequestList` and `GetArchivedRequestList` answer. */
export interface LegacyRequestListPage {
  DataRequestList?: { DataRequest?: LegacyDataRequest | LegacyDataRequest[] }
}

/** The legacy `DataRequest/GetNewDataRequestPage` answer: the school types, the request types and the categories. */
export interface LegacyNewDataRequestPage {
  Schools?: { SelectOption?: LegacySelectOption | LegacySelectOption[] }
  DataRequestTypes?: { SelectOption?: LegacySelectOption | LegacySelectOption[] }
  DataRequestCategories?: { SelectOption?: LegacySelectOption | LegacySelectOption[] }
}

/** One school of the legacy `DataRequest/GetSchoolList` answer (counts as text). */
export interface LegacySchoolStatus {
  OrganizationID: string
  OrganizationName?: string
  Needed?: string
  NeededThisMonth?: string
  AcceptedThisMonth?: string
  New?: string
  Accepted?: string
  Rejected?: string
  Withdrawn?: string
}

/** The legacy `DataRequest/GetSchoolList` answer. */
export interface LegacySchoolListPage {
  Schools?: { DataRequestSchoolStatus?: LegacySchoolStatus | LegacySchoolStatus[] }
}

/** One school row of the legacy `DataRequest/GetSubmissionList` answer: a school without a submission has only its id and name. `DateDispositioned` is ISO, the other dates `MM/dd/yyyy`. */
export interface LegacySubmission {
  OrganizationID: string
  OrganizationName?: string
  DataRequestSubmissionID?: string
  DataRequestTypeName?: string
  DataRequestID?: string
  DateSubmittedBySchool?: string
  DispositionTypeName?: string
  DataRequestDispositionTypeID?: string
  DispositionComment?: string
  DateDispositioned?: string
  SubmissionStatement?: string
  SubmissionAffirmation?: string
  SubmissionDate?: string
  SubmissionFile?: string
  SubmissionFileExtension?: string
  SubmissionNumber?: string
}

/** The legacy `DataRequest/GetSubmissionList` answer. */
export interface LegacySubmissionsPage {
  TotalSchools?: string
  SchoolsWithASubmission?: string
  AcceptedSchools?: string
  DataRequest?: {
    DataRequestID?: string
    DataRequestName?: string
    DataRequestDescription?: string
    IsComplete?: string
    DueDate?: string
    DataRequestTypeName?: string
  }
  DataRequestSubmissionsList?: { DataRequestSubmission?: LegacySubmission | LegacySubmission[] }
}

/** The answer of a legacy data-request write (`{ "rowsAffected": -1 }`, built in C#). */
export interface LegacyRowsAffected {
  rowsAffected?: number
}

/** The body of the legacy `DataRequest/InsertCategory`. */
export interface CategoryInput {
  name: string
  description: string
}

/** The body of the legacy `DataRequest/SaveDataRequest` (`dataRequestId` 0 adds). The forwarder adds the diocese. */
export interface DataRequestInput {
  dataRequestId: number
  dataRequestCategoryId: number
  dataRequestTypeId: number
  isSchoolRequest: boolean
  isReligiousEdRequest: boolean
  dataRequestName: string
  dataRequestDescription: string
  /** `yyyy-MM-ddTHH:mm:ss`, read the same whatever the SQL Server language. */
  dueDate: string
  isMandatory: boolean
}

/** The body of the legacy `DataRequest/SaveSubmissionDisposition`. */
export interface DispositionInput {
  dataRequestSubmissionId: number
  dispositionTypeId: number
  dispositionComment: string
}

/** The submission counts of one request. */
export interface SubmissionCounts {
  accepted: number
  rejected: number
  pending: number
  total: number
  /** Schools that neither had a submission accepted nor have one pending. */
  missing: number
}

/** A data request as the lists show it. */
export interface DataRequestSummary {
  id: number
  name: string
  description: string
  categoryId: number | undefined
  categoryName: string
  typeId: number | undefined
  typeName: string
  isSchoolRequest: boolean
  isReligiousEdRequest: boolean
  isMandatory: boolean
  isComplete: boolean
  /** `yyyy-MM-dd`. */
  dueDate: string
  createdDate: string
  archivedDate: string
  counts: SubmissionCounts
}

/** A category as the categories tab shows it. */
export interface DataRequestCategory {
  id: number
  name: string
  /** Rich-text HTML. */
  description: string
  /** False for the global category (no diocese), which cannot be deleted. */
  isOwn: boolean
  activeRequests: number
  accepted: number
  total: number
}

/** One school of the school status tab. */
export interface SchoolStatus {
  id: number
  name: string
  needed: number
  neededThisMonth: number
  acceptedThisMonth: number
  pending: number
  accepted: number
  rejected: number
  withdrawn: number
  missing: number
}

/** One option of a select. */
export interface DataRequestOption {
  value: string
  label: string
}

/** The options of the request form. */
export interface DataRequestFormOptions {
  categories: DataRequestOption[]
  types: DataRequestOption[]
  schoolTypes: DataRequestOption[]
}

/** The legacy disposition of a submission. */
export type SubmissionStatus = 'none' | 'pending' | 'accepted' | 'rejected' | 'withdrawn'

/** The client-side filter of the submissions table. */
export type SubmissionFilter = 'all' | 'none' | 'pending' | 'accepted' | 'rejected'

/** One school row of the submissions page. */
export interface SubmissionRow {
  schoolId: number
  schoolName: string
  /** Undefined when the school has made no submission. */
  submissionId: number | undefined
  status: SubmissionStatus
  statusName: string
  /** `yyyy-MM-dd`. */
  submittedDate: string
  /** The answer as text (statement, number, date, yes / no); `''` for a file or nothing. */
  answer: string
  /** The download name of the submitted file (`Report.StMarySchool.1101.pdf`); `''` when there is no file. */
  fileName: string
  comment: string
  dispositionedDate: string
}

/** The submissions page: the request, the counts and one row per school. */
export interface SubmissionsPage {
  requestId: number
  requestName: string
  description: string
  typeName: string
  dueDate: string
  isComplete: boolean
  totalSchools: number
  schoolsWithSubmission: number
  acceptedSchools: number
  rows: SubmissionRow[]
}

/** The tabs of the Data Requests page. */
export type DataRequestTab = 'requests' | 'categories' | 'schools' | 'archive'

/** The values of the request form. */
export interface DataRequestFormValues {
  name: string
  categoryId: string
  typeId: string
  schoolType: string
  /** `yyyy-MM-dd`. */
  dueDate: string
  description: string
  isMandatory: boolean
}

/** The values of the category dialog. */
export interface CategoryFormValues {
  name: string
  description: string
}

/** The values of the disposition dialog. */
export interface DispositionFormValues {
  comment: string
}

/** The submission being accepted or rejected. */
export interface DispositionTarget {
  submissionId: number
  schoolName: string
  /** `DISPOSITION_TYPES.accepted` or `DISPOSITION_TYPES.rejected`. */
  dispositionTypeId: number
}

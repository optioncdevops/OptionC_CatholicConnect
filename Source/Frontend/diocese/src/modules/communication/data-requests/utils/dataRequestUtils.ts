import { formatDate, fromUsDate, joinDateTime, todayIsoDate } from '@app/utilities/dateFormat'
import { richTextToPlain } from '@app/utilities/richText'
import { flagToBoolean, idToText, toArray, toNumberOrUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  CategoryFormValues,
  CategoryInput,
  DataRequestCategory,
  DataRequestFormOptions,
  DataRequestFormValues,
  DataRequestInput,
  DataRequestOption,
  DataRequestSummary,
  DataRequestTab,
  DispositionFormValues,
  DispositionInput,
  LegacyCategoryListPage,
  LegacyDataRequest,
  LegacyNewDataRequestPage,
  LegacyRequestListPage,
  LegacySchoolListPage,
  LegacySelectOption,
  LegacySubmission,
  LegacySubmissionsPage,
  SchoolStatus,
  SubmissionCounts,
  SubmissionFilter,
  SubmissionRow,
  SubmissionStatus,
  SubmissionsPage,
} from '../types/DataRequest.types'
import { CATHOLIC_SCHOOLS_TYPE, DISPOSITION_TYPES, SUBMISSION_FILTERS, isDataRequestTab } from '../validators/DataRequest.validator'

/** The page title and toast title of the Data Request pages. */
export const DATA_REQUEST_TITLE = 'Data Requests'

/**
 * The routes of the Data Request pages (rule F-22): the list with its tabs (also the menu route of feature 52), the add and edit form (the id
 * in `location.state`) and the submissions of one request (the id in `location.state`).
 */
export const DATA_REQUEST_PATHS = Object.freeze({
  list: '/data-requests',
  add: '/add-data-request',
  edit: '/edit-data-request',
  submissions: '/data-request-submissions',
} as const)

/** The due time sent with a due date: the end of the day, as the legacy page did (the column is a date). */
const DUE_TIME = '23:59'

/** Matches the trailing path of a stored file (`Data Requests/CategoryID 7/DataRequestID 105/Report.School.1101` gives the last part). */
const FILE_NAME = /[^/\\]*$/

/** A legacy count as a number (0 when missing). */
const count = (text: string | null | undefined): number => toNumberOrUndefined(text) ?? 0

/** A positive id held in `location.state` under `key`; undefined when missing or not a positive whole number. */
const idFromState = (state: unknown, key: 'id' | 'categoryId'): number | undefined => {
  if (typeof state !== 'object' || state === null || !(key in state)) return undefined
  const value: unknown = (state as Record<string, unknown>)[key]
  return typeof value === 'number' ? toPositiveInt(String(value)) : undefined
}

/** The request id an edit or submissions page received in `location.state` (`{ id }`). */
export const requestIdFromState = (state: unknown): number | undefined => idFromState(state, 'id')

/** The category an add page received in `location.state` (`{ categoryId }`, from the categories tab). */
export const categoryIdFromState = (state: unknown): number | undefined => idFromState(state, 'categoryId')

/** The tab the list page opens on (`{ tab }` in `location.state`, when coming back from the submissions); the requests tab by default. */
export const tabFromState = (state: unknown): DataRequestTab => {
  if (typeof state !== 'object' || state === null || !('tab' in state)) return 'requests'
  return isDataRequestTab(state.tab) ? state.tab : 'requests'
}

/** The submission counts of a request: accepted, rejected, pending and the schools still missing (neither accepted nor pending). */
const toCounts = (row: LegacyDataRequest): SubmissionCounts => {
  const accepted = count(row.SubmissionsAccepted)
  const pending = count(row.NewSubmissions)
  const total = count(row.TotalParticipatingOrganizations)
  return { accepted, rejected: count(row.SubmissionsRejected), pending, total, missing: Math.max(0, total - accepted - pending) }
}

/** A legacy request as the lists show it. */
const toDataRequestSummary = (row: LegacyDataRequest): DataRequestSummary => ({
  id: toPositiveInt(row.DataRequestID) ?? 0,
  name: row.DataRequestName ?? '',
  description: row.DataRequestDescription ?? '',
  categoryId: toPositiveInt(row.DataRequestCategoryID),
  categoryName: row.DataRequestCategoryName ?? '',
  typeId: toPositiveInt(row.DataRequestTypeID),
  typeName: row.DataRequestTypeName ?? '',
  isSchoolRequest: flagToBoolean(row.IsSchoolRequest),
  isReligiousEdRequest: flagToBoolean(row.IsReligiousEdRequest),
  isMandatory: flagToBoolean(row.IsMandatory),
  isComplete: flagToBoolean(row.IsComplete),
  dueDate: fromUsDate(row.DueDate),
  createdDate: fromUsDate(row.DateCreated),
  archivedDate: fromUsDate(row.DateUpdated),
  counts: toCounts(row),
})

/** The requests of the legacy request or archive list, in the legacy order. */
export const toDataRequests = (data: LegacyRequestListPage | null | undefined): DataRequestSummary[] => toArray(data?.DataRequestList?.DataRequest).map(toDataRequestSummary)

/** The categories of the legacy answer, with the number of active requests and their accepted / expected submissions. */
export const toCategories = (data: LegacyCategoryListPage | null | undefined): DataRequestCategory[] =>
  toArray(data?.DataRequestCategoryList?.DataRequestCategory).map((row) => {
    const requests = toArray(row.DataRequests?.DataRequest).map(toCounts)
    return {
      id: toPositiveInt(row.DataRequestCategoryID) ?? 0,
      name: row.DataRequestCategoryName ?? '',
      // Legacy rich text is never cleaned on the legacy side: only its text is kept, so it can never be rendered as HTML (security review 2026-11-19).
      description: richTextToPlain(row.DataRequestCategoryDescription),
      isOwn: toPositiveInt(row.DioceseID) !== undefined,
      activeRequests: requests.length,
      accepted: requests.reduce((sum, item) => sum + item.accepted, 0),
      total: requests.reduce((sum, item) => sum + item.total, 0),
    }
  })

/** The school status rows of the legacy answer; missing = needed - accepted - pending (never below zero). */
export const toSchoolStatuses = (data: LegacySchoolListPage | null | undefined): SchoolStatus[] =>
  toArray(data?.Schools?.DataRequestSchoolStatus).map((row) => {
    const needed = count(row.Needed)
    const accepted = count(row.Accepted)
    const pending = count(row.New)
    return {
      id: toPositiveInt(row.OrganizationID) ?? 0,
      name: row.OrganizationName ?? '',
      needed,
      neededThisMonth: count(row.NeededThisMonth),
      acceptedThisMonth: count(row.AcceptedThisMonth),
      pending,
      accepted,
      rejected: count(row.Rejected),
      withdrawn: count(row.Withdrawn),
      missing: Math.max(0, needed - accepted - pending),
    }
  })

/** A legacy option as a select option. */
const toOption = (option: LegacySelectOption): DataRequestOption => ({ value: option.Value, label: option.Display ?? option.Value })

/**
 * The option of a category the person just added: the legacy `InsertCategory` answers no id, so the new category is found by its name in the refreshed options
 * (trimmed, letter case ignored). `undefined` when it is not there.
 */
export const categoryOptionByName = (categories: readonly DataRequestOption[], name: string): DataRequestOption | undefined =>
  categories.find((option) => option.label.trim().localeCompare(name.trim(), undefined, { sensitivity: 'base' }) === 0)

/** The options of the request form; the school types only All Catholic Schools (the owner dropped Religious Ed). */
export const toFormOptions = (data: LegacyNewDataRequestPage | null | undefined): DataRequestFormOptions => ({
  categories: toArray(data?.DataRequestCategories?.SelectOption).map(toOption),
  types: toArray(data?.DataRequestTypes?.SelectOption).map(toOption),
  schoolTypes: toArray(data?.Schools?.SelectOption).filter((option) => option.Value === CATHOLIC_SCHOOLS_TYPE).map(toOption),
})

/** The status of a legacy submission row from its disposition type (`none` when the school made no submission). */
const statusOf = (row: LegacySubmission): SubmissionStatus => {
  if (toPositiveInt(row.DataRequestSubmissionID) === undefined) return 'none'
  switch (toPositiveInt(row.DataRequestDispositionTypeID)) {
    case DISPOSITION_TYPES.accepted: return 'accepted'
    case DISPOSITION_TYPES.rejected: return 'rejected'
    case DISPOSITION_TYPES.withdrawn: return 'withdrawn'
    default: return 'pending'
  }
}

/** The download name of a submitted file, as the legacy API names it (the last part of the stored path plus the extension with its dot); `''` without a file. */
const fileNameOf = (row: LegacySubmission): string => {
  const path = row.SubmissionFile?.trim() ?? ''
  if (path === '') return ''
  const extension = row.SubmissionFileExtension?.trim() ?? ''
  const withDot = extension === '' || extension.startsWith('.') ? extension : `.${extension}`
  return `${FILE_NAME.exec(path)?.[0] ?? path}${withDot}`
}

/** The answer of a submission as text, by the request type (statement, number, date, affirmation); a file answer is the file name instead. */
const answerOf = (row: LegacySubmission, typeName: string): string => {
  if (/^date/i.test(typeName)) return row.SubmissionDate ? formatDate(fromUsDate(row.SubmissionDate)) : ''
  if (/^number/i.test(typeName)) return row.SubmissionNumber ?? ''
  if (/^affirmation/i.test(typeName)) return row.SubmissionAffirmation === undefined ? '' : flagToBoolean(row.SubmissionAffirmation) ? 'Yes' : 'No'
  return row.SubmissionStatement ?? ''
}

/** The submissions page from the legacy answer: the request header, the counts and one row per school. */
export const toSubmissionsPage = (data: LegacySubmissionsPage | null | undefined): SubmissionsPage | undefined => {
  const request = data?.DataRequest
  if (!request) return undefined
  const typeName = request.DataRequestTypeName ?? ''
  return {
    requestId: toPositiveInt(request.DataRequestID) ?? 0,
    requestName: request.DataRequestName ?? '',
    description: request.DataRequestDescription ?? '',
    typeName,
    dueDate: fromUsDate(request.DueDate),
    isComplete: flagToBoolean(request.IsComplete),
    totalSchools: count(data.TotalSchools),
    schoolsWithSubmission: count(data.SchoolsWithASubmission),
    acceptedSchools: count(data.AcceptedSchools),
    rows: toArray(data.DataRequestSubmissionsList?.DataRequestSubmission).map((row) => {
      const status = statusOf(row)
      return {
        schoolId: toPositiveInt(row.OrganizationID) ?? 0,
        schoolName: row.OrganizationName ?? '',
        submissionId: toPositiveInt(row.DataRequestSubmissionID),
        status,
        statusName: status === 'none' ? 'Not Submitted' : (row.DispositionTypeName ?? ''),
        submittedDate: fromUsDate(row.DateSubmittedBySchool),
        answer: answerOf(row, row.DataRequestTypeName ?? typeName),
        fileName: fileNameOf(row),
        comment: row.DispositionComment ?? '',
        dispositionedDate: fromUsDate(row.DateDispositioned),
      }
    }),
  }
}

/** The submissions filter the radio group picked; anything else is "All Schools". */
export const toSubmissionFilter = (value: string): SubmissionFilter => SUBMISSION_FILTERS.find((option) => option.value === value)?.value ?? 'all'

/** The rows the submissions filter keeps. */
export const filterSubmissions = (rows: readonly SubmissionRow[], filter: SubmissionFilter): SubmissionRow[] => (filter === 'all' ? [...rows] : rows.filter((row) => row.status === filter))

/** The badge of a due date: Past Due before today, Due Today today, none later or for a completed request. */
export const dueBadge = (request: Pick<DataRequestSummary, 'dueDate' | 'isComplete'>): { label: string; tone: 'danger' | 'warning' } | undefined => {
  if (request.isComplete || request.dueDate === '') return undefined
  const today = todayIsoDate()
  if (request.dueDate < today) return { label: 'Past Due', tone: 'danger' }
  return request.dueDate === today ? { label: 'Due Today', tone: 'warning' } : undefined
}

/** "accepted / expected" of a request's submissions. */
export const acceptedText = (counts: Pick<SubmissionCounts, 'accepted' | 'total'>): string => `${String(counts.accepted)} / ${String(counts.total)}`

/** The legacy school type value of a request: `1` Catholic only, `2` Religious Ed only, `-1` both (only `1` can be chosen now). */
const schoolTypeOf = (request: Pick<DataRequestSummary, 'isSchoolRequest' | 'isReligiousEdRequest'>): string => {
  if (request.isSchoolRequest && !request.isReligiousEdRequest) return CATHOLIC_SCHOOLS_TYPE
  return ''
}

/** A new request form: the category chosen on the categories tab (if any), Catholic schools, no due date. */
export const emptyDataRequest = (categoryId: number | undefined): DataRequestFormValues => ({
  name: '',
  categoryId: idToText(categoryId),
  typeId: '',
  schoolType: CATHOLIC_SCHOOLS_TYPE,
  dueDate: '',
  description: '',
  isMandatory: false,
})

/** Fills the edit form from a listed request. A Religious Ed or mixed request (legacy) leaves the school type empty, so it must be chosen again. */
export const toDataRequestFormValues = (request: DataRequestSummary): DataRequestFormValues => ({
  name: request.name,
  categoryId: idToText(request.categoryId),
  typeId: idToText(request.typeId),
  schoolType: schoolTypeOf(request),
  dueDate: request.dueDate,
  description: request.description,
  isMandatory: request.isMandatory,
})

/** The body of the legacy save: the texts trimmed, Catholic schools only, the due date at the end of the day; `dataRequestId` 0 for a new request. */
export const toDataRequestInput = (values: DataRequestFormValues, id: number | undefined): DataRequestInput => ({
  dataRequestId: id ?? 0,
  dataRequestCategoryId: toPositiveInt(values.categoryId) ?? 0,
  dataRequestTypeId: toPositiveInt(values.typeId) ?? 0,
  isSchoolRequest: values.schoolType === CATHOLIC_SCHOOLS_TYPE,
  isReligiousEdRequest: false,
  dataRequestName: values.name.trim(),
  dataRequestDescription: values.description.trim(),
  dueDate: joinDateTime(values.dueDate, DUE_TIME),
  isMandatory: values.isMandatory,
})

/** An empty category dialog. */
export const emptyCategory = (): CategoryFormValues => ({ name: '', description: '' })

/** The body of the legacy category insert. */
export const toCategoryInput = (values: CategoryFormValues): CategoryInput => ({ name: values.name.trim(), description: values.description.trim() })

/** The body of a disposition: accept or reject with the comment, or back to pending with no comment. */
export const toDispositionInput = (submissionId: number, dispositionTypeId: number, values: DispositionFormValues): DispositionInput => ({
  dataRequestSubmissionId: submissionId,
  dispositionTypeId,
  dispositionComment: dispositionTypeId === DISPOSITION_TYPES.pending ? '' : values.comment.trim(),
})

/** The badge tone of a submission status. */
export const SUBMISSION_STATUS_TONE: Readonly<Record<SubmissionStatus, 'neutral' | 'info' | 'success' | 'danger' | 'warning'>> = Object.freeze({
  none: 'neutral',
  pending: 'info',
  accepted: 'success',
  rejected: 'danger',
  withdrawn: 'warning',
})

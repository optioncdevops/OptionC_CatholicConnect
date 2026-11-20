import { z } from 'zod'
import type { Option } from '@app/components/formControls'
import { isoDatePart } from '@app/utilities/dateFormat'
import { toNumberOrUndefined } from '@app/utilities/valueConvert'
import type { EffectiveReportFilters, ReportFilterErrors, ReportFilterKind } from '../types/SchoolReport.types'

/**
 * Limits of the report filters. The legacy API checks only `schoolId > 0` where a single school is needed, `monthCount > 0` and
 * `targetDate` present; it does not check dates or lists (a malformed one answers 500). These limits are the preview; the legacy
 * procedures are authoritative.
 */
export const REPORT_FILTER_LIMITS = Object.freeze({
  /** C* grades are percentages (`CalculatedNumeric`); the legacy page offered 93 to 100 by default. */
  minGrade: 0,
  maxGrade: 100,
  gradeTextLength: 6,
  /** Months back of Feature Usage: the legacy API needs at least 1; the screen caps it at ten years. */
  minMonthCount: 1,
  maxMonthCount: 120,
  monthCountTextLength: 3,
} as const)

/** The School Days approval limit: the legacy procedure cuts the reason to `VARCHAR(50)`. */
export const SCHOOL_DAYS_FIELD_LIMITS = Object.freeze({ reason: 50 } as const)

/** The filter messages (Title Case, rule F-17). */
export const REPORT_FILTER_MESSAGES = Object.freeze({
  schoolRequired: 'School Is Required.',
  schoolOrGroupRequired: 'School Or School Group Is Required.',
  reportDateRequired: 'Report Date Is Required.',
  reportDateInvalid: 'Enter A Valid Report Date.',
  startDateRequired: 'Start Date Is Required.',
  startDateInvalid: 'Enter A Valid Start Date.',
  endDateRequired: 'End Date Is Required.',
  endDateInvalid: 'Enter A Valid End Date.',
  endBeforeStart: 'End Date Must Be On Or After Start Date.',
  yearRequired: 'Year Is Required.',
  gradeLevelsRequired: 'Select At Least One Grade Level.',
  termRequired: 'Term Is Required.',
  minGradeRequired: 'Min Grade Is Required.',
  minGradeRange: 'Min Grade Must Be A Number From 0 To 100.',
  maxGradeRequired: 'Max Grade Is Required.',
  maxGradeRange: 'Max Grade Must Be A Number From 0 To 100.',
  maxBelowMin: 'Max Grade Must Be Greater Than Or Equal To Min Grade.',
  transportationTypeInvalid: 'Select A Valid Transportation Type.',
  mealTypeInvalid: 'Select A Valid Meal Type.',
  monthCountRequired: 'Months Back Is Required.',
  monthCountRange: 'Months Back Must Be A Whole Number From 1 To 120.',
  profileTypeInvalid: 'Select A Valid Profile Section.',
  studentTypeInvalid: 'Select A Valid Group.',
  disabledTypeInvalid: 'Select A Valid Include Disabled Users Value.',
  staffRequired: 'Select At Least One Staff Member.',
} as const)

/** The legacy Bus Information transportation types (`GovernmentFundedPrograms.SubsidizedTransport`; `-1` all). */
export const TRANSPORTATION_TYPE_OPTIONS: readonly Option[] = Object.freeze([
  { value: '-1', label: 'All' },
  { value: '1', label: 'Bussing' },
  { value: '6', label: 'Full Fare' },
  { value: '7', label: 'Half Fare' },
  { value: '0', label: 'None' },
  { value: '5', label: 'Yes' },
])

/** The legacy Free/Reduced Meal types (`@Mode`). */
export const MEAL_TYPE_OPTIONS: readonly Option[] = Object.freeze([
  { value: '0', label: 'Free And Reduced' },
  { value: '1', label: 'Reduced Only' },
  { value: '2', label: 'Free Only' },
])

/** The legacy Student Profile sections (`profileType`). */
export const PROFILE_TYPE_OPTIONS: readonly Option[] = Object.freeze([
  { value: 'family-condensed', label: 'Condensed Family Information' },
  { value: 'demographics', label: 'Demographics' },
  { value: 'family', label: 'Family Information' },
  { value: 'government', label: 'Government Programs' },
  { value: 'main', label: 'Main Profile' },
  { value: 'sacraments', label: 'Sacraments' },
  { value: 'security', label: 'Student Security' },
])

/** The legacy Student Profile groups (`studentType`: students, alumni, or both). */
export const STUDENT_TYPE_OPTIONS: readonly Option[] = Object.freeze([
  { value: 'alumni', label: 'Alumni' },
  { value: 'students', label: 'Students' },
  { value: 'all', label: 'Students And Alumni' },
])

/** The legacy Student Profile "include disabled users" values (`disabledType`). */
export const DISABLED_TYPE_OPTIONS: readonly Option[] = Object.freeze([
  { value: 'yes', label: 'Yes' },
  { value: 'no', label: 'No' },
])

/** The value of "All Schools" and of "All Staff Members" in the legacy lists. */
export const ALL_VALUE = '-1'

const isOneOf = (options: readonly Option[], value: string): boolean => options.some((option) => option.value === value)

/** A whole number written as text within a range. */
const isWholeInRange = (text: string, min: number, max: number): boolean => {
  const value = toNumberOrUndefined(text)
  return value !== undefined && Number.isInteger(value) && value >= min && value <= max
}

/** A number written as text within a range. */
const isNumberInRange = (text: string, min: number, max: number): boolean => {
  const value = toNumberOrUndefined(text)
  return value !== undefined && value >= min && value <= max
}

/** Adds the message of a required ISO date that is empty or not a real date. */
const checkDate = (errors: ReportFilterErrors, field: 'reportDate' | 'startDate' | 'endDate', value: string, required: string, invalid: string) => {
  if (value.trim() === '') errors[field] = required
  else if (isoDatePart(value) === '') errors[field] = invalid
}

/**
 * The messages of the filters that refuse a run, by field; empty when the report may run. Only the filters the report shows are checked:
 * a required field that is empty shows only its "Is Required" message (rule F-17).
 */
export const validateReportFilters = (kinds: readonly ReportFilterKind[], values: EffectiveReportFilters): ReportFilterErrors => {
  const errors: ReportFilterErrors = {}
  const has = (kind: ReportFilterKind) => kinds.includes(kind)
  if (has('school') && values.schoolId.trim() === '') errors.schoolId = REPORT_FILTER_MESSAGES.schoolRequired
  if (has('singleSchool') && (values.schoolId.trim() === '' || values.schoolId === ALL_VALUE)) errors.schoolId = REPORT_FILTER_MESSAGES.schoolRequired
  if (has('schoolOrGroup') && values.orgOrGroupId.trim() === '') errors.orgOrGroupId = REPORT_FILTER_MESSAGES.schoolOrGroupRequired
  if (has('reportDate')) checkDate(errors, 'reportDate', values.reportDate, REPORT_FILTER_MESSAGES.reportDateRequired, REPORT_FILTER_MESSAGES.reportDateInvalid)
  if (has('dateRange')) {
    checkDate(errors, 'startDate', values.startDate, REPORT_FILTER_MESSAGES.startDateRequired, REPORT_FILTER_MESSAGES.startDateInvalid)
    checkDate(errors, 'endDate', values.endDate, REPORT_FILTER_MESSAGES.endDateRequired, REPORT_FILTER_MESSAGES.endDateInvalid)
    if (!errors.startDate && !errors.endDate && values.endDate < values.startDate) errors.endDate = REPORT_FILTER_MESSAGES.endBeforeStart
  }
  if (has('year') && values.year.trim() === '') errors.year = REPORT_FILTER_MESSAGES.yearRequired
  if (has('gradeLevels') && values.gradeLevels.length === 0) errors.gradeLevels = REPORT_FILTER_MESSAGES.gradeLevelsRequired
  if (has('schoolGradeLevels') && values.schoolGradeLevels.length === 0) errors.schoolGradeLevels = REPORT_FILTER_MESSAGES.gradeLevelsRequired
  if (has('term') && values.termId.trim() === '') errors.termId = REPORT_FILTER_MESSAGES.termRequired
  if (has('gradeRange')) {
    const { minGrade, maxGrade } = REPORT_FILTER_LIMITS
    if (values.minGrade.trim() === '') errors.minGrade = REPORT_FILTER_MESSAGES.minGradeRequired
    else if (!isNumberInRange(values.minGrade, minGrade, maxGrade)) errors.minGrade = REPORT_FILTER_MESSAGES.minGradeRange
    if (values.maxGrade.trim() === '') errors.maxGrade = REPORT_FILTER_MESSAGES.maxGradeRequired
    else if (!isNumberInRange(values.maxGrade, minGrade, maxGrade)) errors.maxGrade = REPORT_FILTER_MESSAGES.maxGradeRange
    if (!errors.minGrade && !errors.maxGrade && (toNumberOrUndefined(values.maxGrade) ?? 0) < (toNumberOrUndefined(values.minGrade) ?? 0)) errors.maxGrade = REPORT_FILTER_MESSAGES.maxBelowMin
  }
  if (has('transportationType') && !isOneOf(TRANSPORTATION_TYPE_OPTIONS, values.transportationType)) errors.transportationType = REPORT_FILTER_MESSAGES.transportationTypeInvalid
  if (has('mealType') && !isOneOf(MEAL_TYPE_OPTIONS, values.mealType)) errors.mealType = REPORT_FILTER_MESSAGES.mealTypeInvalid
  if (has('monthCount')) {
    if (values.monthCount.trim() === '') errors.monthCount = REPORT_FILTER_MESSAGES.monthCountRequired
    else if (!isWholeInRange(values.monthCount, REPORT_FILTER_LIMITS.minMonthCount, REPORT_FILTER_LIMITS.maxMonthCount)) errors.monthCount = REPORT_FILTER_MESSAGES.monthCountRange
  }
  if (has('profile')) {
    if (!isOneOf(PROFILE_TYPE_OPTIONS, values.profileType)) errors.profileType = REPORT_FILTER_MESSAGES.profileTypeInvalid
    if (!isOneOf(STUDENT_TYPE_OPTIONS, values.studentType)) errors.studentType = REPORT_FILTER_MESSAGES.studentTypeInvalid
    if (!isOneOf(DISABLED_TYPE_OPTIONS, values.disabledType)) errors.disabledType = REPORT_FILTER_MESSAGES.disabledTypeInvalid
  }
  if (has('staff') && values.staffIds.length === 0) errors.staffIds = REPORT_FILTER_MESSAGES.staffRequired
  return errors
}

/** The School Days approval messages. */
export const SCHOOL_DAYS_MESSAGES = Object.freeze({
  statusRequired: 'Approval Status Is Required.',
  statusInvalid: 'Select A Valid Approval Status.',
  reasonTooLong: 'Reason Must Be At Most 50 Characters.',
} as const)

/**
 * The schema of the School Days approval dialog: a status of the legacy list (the legacy API stores any number, so the list is checked
 * here) and an optional reason of at most 50 characters.
 */
export const schoolDaysApprovalSchema = (statusValues: readonly string[]) =>
  z.object({
    statusId: z.string().superRefine((value, context) => {
      if (value === '') context.addIssue({ code: 'custom', message: SCHOOL_DAYS_MESSAGES.statusRequired })
      else if (!statusValues.includes(value)) context.addIssue({ code: 'custom', message: SCHOOL_DAYS_MESSAGES.statusInvalid })
    }),
    reason: z.string().trim().max(SCHOOL_DAYS_FIELD_LIMITS.reason, SCHOOL_DAYS_MESSAGES.reasonTooLong),
  })

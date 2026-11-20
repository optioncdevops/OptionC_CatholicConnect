import { z } from 'zod'
import type { Option } from '@app/components/formControls'
import type { AdHocFormValues, AdHocType } from '../types/AdHocReport.types'

/**
 * Limits of an ad hoc report. The legacy procedure takes a name of `VARCHAR(100)` and a description of `VARCHAR(8000)`; the legacy page
 * capped them at 50 and 100 characters, which is kept. The legacy API checks only a non-blank name, a category, `VisibleTo` 1 or 2 and
 * a type; it is authoritative.
 */
export const AD_HOC_FIELD_LIMITS = Object.freeze({ name: 50, description: 100 } as const)

/** The ad hoc messages (Title Case, rule F-17). */
export const AD_HOC_MESSAGES = Object.freeze({
  nameRequired: 'Report Name Is Required.',
  nameTooLong: 'Report Name Must Be At Most 50 Characters.',
  descriptionTooLong: 'Description Must Be At Most 100 Characters.',
  categoryRequired: 'Category Is Required.',
  visibleToInvalid: 'Select Who May See The Report.',
  columnsRequired: 'Select At Least One Column.',
  schoolRequired: 'School Or School Group Is Required.',
  studentTypesRequired: 'Select At Least One Student Type.',
  filterInvalid: 'Select A Valid Value For Each Filter.',
} as const)

/** The four types with their legacy type ids (`AdHocReportTypeID`) and labels. */
export const AD_HOC_TYPES: readonly { type: AdHocType; typeId: number; label: string }[] = Object.freeze([
  { type: 'student', typeId: 1, label: 'Student' },
  { type: 'parent', typeId: 2, label: 'Parent' },
  { type: 'staff', typeId: 3, label: 'Staff' },
  { type: 'school', typeId: 4, label: 'School' },
])

/** Whether a text is an ad hoc type. */
export const isAdHocType = (value: unknown): value is AdHocType => AD_HOC_TYPES.some((item) => item.type === value)

/** Who may see a saved report (`VisibleTo`). */
export const VISIBLE_TO_OPTIONS: readonly Option[] = Object.freeze([
  { value: '1', label: 'Private' },
  { value: '2', label: 'Available To Staff' },
])

/** Student types (`studentTypes`, a comma list). */
export const STUDENT_TYPE_FILTER_OPTIONS: readonly Option[] = Object.freeze([
  { value: 'S', label: 'Student' },
  { value: 'P', label: 'Prospect' },
  { value: 'A', label: 'Alumni' },
])

/** Gender (`gender`) of the student and parent reports. */
export const GENDER_OPTIONS: readonly Option[] = Object.freeze([
  { value: 'A', label: 'Any' },
  { value: 'F', label: 'Female' },
  { value: 'M', label: 'Male' },
])

/** Youngest or oldest child (`youngestOldest`) of the student report. */
export const YOUNGEST_OLDEST_OPTIONS: readonly Option[] = Object.freeze([
  { value: 'A', label: 'Any' },
  { value: 'Y', label: 'Youngest' },
  { value: 'O', label: 'Oldest' },
])

/** Active, inactive or both (`active`). */
export const ACTIVE_OPTIONS: readonly Option[] = Object.freeze([
  { value: 'A', label: 'Active' },
  { value: 'I', label: 'Inactive' },
  { value: 'B', label: 'Both' },
])

/** What a staff member teaches (`teaches`; the legacy page showed "HR" for homeroom and "N/A" for no filter). */
export const TEACHES_OPTIONS: readonly Option[] = Object.freeze([
  { value: 'H', label: 'Homeroom' },
  { value: 'C', label: 'Any Class' },
  { value: 'N', label: 'No Classes' },
  { value: 'A', label: 'N/A' },
])

/** Staff type (`type`). */
export const STAFF_TYPE_OPTIONS: readonly Option[] = Object.freeze([
  { value: 'A', label: 'Administrator' },
  { value: 'N', label: 'Non-Admin' },
  { value: 'B', label: 'Both' },
])

/** Religious status (`religiousStatus`). */
export const RELIGIOUS_STATUS_OPTIONS: readonly Option[] = Object.freeze([
  { value: 'R', label: 'Religious' },
  { value: 'L', label: 'Lay' },
  { value: 'B', label: 'Both' },
])

/** Relationship of a parent (`relationship`). */
export const RELATIONSHIP_OPTIONS: readonly Option[] = Object.freeze([
  { value: 'P', label: 'Primary' },
  { value: 'A', label: 'Associated' },
  { value: 'B', label: 'Both' },
])

/** Virtus compliance of a parent (`virtus`). */
export const VIRTUS_OPTIONS: readonly Option[] = Object.freeze([
  { value: 'B', label: 'Both' },
  { value: 'Y', label: 'Yes (Compliant)' },
  { value: 'N', label: 'No (Not Compliant)' },
])

/** School type (`schoolType`) of the school report. */
export const SCHOOL_TYPE_OPTIONS: readonly Option[] = Object.freeze([
  { value: 'B', label: 'Any' },
  { value: 'S', label: 'Catholic Schools' },
  { value: 'R', label: 'Religious Ed Programs' },
])

/** Customer status (`customerFilter`) of the school report. */
export const CUSTOMER_FILTER_OPTIONS: readonly Option[] = Object.freeze([
  { value: 'B', label: 'Any' },
  { value: 'C', label: 'OptionC Users Only' },
  { value: 'N', label: 'OptionC Non-Users Only' },
])

/** The choice filters each type uses, with their allowed values. */
const CHOICE_FILTERS: Record<AdHocType, readonly { field: keyof AdHocFormValues; options: readonly Option[] }[]> = {
  student: [{ field: 'gender', options: GENDER_OPTIONS }, { field: 'youngestOldest', options: YOUNGEST_OLDEST_OPTIONS }, { field: 'active', options: ACTIVE_OPTIONS }],
  parent: [{ field: 'gender', options: GENDER_OPTIONS }, { field: 'active', options: ACTIVE_OPTIONS }, { field: 'relationship', options: RELATIONSHIP_OPTIONS }, { field: 'virtus', options: VIRTUS_OPTIONS }],
  staff: [{ field: 'teaches', options: TEACHES_OPTIONS }, { field: 'staffType', options: STAFF_TYPE_OPTIONS }, { field: 'religiousStatus', options: RELIGIOUS_STATUS_OPTIONS }, { field: 'active', options: ACTIVE_OPTIONS }],
  school: [{ field: 'schoolType', options: SCHOOL_TYPE_OPTIONS }, { field: 'customerFilter', options: CUSTOMER_FILTER_OPTIONS }],
}

/** The fields a run checks (the filters of the type and the columns); a save checks every field. */
export const adHocRunFields = (type: AdHocType): (keyof AdHocFormValues)[] => [
  ...(type === 'school' ? [] : ['orgOrGroupId' as const]),
  ...(type === 'student' ? ['studentTypes' as const] : []),
  ...CHOICE_FILTERS[type].map((filter) => filter.field),
  'columns',
]

/** The filter and column messages that refuse a run of the type (empty when it may run). */
export const validateAdHocRun = (type: AdHocType, values: AdHocFormValues): string[] => {
  const messages: string[] = []
  if (type !== 'school' && values.orgOrGroupId.trim() === '') messages.push(AD_HOC_MESSAGES.schoolRequired)
  if (type === 'student' && values.studentTypes.length === 0) messages.push(AD_HOC_MESSAGES.studentTypesRequired)
  if (CHOICE_FILTERS[type].some((filter) => !filter.options.some((option) => option.value === values[filter.field]))) messages.push(AD_HOC_MESSAGES.filterInvalid)
  if (values.columns.length === 0) messages.push(AD_HOC_MESSAGES.columnsRequired)
  return messages
}

/** The schema of the ad hoc builder for one type: the run rules of the type plus the name, category and sharing of the saved report. */
export const adHocReportSchema = (type: AdHocType) =>
  z
    .object({
      name: z.string().trim().min(1, AD_HOC_MESSAGES.nameRequired).max(AD_HOC_FIELD_LIMITS.name, AD_HOC_MESSAGES.nameTooLong),
      description: z.string().trim().max(AD_HOC_FIELD_LIMITS.description, AD_HOC_MESSAGES.descriptionTooLong),
      category: z.string().min(1, AD_HOC_MESSAGES.categoryRequired),
      visibleTo: z.string().refine((value) => VISIBLE_TO_OPTIONS.some((option) => option.value === value), AD_HOC_MESSAGES.visibleToInvalid),
      columns: z.array(z.string()).min(1, AD_HOC_MESSAGES.columnsRequired),
      orgOrGroupId: z.string(),
      studentTypes: z.array(z.string()),
      groups: z.array(z.string()),
      religions: z.array(z.string()),
      gender: z.string(),
      youngestOldest: z.string(),
      active: z.string(),
      teaches: z.string(),
      staffType: z.string(),
      religiousStatus: z.string(),
      relationship: z.string(),
      virtus: z.string(),
      schoolType: z.string(),
      customerFilter: z.string(),
    })
    .superRefine((values, context) => {
      if (type !== 'school' && values.orgOrGroupId.trim() === '') context.addIssue({ code: 'custom', path: ['orgOrGroupId'], message: AD_HOC_MESSAGES.schoolRequired })
      if (type === 'student' && values.studentTypes.length === 0) context.addIssue({ code: 'custom', path: ['studentTypes'], message: AD_HOC_MESSAGES.studentTypesRequired })
      for (const filter of CHOICE_FILTERS[type]) {
        if (!filter.options.some((option) => option.value === values[filter.field])) context.addIssue({ code: 'custom', path: [filter.field], message: AD_HOC_MESSAGES.filterInvalid })
      }
    })

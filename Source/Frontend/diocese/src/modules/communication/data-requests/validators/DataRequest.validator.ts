import { z } from 'zod'
import { hasRichText } from '@app/utilities/hasRichText'
import { richTextLength } from '@app/utilities/richText'
import type { DataRequestTab, SubmissionFilter } from '../types/DataRequest.types'

/*
 * Form rules of the Data Request pages: a preview only. The legacy API checks little itself (a blank name, Inventory F sections 12 to 17) and
 * truncates or fails on longer text, so the limits mirror the legacy columns.
 */

/**
 * Column sizes of the legacy tables: Diocese.DataRequestCategories (name varchar(50); description varchar(max)), Diocese.DataRequest (name
 * varchar(100), description varchar(1000)) and Diocese.DataRequestSubmission (DispositionComment varchar(100)).
 */
export const DATA_REQUEST_FIELD_LIMITS = Object.freeze({ categoryName: 50, name: 100, description: 1000, dispositionComment: 100 } as const)

/** The legacy school type of a request the form may choose: `1` All Catholic Schools (the owner dropped Religious Ed, so `-1` all and `2` Religious Ed are not offered). */
export const CATHOLIC_SCHOOLS_TYPE = '1'

/** The legacy disposition type ids: 1 New (pending), 2 Accepted, 3 Rejected, 4 Withdrawn. */
export const DISPOSITION_TYPES = Object.freeze({ pending: 1, accepted: 2, rejected: 3, withdrawn: 4 } as const)

/** The tabs of the Data Requests page with their labels. */
export const DATA_REQUEST_TABS: readonly { key: DataRequestTab; id: string; label: string }[] = Object.freeze([
  { key: 'requests', id: 'tabRequests', label: 'Requests' },
  { key: 'categories', id: 'tabCategories', label: 'Categories' },
  { key: 'schools', id: 'tabSchoolStatus', label: 'School Status' },
  { key: 'archive', id: 'tabArchive', label: 'Archive' },
])

/** Whether a value is one of the tabs. */
export const isDataRequestTab = (value: unknown): value is DataRequestTab => DATA_REQUEST_TABS.some((tab) => tab.key === value)

/** The filters of the submissions table with their labels. */
export const SUBMISSION_FILTERS: readonly { value: SubmissionFilter; label: string }[] = Object.freeze([
  { value: 'all', label: 'All Schools' },
  { value: 'none', label: 'No Submission' },
  { value: 'pending', label: 'Pending' },
  { value: 'accepted', label: 'Accepted' },
  { value: 'rejected', label: 'Rejected' },
])

/** The texts of the form rules: Title Case sentences that name the field. */
export const DATA_REQUEST_MESSAGES = Object.freeze({
  categoryNameRequired: 'Category Name Is Required.',
  categoryNameTooLong: 'Category Name Cannot Exceed 50 Characters.',
  categoryDescriptionRequired: 'Description Is Required.',
  categoryDescriptionTooLong: 'Description Cannot Exceed 1000 Characters.',
  nameRequired: 'Request Name Is Required.',
  nameTooLong: 'Request Name Cannot Exceed 100 Characters.',
  categoryRequired: 'Category Is Required.',
  typeRequired: 'Type Of Data Requested Is Required.',
  schoolTypeRequired: 'Type Of Schools Is Required.',
  schoolTypeCatholicOnly: 'Type Of Schools Can Only Be All Catholic Schools.',
  dueDateRequired: 'Due Date Is Required.',
  dueDatePast: 'Due Date Cannot Be In The Past.',
  descriptionRequired: 'Description Is Required.',
  descriptionTooLong: 'Description Cannot Exceed 1000 Characters.',
  commentTooLong: 'Comment Cannot Exceed 100 Characters.',
} as const)

/** The schema of the category dialog: the name (50) and the rich-text description are required. */
export const categorySchema = z.object({
  name: z.string().trim().min(1, DATA_REQUEST_MESSAGES.categoryNameRequired).max(DATA_REQUEST_FIELD_LIMITS.categoryName, DATA_REQUEST_MESSAGES.categoryNameTooLong),
  description: z.string().trim().min(1, DATA_REQUEST_MESSAGES.categoryDescriptionRequired).refine(hasRichText, DATA_REQUEST_MESSAGES.categoryDescriptionRequired)
    .refine((html) => richTextLength(html) <= DATA_REQUEST_FIELD_LIMITS.description, DATA_REQUEST_MESSAGES.categoryDescriptionTooLong),
})

/**
 * The schema of the request form: name (100), category, type of data, type of schools (Catholic only), due date and description (1000) are
 * required. The due date is today or later (`today` is `yyyy-MM-dd`) in an add and in an edit alike (the date picker disables earlier days in both), except that an edit may keep the due date it already has when that is in the past (`savedDueDate`).
 */
export const dataRequestSchema = (today: string, savedDueDate = '') =>
  z
    .object({
      name: z.string().trim().min(1, DATA_REQUEST_MESSAGES.nameRequired).max(DATA_REQUEST_FIELD_LIMITS.name, DATA_REQUEST_MESSAGES.nameTooLong),
      categoryId: z.string().min(1, DATA_REQUEST_MESSAGES.categoryRequired),
      typeId: z.string().min(1, DATA_REQUEST_MESSAGES.typeRequired),
      schoolType: z.string().min(1, DATA_REQUEST_MESSAGES.schoolTypeRequired).refine((value) => value === '' || value === CATHOLIC_SCHOOLS_TYPE, DATA_REQUEST_MESSAGES.schoolTypeCatholicOnly),
      dueDate: z.string().min(1, DATA_REQUEST_MESSAGES.dueDateRequired),
      description: z.string().trim().min(1, DATA_REQUEST_MESSAGES.descriptionRequired).max(DATA_REQUEST_FIELD_LIMITS.description, DATA_REQUEST_MESSAGES.descriptionTooLong),
      isMandatory: z.boolean(),
    })
    .refine((values) => values.dueDate === '' || values.dueDate >= today || values.dueDate === savedDueDate, { message: DATA_REQUEST_MESSAGES.dueDatePast, path: ['dueDate'] })

/** The schema of the accept / reject dialog: the comment may be empty and holds up to 100 characters. */
export const dispositionSchema = z.object({
  comment: z.string().trim().max(DATA_REQUEST_FIELD_LIMITS.dispositionComment, DATA_REQUEST_MESSAGES.commentTooLong),
})

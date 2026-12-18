import { z } from 'zod'
import { megabytesToBytes } from '@app/utilities/fileSize'

/*
 * Form rules of the File Library screens: a preview only. The legacy `FileLibrary/SaveFile` checks almost nothing itself (Inventory E,
 * section 5: no size, type or length check, the title and file name silently cut to the column sizes), so these limits are the only
 * guard the person sees; the legacy procedures and the Diocese API forwarder stay authoritative.
 */

/** Column sizes of dbo.FileUploads as the legacy procedures write them: title varchar(50), description varchar(2000). */
export const FILE_LIBRARY_FIELD_LIMITS = Object.freeze({ title: 50, description: 2000 } as const)

/**
 * The files the library accepts (owner rule for this page): the listed types, one file of at most 5 MB, a name of at most 90 characters
 * without spaces (the upload adds a 9-character unique suffix and the stored name must fit FilePath varchar(100); the Diocese API checks 100).
 */
export const FILE_LIBRARY_FILE_LIMITS = Object.freeze({
  maxSizeMb: 5,
  maxNameLength: 90,
  extensions: ['pdf', 'doc', 'docx', 'xls', 'xlsx', 'ppt', 'pptx', 'txt', 'csv', 'jpg', 'jpeg', 'png', 'gif'],
} as const)

/** The image types the preview shows inline; every other type is offered as a download. */
export const FILE_LIBRARY_IMAGE_EXTENSIONS: readonly string[] = Object.freeze(['jpg', 'jpeg', 'png', 'gif'])

/** The texts of the form rules: Title Case sentences that name the field. */
export const FILE_LIBRARY_MESSAGES = Object.freeze({
  fileRequired: 'File Is Required.',
  fileType: 'File Must Be A PDF, Word, Excel, PowerPoint, Text, CSV Or Image File.',
  fileTooLarge: 'File Must Be 5 MB Or Smaller.',
  fileNameTooLong: 'File Name Must Be At Most 90 Characters.',
  titleRequired: 'Title Is Required.',
  titleTooLong: 'Title Must Be At Most 50 Characters.',
  descriptionTooLong: 'Description Must Be At Most 2000 Characters.',
  startDateRequired: 'Start Date Is Required.',
  startDateInPast: 'Start Date Must Be Today Or Later.',
  endDateRequired: 'End Date Is Required.',
  endDateBeforeStart: 'End Date Cannot Be Before Start Date.',
  targetSchoolsRequired: 'Target Schools Is Required.',
  targetAudienceRequired: 'Target Audience Is Required.',
} as const)

/** The extension of a file name, lower case (`''` when it has none). */
const extensionOf = (name: string): string => {
  const dot = name.lastIndexOf('.')
  return dot < 0 ? '' : name.slice(dot + 1).toLowerCase()
}

/** Whether a stored file name is an image the preview can show inline. */
export const isPreviewableImage = (fileName: string): boolean => FILE_LIBRARY_IMAGE_EXTENSIONS.includes(extensionOf(fileName))

/** The message that refuses a file (type not in the list, a name too long once its spaces are dropped, or larger than 5 MB), or `undefined` when it is acceptable. */
export const validateLibraryFile = (file: File): string | undefined => {
  if (!(FILE_LIBRARY_FILE_LIMITS.extensions as readonly string[]).includes(extensionOf(file.name))) return FILE_LIBRARY_MESSAGES.fileType
  if (file.name.replace(/\s/g, '').length > FILE_LIBRARY_FILE_LIMITS.maxNameLength) return FILE_LIBRARY_MESSAGES.fileNameTooLong
  return file.size > megabytesToBytes(FILE_LIBRARY_FILE_LIMITS.maxSizeMb) ? FILE_LIBRARY_MESSAGES.fileTooLarge : undefined
}

/**
 * The schema of the file form. An add needs one acceptable file. The start date is from `today` on in an add and in an edit alike (the date picker disables earlier
 * days in both), except that an edit may keep the start date it already has when that is in the past (`savedStartDate`). An edit keeps its stored file (the legacy
 * save cannot replace it). The end date is not before the start.
 */
export const fileLibrarySchema = (isNew: boolean, today: string, savedStartDate = '') =>
  z
    .object({
      files: z.array(z.instanceof(File)),
      title: z.string().trim().min(1, FILE_LIBRARY_MESSAGES.titleRequired).max(FILE_LIBRARY_FIELD_LIMITS.title, FILE_LIBRARY_MESSAGES.titleTooLong),
      description: z.string().trim().max(FILE_LIBRARY_FIELD_LIMITS.description, FILE_LIBRARY_MESSAGES.descriptionTooLong),
      startDate: z.string().min(1, FILE_LIBRARY_MESSAGES.startDateRequired),
      endDate: z.string().min(1, FILE_LIBRARY_MESSAGES.endDateRequired),
      targetSchools: z.string().min(1, FILE_LIBRARY_MESSAGES.targetSchoolsRequired),
      targetAudience: z.string().min(1, FILE_LIBRARY_MESSAGES.targetAudienceRequired),
      isAvailable: z.boolean(),
    })
    .superRefine((values, context) => {
      if (isNew) {
        const file = values.files[0]
        const problem = file ? validateLibraryFile(file) : FILE_LIBRARY_MESSAGES.fileRequired
        if (problem) context.addIssue({ code: 'custom', message: problem, path: ['files'] })
      }
      // Add and edit alike: no start date before today, except the date an edit already has.
      if (values.startDate !== '' && values.startDate < today && values.startDate !== savedStartDate) context.addIssue({ code: 'custom', message: FILE_LIBRARY_MESSAGES.startDateInPast, path: ['startDate'] })
      if (values.startDate !== '' && values.endDate !== '' && values.endDate < values.startDate) {
        context.addIssue({ code: 'custom', message: FILE_LIBRARY_MESSAGES.endDateBeforeStart, path: ['endDate'] })
      }
    })

/** The Available filter of the list (`''` every file). */
export const FILE_LIBRARY_AVAILABLE_OPTIONS = Object.freeze([
  { value: 'yes', label: 'Available' },
  { value: 'no', label: 'Not Available' },
] as const)

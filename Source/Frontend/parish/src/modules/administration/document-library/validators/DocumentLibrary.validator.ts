import { z } from 'zod'
import { megabytesToBytes } from '@app/utilities/fileSize'

/** The column sizes of Parish.DocumentCategory and Parish.Document (script 909) and the limits of `DocumentLimits`; the API validators are authoritative. */
export const DOCUMENT_FIELD_LIMITS = Object.freeze({
  categoryName: 100,
  categoryDescription: 250,
  categorySortOrderMin: 0,
  categorySortOrderMax: 999,
  categorySortOrderText: 3,
  title: 150,
  description: 500,
  linkUrl: 500,
  keywords: 300,
  tagText: 50,
  fileName: 260,
  maxFeatured: 4,
} as const)

/** The access modes of a document (`DocumentLimits.AccessMode*`): View Only, View And Download, Link. */
export const DOCUMENT_ACCESS_MODE = Object.freeze({ viewOnly: '1', viewAndDownload: '2', link: '3' } as const)

/** The statuses of a document (`DocumentLimits.Status*`). */
export const DOCUMENT_STATUS = Object.freeze({ draft: 1, published: 2 } as const)

/** The file rules of the API (`DocumentLimits`): at most 10 MB; a View Only document takes PDF, JPG or PNG, a View And Download document also Word and Excel files. */
export const DOCUMENT_FILE_LIMITS = Object.freeze({
  maxSizeMb: 10,
  viewOnlyExtensions: ['pdf', 'jpg', 'jpeg', 'png'],
  viewAndDownloadExtensions: ['pdf', 'docx', 'xlsx', 'doc', 'xls', 'jpg', 'jpeg', 'png'],
} as const)

/** The texts of the form rules (the same as `ParishMessageCatalog` where the API has one). */
export const DOCUMENT_MESSAGES = Object.freeze({
  categoryNameRequired: 'Category Name Is Required.',
  categoryNameTooLong: 'Category Name Must Be 100 Characters Or Fewer.',
  categoryDescriptionTooLong: 'Description Must Be 250 Characters Or Fewer.',
  sortOrderRequired: 'Display Order Is Required.',
  sortOrderInvalid: 'Display Order Must Be Between 0 And 999.',
  categoryRequired: 'Category Is Required.',
  titleRequired: 'Title Is Required.',
  titleTooLong: 'Title Must Be 150 Characters Or Fewer.',
  descriptionTooLong: 'Description Must Be 500 Characters Or Fewer.',
  accessModeRequired: 'Access Mode Is Required.',
  linkRequired: 'Link Is Required.',
  linkTooLong: 'Link Must Be 500 Characters Or Fewer.',
  linkInvalid: 'The Link Must Start With / For A Portal Page Or With https:// For Another Site.',
  keywordsTooLong: 'Keywords Must Be 300 Characters Or Fewer.',
  tagTooLong: 'Tag Must Be 50 Characters Or Fewer.',
  tagDateWithoutTag: 'Enter A Tag Before Its Show Until Date.',
  expireBeforePublish: 'Expire On Must Be On Or After Publish From.',
  fileRequired: 'File Is Required.',
  fileTooLarge: 'The File Must Be 10 MB Or Smaller.',
  fileNameTooLong: 'The File Name Must Be 260 Characters Or Fewer.',
  fileTypeNotAllowed: 'Choose A PDF, DOCX, XLSX, DOC, XLS, JPG Or PNG File.',
  viewOnlyFileTypeNotAllowed: 'A View Only Document Accepts Only PDF, JPG Or PNG Files.',
  languageRequired: 'Language Is Required.',
  statusRequired: 'Status Is Required.',
} as const)

/** Whole numbers only (the display order). */
const WHOLE_NUMBER = /^\d+$/

/** The extensions an access mode accepts (none for a Link document). */
export const documentFileExtensions = (accessMode: string): readonly string[] =>
  accessMode === DOCUMENT_ACCESS_MODE.viewOnly ? DOCUMENT_FILE_LIMITS.viewOnlyExtensions : accessMode === DOCUMENT_ACCESS_MODE.viewAndDownload ? DOCUMENT_FILE_LIMITS.viewAndDownloadExtensions : []

/** The size, name and type rules of a chosen file for an access mode; the message of the first broken rule, or undefined. */
export const validateDocumentFile = (file: File, accessMode: string): string | undefined => {
  const extension = file.name.includes('.') ? file.name.slice(file.name.lastIndexOf('.') + 1).toLowerCase() : ''
  if (file.size > megabytesToBytes(DOCUMENT_FILE_LIMITS.maxSizeMb)) return DOCUMENT_MESSAGES.fileTooLarge
  if (file.name.length > DOCUMENT_FIELD_LIMITS.fileName) return DOCUMENT_MESSAGES.fileNameTooLong
  if (!(DOCUMENT_FILE_LIMITS.viewAndDownloadExtensions as readonly string[]).includes(extension)) return DOCUMENT_MESSAGES.fileTypeNotAllowed
  if (accessMode === DOCUMENT_ACCESS_MODE.viewOnly && !(DOCUMENT_FILE_LIMITS.viewOnlyExtensions as readonly string[]).includes(extension)) return DOCUMENT_MESSAGES.viewOnlyFileTypeNotAllowed
  return undefined
}

/** True when a link goes to a portal page (`/...` but not `//...`) or to an https address. */
export const isAllowedDocumentLink = (link: string): boolean => {
  if (link.startsWith('/')) return !link.startsWith('//')
  if (!link.toLowerCase().startsWith('https://')) return false
  try {
    return new URL(link).protocol === 'https:'
  } catch {
    return false
  }
}

/** True for a link to a page of this portal (opened inside the app). */
export const isPortalDocumentLink = (link: string): boolean => link.startsWith('/') && !link.startsWith('//')

/** The schema of the category dialog (`DocumentCategoryDTOValidator`). */
export const documentCategorySchema = z
  .object({
    name: z.string().trim().min(1, DOCUMENT_MESSAGES.categoryNameRequired).max(DOCUMENT_FIELD_LIMITS.categoryName, DOCUMENT_MESSAGES.categoryNameTooLong),
    description: z.string().trim().max(DOCUMENT_FIELD_LIMITS.categoryDescription, DOCUMENT_MESSAGES.categoryDescriptionTooLong),
    sortOrder: z.string().trim().min(1, DOCUMENT_MESSAGES.sortOrderRequired),
    isActive: z.boolean(),
  })
  .superRefine((v, ctx) => {
    const text = v.sortOrder.trim()
    if (text === '') return
    if (!WHOLE_NUMBER.test(text) || text.length > DOCUMENT_FIELD_LIMITS.categorySortOrderText) ctx.addIssue({ code: 'custom', path: ['sortOrder'], message: DOCUMENT_MESSAGES.sortOrderInvalid })
  })

/**
 * The schema of the document form (`DocumentDTOValidator` / `DocumentUpdateDTOValidator`): a Link document needs a portal or https link and no file; a View Only or
 * View And Download document needs a file on an add (and on an edit when it has none stored yet), with its language. `isNew` adds the status; `hasFiles` is the
 * stored files of an edited document. The server checks every rule again, the featured limit and the files against the access mode included.
 */
export const documentSchema = (isNew: boolean, hasFiles: boolean) =>
  z
    .object({
      categoryId: z.string().min(1, DOCUMENT_MESSAGES.categoryRequired),
      title: z.string().trim().min(1, DOCUMENT_MESSAGES.titleRequired).max(DOCUMENT_FIELD_LIMITS.title, DOCUMENT_MESSAGES.titleTooLong),
      description: z.string().trim().max(DOCUMENT_FIELD_LIMITS.description, DOCUMENT_MESSAGES.descriptionTooLong),
      accessMode: z.string().min(1, DOCUMENT_MESSAGES.accessModeRequired),
      linkUrl: z.string().trim().max(DOCUMENT_FIELD_LIMITS.linkUrl, DOCUMENT_MESSAGES.linkTooLong),
      keywords: z.string().trim().max(DOCUMENT_FIELD_LIMITS.keywords, DOCUMENT_MESSAGES.keywordsTooLong),
      tagText: z.string().trim().max(DOCUMENT_FIELD_LIMITS.tagText, DOCUMENT_MESSAGES.tagTooLong),
      tagDate: z.string(),
      isFeatured: z.boolean(),
      publishFrom: z.string(),
      expireOn: z.string(),
      showDescription: z.boolean(),
      showFileType: z.boolean(),
      showFileSize: z.boolean(),
      showUpdatedDate: z.boolean(),
      showLanguage: z.boolean(),
      showUploadedBy: z.boolean(),
      showTag: z.boolean(),
      languageId: z.string(),
      file: z.array(z.instanceof(File)),
      status: z.string(),
    })
    .superRefine((v, ctx) => {
      const isLink = v.accessMode === DOCUMENT_ACCESS_MODE.link
      const usesFile = v.accessMode === DOCUMENT_ACCESS_MODE.viewOnly || v.accessMode === DOCUMENT_ACCESS_MODE.viewAndDownload
      const link = v.linkUrl.trim()
      if (isLink && link === '') ctx.addIssue({ code: 'custom', path: ['linkUrl'], message: DOCUMENT_MESSAGES.linkRequired })
      if (isLink && link !== '' && !isAllowedDocumentLink(link)) ctx.addIssue({ code: 'custom', path: ['linkUrl'], message: DOCUMENT_MESSAGES.linkInvalid })
      if (v.tagDate !== '' && v.tagText.trim() === '') ctx.addIssue({ code: 'custom', path: ['tagDate'], message: DOCUMENT_MESSAGES.tagDateWithoutTag })
      if (v.publishFrom !== '' && v.expireOn !== '' && v.expireOn < v.publishFrom) ctx.addIssue({ code: 'custom', path: ['expireOn'], message: DOCUMENT_MESSAGES.expireBeforePublish })
      if (usesFile && v.file.length === 0 && (isNew || !hasFiles)) ctx.addIssue({ code: 'custom', path: ['file'], message: DOCUMENT_MESSAGES.fileRequired })
      const file = usesFile ? v.file[0] : undefined
      const fileError = file ? validateDocumentFile(file, v.accessMode) : undefined
      if (fileError) ctx.addIssue({ code: 'custom', path: ['file'], message: fileError })
      if (file && v.languageId === '') ctx.addIssue({ code: 'custom', path: ['languageId'], message: DOCUMENT_MESSAGES.languageRequired })
      if (isNew && v.status === '') ctx.addIssue({ code: 'custom', path: ['status'], message: DOCUMENT_MESSAGES.statusRequired })
    })

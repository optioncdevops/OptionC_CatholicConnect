import { z } from 'zod'
import { shiftIsoDate } from '@app/utilities/dateFormat'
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
  maxAudienceFamilies: 500,
  maxMappedFields: 200,
} as const)

/** The access modes of a document (`DocumentLimits.AccessMode*`): View Only, View And Download, Link, Online Form. */
export const DOCUMENT_ACCESS_MODE = Object.freeze({ viewOnly: '1', viewAndDownload: '2', link: '3', onlineForm: '4' } as const)

/** Who sees a document (`DocumentLimits.Audience*`): every parishioner or only the chosen families. */
export const DOCUMENT_AUDIENCE = Object.freeze({ allParishioners: '1', selectedFamilies: '2' } as const)

/** The field types of an online form (`DocumentFormLimits.Field*`). */
export const DOCUMENT_FORM_FIELD_TYPE = Object.freeze({
  text: 1, longText: 2, number: 3, date: 4, email: 5, phone: 6, singleChoice: 7, multipleChoice: 8, yesNo: 9,
} as const)

/** The limits of an online form (`DocumentFormLimits`); the API validator is authoritative. */
export const DOCUMENT_FORM_LIMITS = Object.freeze({
  maxActiveFields: 40,
  maxFieldRows: 80,
  label: 150,
  helpText: 300,
  optionsMin: 2,
  optionsMax: 20,
  option: 100,
} as const)

/** The statuses of a form submission (`DocumentFormLimits.Status*`). */
export const DOCUMENT_SUBMISSION_STATUS = Object.freeze({ new: 1, reviewed: 2 } as const)

/** The statuses of a document (`DocumentLimits.Status*`). */
export const DOCUMENT_STATUS = Object.freeze({ draft: 1, published: 2 } as const)

/** Where a Link document goes: a page of this portal (chosen from `GetDocumentPortalPages`) or an https address. */
export const DOCUMENT_LINK_TYPE = Object.freeze({ portal: 'portal', web: 'web' } as const)

/** The activity types of a document (`DocumentLimits.Activity*`). */
export const DOCUMENT_ACTIVITY_TYPE = Object.freeze({ preview: 1, download: 2 } as const)

/** The period of the Document Activity report (`DocumentLimits.ReportMaxDays`): at most 366 days; the page starts with the last 30 days. */
export const DOCUMENT_REPORT_LIMITS = Object.freeze({ maxDays: 366, defaultDays: 30 } as const)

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
  linkTypeRequired: 'Link To Is Required.',
  portalPageRequired: 'Portal Page Is Required.',
  webAddressRequired: 'Web Address Is Required.',
  linkPageInvalid: 'Choose A Portal Page From The List Or Enter An https:// Address.',
  keywordsTooLong: 'Keywords Must Be 300 Characters Or Fewer.',
  tagTooLong: 'Tag Must Be 50 Characters Or Fewer.',
  tagDateWithoutTag: 'Enter A Tag Before Its Show Until Date.',
  remindDueNeedsTagDate: 'Enter A Tag And Its Show Until Date Before Turning On The Due Date Reminder.',
  expireBeforePublish: 'Expire On Must Be On Or After Publish From.',
  fileRequired: 'File Is Required.',
  fileTooLarge: 'The File Must Be 10 MB Or Smaller.',
  fileNameTooLong: 'The File Name Must Be 260 Characters Or Fewer.',
  fileTypeNotAllowed: 'Choose A PDF, DOCX, XLSX, DOC, XLS, JPG Or PNG File.',
  viewOnlyFileTypeNotAllowed: 'A View Only Document Accepts Only PDF, JPG Or PNG Files.',
  languageRequired: 'Language Is Required.',
  statusRequired: 'Status Is Required.',
  reportStartRequired: 'Start Date Is Required.',
  reportEndRequired: 'End Date Is Required.',
  reportEndBeforeStart: 'End Date Must Be On Or After Start Date.',
  reportRangeTooLong: 'The Period Must Be 366 Days Or Shorter.',
  audienceRequired: 'Choose Who Can See The Document.',
  familiesRequired: 'Choose At Least One Family.',
  familiesTooMany: 'Choose At Most 500 Families.',
  personalizedNeedsPdf: 'A Personalized Document Accepts Only PDF Files.',
  fieldMapTooMany: 'A Field Map Can Fill At Most 200 Fields.',
  formLabelRequired: 'Field Label Is Required.',
  formLabelTooLong: 'Field Label Must Be 150 Characters Or Fewer.',
  formFieldTypeRequired: 'Field Type Is Required.',
  formOptionsRequired: 'A Choice Field Needs 2 To 20 Options.',
  formOptionInvalid: 'Each Option Must Be 1 To 100 Characters.',
  formOptionsDuplicate: 'The Options Of A Field Must Be Different.',
  formHelpTextTooLong: 'Help Text Must Be 300 Characters Or Fewer.',
  formFieldRowsTooMany: 'A Form Can Send At Most 80 Fields.',
  formFieldsTooMany: 'A Form Can Have At Most 40 Active Fields.',
} as const)

/** Whole numbers only (the display order). */
const WHOLE_NUMBER = /^\d+$/

/** The extension of a personalised document's file: only a PDF can be pre-filled. */
const PDF_EXTENSION = 'pdf'

/** The extensions an access mode accepts (none for a Link or an Online Form document; only PDF for a personalised one). */
export const documentFileExtensions = (accessMode: string, isPersonalised = false): readonly string[] =>
  accessMode !== DOCUMENT_ACCESS_MODE.viewOnly && accessMode !== DOCUMENT_ACCESS_MODE.viewAndDownload ? []
    : isPersonalised ? [PDF_EXTENSION]
      : accessMode === DOCUMENT_ACCESS_MODE.viewOnly ? DOCUMENT_FILE_LIMITS.viewOnlyExtensions : DOCUMENT_FILE_LIMITS.viewAndDownloadExtensions

/** The lower-case extension of a file name or a stored extension (`.pdf`, `pdf`, `form.PDF`), `''` when it has none. */
const extensionOf = (name: string): string => (name.includes('.') ? name.slice(name.lastIndexOf('.') + 1).toLowerCase() : name.toLowerCase())

/** True for a PDF file (the stored extension of a document file): only a PDF of a personalised document has fields to map. */
export const isPdfExtension = (extension: string): boolean => extensionOf(extension) === PDF_EXTENSION

/** True for a choice field type (Single Choice, Multiple Choice): only those carry options. */
export const isChoiceFormFieldType = (fieldType: string): boolean =>
  fieldType === String(DOCUMENT_FORM_FIELD_TYPE.singleChoice) || fieldType === String(DOCUMENT_FORM_FIELD_TYPE.multipleChoice)

/** The size, name and type rules of a chosen file for an access mode; the message of the first broken rule, or undefined. */
export const validateDocumentFile = (file: File, accessMode: string): string | undefined => {
  const extension = file.name.includes('.') ? extensionOf(file.name) : ''
  if (file.size > megabytesToBytes(DOCUMENT_FILE_LIMITS.maxSizeMb)) return DOCUMENT_MESSAGES.fileTooLarge
  if (file.name.length > DOCUMENT_FIELD_LIMITS.fileName) return DOCUMENT_MESSAGES.fileNameTooLong
  if (!(DOCUMENT_FILE_LIMITS.viewAndDownloadExtensions as readonly string[]).includes(extension)) return DOCUMENT_MESSAGES.fileTypeNotAllowed
  if (accessMode === DOCUMENT_ACCESS_MODE.viewOnly && !(DOCUMENT_FILE_LIMITS.viewOnlyExtensions as readonly string[]).includes(extension)) return DOCUMENT_MESSAGES.viewOnlyFileTypeNotAllowed
  return undefined
}

/** True for an https address (the Web Address of a Link document; a portal page is chosen from the list instead). */
export const isHttpsDocumentLink = (link: string): boolean => {
  if (!link.toLowerCase().startsWith('https://')) return false
  try {
    return new URL(link).protocol === 'https:'
  } catch {
    return false
  }
}

/** True for a link to a page of this portal (`/...` but not `//...`): an edited Link document with one starts on Portal Page. */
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
 * The schema of the document form (`DocumentDTOValidator` / `DocumentUpdateDTOValidator`): a Link document needs a portal page from the list or an https web address
 * and no file; the due date reminder needs a tag and its date; a View Only or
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
      linkType: z.string(),
      portalPath: z.string(),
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
      remindDue: z.boolean(),
      languageId: z.string(),
      file: z.array(z.instanceof(File)),
      status: z.string(),
      notifyParishioners: z.boolean(),
      audience: z.string().min(1, DOCUMENT_MESSAGES.audienceRequired),
      families: z.array(z.object({ id: z.number(), code: z.string(), name: z.string() })),
      isPersonalised: z.boolean(),
    })
    .superRefine((v, ctx) => {
      const isLink = v.accessMode === DOCUMENT_ACCESS_MODE.link
      const usesFile = v.accessMode === DOCUMENT_ACCESS_MODE.viewOnly || v.accessMode === DOCUMENT_ACCESS_MODE.viewAndDownload
      const link = v.linkUrl.trim()
      if (isLink && v.linkType === '') ctx.addIssue({ code: 'custom', path: ['linkType'], message: DOCUMENT_MESSAGES.linkTypeRequired })
      if (isLink && v.linkType === DOCUMENT_LINK_TYPE.portal && v.portalPath === '') ctx.addIssue({ code: 'custom', path: ['portalPath'], message: DOCUMENT_MESSAGES.portalPageRequired })
      if (isLink && v.linkType === DOCUMENT_LINK_TYPE.web && link === '') ctx.addIssue({ code: 'custom', path: ['linkUrl'], message: DOCUMENT_MESSAGES.webAddressRequired })
      if (isLink && v.linkType === DOCUMENT_LINK_TYPE.web && link !== '' && !isHttpsDocumentLink(link)) ctx.addIssue({ code: 'custom', path: ['linkUrl'], message: DOCUMENT_MESSAGES.linkPageInvalid })
      if (v.tagDate !== '' && v.tagText.trim() === '') ctx.addIssue({ code: 'custom', path: ['tagDate'], message: DOCUMENT_MESSAGES.tagDateWithoutTag })
      if (v.remindDue && (v.tagText.trim() === '' || v.tagDate === '')) ctx.addIssue({ code: 'custom', path: ['remindDue'], message: DOCUMENT_MESSAGES.remindDueNeedsTagDate })
      if (v.publishFrom !== '' && v.expireOn !== '' && v.expireOn < v.publishFrom) ctx.addIssue({ code: 'custom', path: ['expireOn'], message: DOCUMENT_MESSAGES.expireBeforePublish })
      if (usesFile && v.file.length === 0 && (isNew || !hasFiles)) ctx.addIssue({ code: 'custom', path: ['file'], message: DOCUMENT_MESSAGES.fileRequired })
      const file = usesFile ? v.file[0] : undefined
      const fileError = file ? validateDocumentFile(file, v.accessMode) : undefined
      if (fileError) ctx.addIssue({ code: 'custom', path: ['file'], message: fileError })
      if (file && v.languageId === '') ctx.addIssue({ code: 'custom', path: ['languageId'], message: DOCUMENT_MESSAGES.languageRequired })
      if (file && !fileError && v.isPersonalised && extensionOf(file.name) !== PDF_EXTENSION) ctx.addIssue({ code: 'custom', path: ['file'], message: DOCUMENT_MESSAGES.personalizedNeedsPdf })
      if (v.audience === DOCUMENT_AUDIENCE.selectedFamilies && v.families.length === 0) ctx.addIssue({ code: 'custom', path: ['families'], message: DOCUMENT_MESSAGES.familiesRequired })
      if (v.audience === DOCUMENT_AUDIENCE.selectedFamilies && v.families.length > DOCUMENT_FIELD_LIMITS.maxAudienceFamilies) ctx.addIssue({ code: 'custom', path: ['families'], message: DOCUMENT_MESSAGES.familiesTooMany })
      if (isNew && v.status === '') ctx.addIssue({ code: 'custom', path: ['status'], message: DOCUMENT_MESSAGES.statusRequired })
    })

/**
 * The schema of the Document Activity report filters (`DocumentActivityReportQueryDTOValidator`): both days are required, the end is on or after the start and the
 * period is at most 366 days (the end before the start plus 366 days).
 */
export const documentReportSchema = z
  .object({
    startDate: z.string().min(1, DOCUMENT_MESSAGES.reportStartRequired),
    endDate: z.string().min(1, DOCUMENT_MESSAGES.reportEndRequired),
    categoryId: z.string(),
  })
  .superRefine((v, ctx) => {
    if (v.startDate === '' || v.endDate === '') return
    if (v.endDate < v.startDate) ctx.addIssue({ code: 'custom', path: ['endDate'], message: DOCUMENT_MESSAGES.reportEndBeforeStart })
    else if (v.endDate >= shiftIsoDate(v.startDate, 0, DOCUMENT_REPORT_LIMITS.maxDays)) ctx.addIssue({ code: 'custom', path: ['endDate'], message: DOCUMENT_MESSAGES.reportRangeTooLong })
  })

/** The schema of Map Fields (`DocumentFieldMapDTOValidator`): at most 200 mapped fields; each PDF field appears once, so a field is never mapped twice. */
export const documentFieldMapSchema = z
  .object({ rows: z.array(z.object({ fieldName: z.string(), dataKey: z.string() })) })
  .superRefine((v, ctx) => {
    if (v.rows.filter((row) => row.dataKey !== '').length > DOCUMENT_FIELD_LIMITS.maxMappedFields) ctx.addIssue({ code: 'custom', path: ['rows'], message: DOCUMENT_MESSAGES.fieldMapTooMany })
  })

/**
 * The schema of the field dialog of the form editor (`DocumentFormFieldDTOValidator`): the label, the type, the help text and, for a choice field, 2 to 20
 * different options of 1 to 100 characters (letter case ignored when comparing). The options of any other type are not sent.
 */
export const documentFormFieldSchema = z
  .object({
    label: z.string().trim().min(1, DOCUMENT_MESSAGES.formLabelRequired).max(DOCUMENT_FORM_LIMITS.label, DOCUMENT_MESSAGES.formLabelTooLong),
    fieldType: z.string().min(1, DOCUMENT_MESSAGES.formFieldTypeRequired),
    isRequired: z.boolean(),
    isActive: z.boolean(),
    helpText: z.string().trim().max(DOCUMENT_FORM_LIMITS.helpText, DOCUMENT_MESSAGES.formHelpTextTooLong),
    options: z.array(z.object({ text: z.string() })),
  })
  .superRefine((v, ctx) => {
    if (!isChoiceFormFieldType(v.fieldType)) return
    if (v.options.length < DOCUMENT_FORM_LIMITS.optionsMin || v.options.length > DOCUMENT_FORM_LIMITS.optionsMax) ctx.addIssue({ code: 'custom', path: ['options'], message: DOCUMENT_MESSAGES.formOptionsRequired })
    const seen = new Set<string>()
    v.options.forEach((option, index) => {
      const text = option.text.trim()
      if (text === '' || text.length > DOCUMENT_FORM_LIMITS.option) ctx.addIssue({ code: 'custom', path: ['options', index, 'text'], message: DOCUMENT_MESSAGES.formOptionInvalid })
      else if (seen.has(text.toLowerCase())) ctx.addIssue({ code: 'custom', path: ['options', index, 'text'], message: DOCUMENT_MESSAGES.formOptionsDuplicate })
      seen.add(text.toLowerCase())
    })
  })

/** The schema of the form editor (`DocumentFormDTOValidator`): at most 80 field rows and at most 40 active fields; each field was checked by its dialog. */
export const documentFormBuilderSchema = z
  .object({
    fields: z.array(z.object({
      fieldId: z.number().optional(),
      hasAnswers: z.boolean(),
      label: z.string(),
      fieldType: z.string(),
      isRequired: z.boolean(),
      isActive: z.boolean(),
      helpText: z.string(),
      options: z.array(z.object({ text: z.string() })),
    })),
  })
  .superRefine((v, ctx) => {
    if (v.fields.length > DOCUMENT_FORM_LIMITS.maxFieldRows) ctx.addIssue({ code: 'custom', path: ['fields'], message: DOCUMENT_MESSAGES.formFieldRowsTooMany })
    else if (v.fields.filter((field) => field.isActive).length > DOCUMENT_FORM_LIMITS.maxActiveFields) ctx.addIssue({ code: 'custom', path: ['fields'], message: DOCUMENT_MESSAGES.formFieldsTooMany })
  })

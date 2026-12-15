import type { PageQuery } from '@app/api/unwrapEnvelope'

/** An id and a name of a lookup list (a category, a language, an access mode, a status; `LookupResult`). */
export interface DocumentLookup {
  id: number
  name: string
}

/** One row of the categories grid (`DocumentCategoryResult`). */
export interface DocumentCategoryRow {
  id: number
  name: string
  description: string | null
  sortOrder: number
  isActive: boolean
  documentCount: number
}

/** The query of the categories grid: the page and an optional status (true active, false inactive). */
export interface DocumentCategoryQuery extends PageQuery {
  isActive?: boolean
}

/** The values of the category dialog. */
export interface DocumentCategoryFormValues {
  name: string
  description: string
  sortOrder: string
  isActive: boolean
}

/** The JSON body of `SaveDocumentCategory` (no id) and `UpdateDocumentCategory` (with the id). */
export interface DocumentCategoryInput {
  id?: number
  name: string
  description?: string
  sortOrder: number
  isActive: boolean
}

/**
 * The lists of the library (`DocumentLibraryOptionsResult`): the active categories, the languages, the access modes, the statuses, the audiences (All Parishioners,
 * Selected Families) and the field types of an online form.
 */
export interface DocumentLibraryOptions {
  categories: DocumentLookup[]
  languages: DocumentLookup[]
  accessModes: DocumentLookup[]
  statuses: DocumentLookup[]
  audiences: DocumentLookup[]
  formFieldTypes: DocumentLookup[]
}

/** The columns every document answer has (`DocumentBaseResult`). */
export interface DocumentBase {
  id: number
  title: string
  categoryId: number
  categoryName: string
  accessMode: number
  status: number
  isFeatured: boolean
  publishFrom: string | null
  expireOn: string | null
  viewCount: number
  downloadCount: number
  updatedAt: string
  /** 1 All Parishioners, 2 Selected Families. */
  audience: number
  /** True when a PDF file is pre-filled with the parishioner's own details. */
  isPersonalised: boolean
  /** The submissions of an Online Form document (0 for any other). */
  submissionCount: number
}

/** One row of the documents grid (`DocumentListResult`): the language names as one comma text. */
export interface LibraryDocumentRow extends DocumentBase {
  languages: string | null
  fileCount: number
}

/** One stored file of a document, one per language (`DocumentFileResult`). */
export interface LibraryDocumentFile {
  id: number
  languageId: number
  languageName: string
  originalFileName: string
  fileExtension: string
  sizeBytes: number
  createdAt: string
}

/** One document with its files (`DocumentResult`). */
export interface LibraryDocument extends DocumentBase {
  description: string | null
  linkUrl: string | null
  keywords: string | null
  tagText: string | null
  tagDate: string | null
  showDescription: boolean
  showFileType: boolean
  showFileSize: boolean
  showUpdatedDate: boolean
  showLanguage: boolean
  showUploadedBy: boolean
  showTag: boolean
  /** True when parishioners get a reminder before the tag date. */
  remindDue: boolean
  createdByName: string | null
  files: LibraryDocumentFile[]
  /** The families of a Selected Families document. */
  families: DocumentFamily[]
  /** The field maps of the current PDF files of a personalised document. */
  fieldMaps: DocumentFieldMap[]
}

/** A family of the audience of a Selected Families document (`DocumentFamilyResult`). */
export interface DocumentFamily {
  id: number
  code: string
  name: string
}

/** One family of the audience picker (`DocumentFamilyPickResult`). */
export interface DocumentFamilyPick extends DocumentFamily {
  headName: string | null
  memberCount: number
}

/** One AcroForm field of a stored PDF file (`PdfFormFieldResult`); only a fillable field can be mapped. */
export interface PdfFormField {
  name: string
  fieldType: string
  isFillable: boolean
}

/** One data key a PDF field may be filled with (`DocumentPersonalisationKeyResult`). */
export interface PersonalisationKey {
  key: string
  label: string
}

/** One mapped field of a current file (`DocumentFieldMapResult`). */
export interface DocumentFieldMap {
  documentFileId: number
  fieldName: string
  dataKey: string
}

/** One row of the Map Fields dialog: a fillable PDF field and its data key (`''` when it is not filled). */
export interface FieldMapRow {
  fieldName: string
  dataKey: string
}

/** The values of the Map Fields dialog. */
export interface FieldMapFormValues {
  rows: FieldMapRow[]
}

/** The JSON body of `SaveDocumentFieldMap`: the whole map of one file (an empty list clears it). */
export interface DocumentFieldMapInput {
  documentId: number
  fileId: number
  fields: FieldMapRow[]
}

/** The query of the documents grid: the page and the filters (each left out for all). */
export interface LibraryDocumentQuery extends PageQuery {
  categoryId?: number
  status?: number
  accessMode?: number
  isFeatured?: boolean
}

/** The filters of the documents grid as the selects hold them (an id text, `''` for all). */
export interface LibraryDocumentFilters {
  categoryId: string
  status: string
  accessMode: string
  featured: string
}

/**
 * The values of the document form; `file` holds a chosen file (on an edit it adds or replaces the file of `languageId`). A Link document takes either a portal page
 * (`linkType` `portal`, its route in `portalPath`) or a web address (`linkType` `web`, the address in `linkUrl`).
 */
export interface DocumentFormValues {
  categoryId: string
  title: string
  description: string
  accessMode: string
  linkType: string
  portalPath: string
  linkUrl: string
  keywords: string
  tagText: string
  tagDate: string
  isFeatured: boolean
  publishFrom: string
  expireOn: string
  showDescription: boolean
  showFileType: boolean
  showFileSize: boolean
  showUpdatedDate: boolean
  showLanguage: boolean
  showUploadedBy: boolean
  showTag: boolean
  remindDue: boolean
  languageId: string
  file: File[]
  status: string
  notifyParishioners: boolean
  /** `'1'` All Parishioners, `'2'` Selected Families. */
  audience: string
  /** The chosen families of a Selected Families document. */
  families: DocumentFamily[]
  /** Pre-fill the PDF with the parishioner's details (View Only and View And Download). */
  isPersonalised: boolean
}

/** The multipart fields of `SaveDocument` (no id, with the status and Notify Parishioners) and `UpdateDocument` (with the id, neither). */
export interface DocumentInput {
  id?: number
  categoryId?: number
  title: string
  description?: string
  accessMode?: number
  linkUrl?: string
  keywords?: string
  tagText?: string
  tagDate?: string
  isFeatured: boolean
  publishFrom?: string
  expireOn?: string
  showDescription: boolean
  showFileType: boolean
  showFileSize: boolean
  showUpdatedDate: boolean
  showLanguage: boolean
  showUploadedBy: boolean
  showTag: boolean
  remindDue: boolean
  languageId?: number
  file?: File
  status?: number
  notifyParishioners?: boolean
  audience?: number
  /** Sent only for Selected Families, one part per family. */
  familyIds?: number[]
  isPersonalised: boolean
}

/** The JSON body of `SetDocumentStatus`; `notifyParishioners` sends a notification when the document is published. */
export interface DocumentStatusInput {
  id: number
  status: number
  notifyParishioners?: boolean
}

/** One preview or download of a document (`DocumentActivityResult`); `activityType` 1 Preview, 2 Download; `createdAt` is UTC. */
export interface DocumentActivityRow {
  id: number
  userId: number
  userName: string
  activityType: number
  languageName: string
  createdAt: string
}

/** The query of the activity of one document: the page (search on the user name) and an optional activity type. */
export interface DocumentActivityQuery extends PageQuery {
  documentId: number
  activityType?: number
}

/** A page of the portal a Link document may open (`DocumentPortalPageResult`). */
export interface DocumentPortalPage {
  id: number
  title: string
  routePath: string
}

/** The id, title and category of a document (`DocumentTitleResult`). */
export interface DocumentTitleRow {
  id: number
  title: string
  categoryName: string
}

/** One row of the Document Activity report (`DocumentActivityReportResult`): the previews, downloads and distinct users in the period; `lastActivityAt` is UTC. */
export interface DocumentActivityReportRow extends DocumentTitleRow {
  status: number
  previewCount: number
  downloadCount: number
  userCount: number
  lastActivityAt: string | null
}

/** The query of the Document Activity report: the period (`yyyy-MM-dd`, both days included), an optional category and the page (search on the title). */
export interface DocumentActivityReportQuery extends PageQuery {
  startDate: string
  endDate: string
  categoryId?: number
}

/** One row of Expiring Soon (`ExpiringDocumentResult`): a document with an expiry day and the days left until it. */
export interface ExpiringDocumentRow extends DocumentTitleRow {
  status: number
  isFeatured: boolean
  expireOn: string
  daysLeft: number
}

/** The query of Expiring Soon: an optional category and the page (search on the title). */
export interface ExpiringDocumentQuery extends PageQuery {
  categoryId?: number
}

/** The filters of the Document Activity report as the form holds them. */
export interface DocumentReportFormValues {
  startDate: string
  endDate: string
  categoryId: string
}

/** One field of an online form as the editor reads it (`DocumentFormFieldResult`); `hasAnswers` locks its type. */
export interface OnlineFormField {
  id: number
  label: string
  fieldType: number
  isRequired: boolean
  options: string[]
  helpText: string | null
  sortOrder: number
  isActive: boolean
  hasAnswers: boolean
}

/** An Online Form document with every field (`DocumentFormResult`). */
export interface OnlineForm {
  id: number
  title: string
  status: number
  fields: OnlineFormField[]
}

/** One option of a choice field as the field dialog holds it. */
export interface FormFieldOptionValue {
  text: string
}

/** The values of the field dialog (add or edit one field). */
export interface FormFieldDialogValues {
  label: string
  fieldType: string
  isRequired: boolean
  isActive: boolean
  helpText: string
  options: FormFieldOptionValue[]
}

/** One field row of the form editor: the dialog values plus the stored id (none for a new field) and whether it has answers. */
export interface FormFieldRow extends FormFieldDialogValues {
  fieldId?: number
  hasAnswers: boolean
}

/** The values of the form editor: the fields in their order. */
export interface FormBuilderValues {
  fields: FormFieldRow[]
}

/** One field of the JSON body of `SaveDocumentForm`; a field without an id is added. */
export interface OnlineFormFieldInput {
  id?: number
  label: string
  fieldType: number
  isRequired: boolean
  options: string[]
  helpText?: string
  sortOrder: number
  isActive: boolean
}

/** The JSON body of `SaveDocumentForm`: the whole form (a left-out field is deleted, or deactivated when it has answers). */
export interface OnlineFormInput {
  documentId: number
  fields: OnlineFormFieldInput[]
}

/** One row of the submissions grid (`DocumentFormSubmissionListResult`); `submittedAt` is UTC; `status` 1 New, 2 Reviewed. */
export interface FormSubmissionRow {
  id: number
  userId: number
  userName: string
  familyName: string | null
  familyCode: string | null
  submittedAt: string
  status: number
}

/** One answer of a submission (`DocumentFormAnswerResult`): a Multiple Choice value is the joined text of the chosen options, sent by the API. */
export interface FormSubmissionAnswer {
  fieldId: number
  label: string
  fieldType: number
  value: string | null
}

/** One submission with its answers (`DocumentFormSubmissionResult`); `reviewedAt` is UTC. */
export interface FormSubmission extends FormSubmissionRow {
  documentId: number
  documentTitle: string
  reviewedByName: string | null
  reviewedAt: string | null
  answers: FormSubmissionAnswer[]
}

/** The query of the submissions grid (and of the export): the form, an optional status and the page. */
export interface FormSubmissionQuery extends PageQuery {
  documentId: number
  status?: number
}

/** The JSON body of `ReviewFormSubmission`. */
export interface FormSubmissionReviewInput {
  id: number
}

/**
 * Types of the File Library pages. The data comes from the legacy OptionC Diocese API through the Diocese API's forwarder
 * (`/diocese/api/v1/Legacy/FileLibrary/...`). Inside `resultData` the legacy API sends the XML of its procedures turned into JSON
 * (Doc/Migration/OptionCDioceseApi/Inventory/E_filelibrary_training_support.md, sections 1 to 6): PascalCase names, every value as text,
 * a missing value left out, a one-item list as the item itself, `null` when there is nothing. The `Legacy*` types describe that answer;
 * the other types are what the pages show (built in `utils/fileLibraryUtils.ts`).
 */

/** One legacy file row (`Files.FileUpload` of GetFileList, `FileUpload` of GetFileDetails). The list's dates are `MM/dd/yyyy`; the details' `AddedDate` is ISO. */
export interface LegacyFileUpload {
  ID: string
  Title?: string
  Name?: string
  StartDate?: string
  EndDate?: string
  AddedDate?: string
  IsAvailable?: string
  Description?: string | null
  TargetSchools?: string
  TargetAudience?: string
}

/** The legacy `FileLibrary/GetFileList` answer (`null` when the diocese has no file). */
export interface LegacyFileListPage {
  Files?: { FileUpload?: LegacyFileUpload | LegacyFileUpload[] }
}

/** One legacy option of the Schools or Targets list. */
export interface LegacySelectOption {
  Value?: string
  Display?: string
  IsSelected?: string
}

/** The legacy `FileLibrary/GetFileDetails` answer: the file (missing for a new, unknown or foreign file) and the two option lists (always sent). */
export interface LegacyFileDetailsPage {
  FileUpload?: LegacyFileUpload
  Schools?: { SelectOption?: LegacySelectOption | LegacySelectOption[] }
  Targets?: { SelectOption?: LegacySelectOption | LegacySelectOption[] }
}

/** One legacy access-log row (ISO date-times). */
export interface LegacyFileAccess {
  FirstName?: string
  LastName?: string
  OrganizationName?: string
  FirstAccessed?: string
  LastAccessed?: string
}

/** The legacy `FileLibrary/GetFileAccessLog` answer (`null` for an unknown or foreign file). */
export interface LegacyFileAccessPage {
  FileName?: string
  Users?: { FileUploadAccess?: LegacyFileAccess | LegacyFileAccess[] }
}

/** A file as the list and the edit page show it; the dates are `yyyy-MM-dd` (`''` when the legacy answer has none). */
export interface LibraryFile {
  id: number
  title: string
  /** The stored file name (the name PreviewFile reads), not the title. */
  fileName: string
  description: string
  targetSchools: string
  targetAudience: string
  addedDate: string
  startDate: string
  endDate: string
  isAvailable: boolean
}

/** An option of the Target Schools or Target Audience select. */
export interface FileLibraryOption {
  value: string
  label: string
}

/** The form values of the add and edit page (dates `yyyy-MM-dd`, the options' values as text, the one file to upload on an add). */
export interface FileLibraryFormValues {
  files: File[]
  title: string
  description: string
  startDate: string
  endDate: string
  targetSchools: string
  targetAudience: string
  isAvailable: boolean
}

/** The add or edit page from the legacy answer: the file (undefined for an add, or a file that is not the diocese's), the form values and the options. */
export interface FileLibraryDetails {
  file: LibraryFile | undefined
  values: FileLibraryFormValues
  schoolOptions: FileLibraryOption[]
  audienceOptions: FileLibraryOption[]
}

/** One person who opened a file. */
export interface FileAccess {
  key: string
  firstName: string
  lastName: string
  school: string
  firstAccessed: string
  lastAccessed: string
}

/** The access log of one file: its title and who opened it. */
export interface FileAccessLog {
  fileTitle: string
  users: FileAccess[]
}

/**
 * The multipart fields of the legacy `FileLibrary/SaveFile` (`[FromForm] FileLibraryInputs.FileSave` plus the form file `file`): `Id` 0 adds,
 * the dates as `yyyy-MM-ddT00:00:00`, the option values as numbers, `IsAvailable` as `true` / `false`, the file only on an add.
 */
export interface FileSaveInput {
  Id: number
  Title: string
  Description: string
  StartDate: string
  EndDate: string
  TargetSchools: number
  TargetAudience: number
  IsAvailable: boolean
  file: File | undefined
}

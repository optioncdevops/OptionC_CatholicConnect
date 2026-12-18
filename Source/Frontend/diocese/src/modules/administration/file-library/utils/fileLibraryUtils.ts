import { fromUsDate, joinDateTime, todayIsoDate } from '@app/utilities/dateFormat'
import { flagToBoolean, toArray, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  FileAccessLog,
  FileLibraryDetails,
  FileLibraryFormValues,
  FileLibraryOption,
  FileSaveInput,
  LegacyFileAccessPage,
  LegacyFileDetailsPage,
  LegacyFileListPage,
  LegacyFileUpload,
  LegacySelectOption,
  LibraryFile,
} from '../types/FileLibrary.types'

/** The page title of the File Library screens (the title of their toasts). */
export const FILE_LIBRARY_TITLE = 'File Library'

/** The routes of the File Library screens (rule F-22; menu feature 54): the edit identity travels in `location.state`. */
export const FILE_LIBRARY_PATHS = Object.freeze({ list: '/file-library', add: '/add-file', edit: '/edit-file' } as const)

/** Characters of the unique suffix of a stored file name (`Agenda_1a2b3c4d.pdf`). */
const STORED_NAME_SUFFIX_LENGTH = 8

/**
 * The upload under a unique stored name: the name without spaces (the legacy save drops them anyway) plus `_` and a short random suffix
 * before the extension, so a second "Agenda.pdf" of the diocese never overwrites the first (the legacy save writes over a file of the same name).
 */
export const toStoredFile = (file: File): File => {
  const name = file.name.replace(/\s/g, '')
  const dot = name.lastIndexOf('.')
  const base = dot < 0 ? name : name.slice(0, dot)
  const extension = dot < 0 ? '' : name.slice(dot)
  const suffix = crypto.randomUUID().replace(/-/g, '').slice(0, STORED_NAME_SUFFIX_LENGTH)
  return new File([file], `${base}_${suffix}${extension}`, { type: file.type, lastModified: file.lastModified })
}

/** The Target Audience filter options of the list: the audiences its files have, by name. */
export const toAudienceFilterOptions = (files: readonly LibraryFile[]): FileLibraryOption[] =>
  [...new Set(files.map((file) => file.targetAudience).filter((audience) => audience !== ''))].sort((a, b) => a.localeCompare(b)).map((audience) => ({ value: audience, label: audience }))

/** The files the list shows for the Available (`'yes'`, `'no'`, `''` all) and Target Audience (`''` all) filters. */
export const filterLibraryFiles = (files: readonly LibraryFile[], available: string, audience: string): LibraryFile[] =>
  files.filter((file) => (available === '' || file.isAvailable === (available === 'yes')) && (audience === '' || file.targetAudience === audience))

/** The time the legacy save reads with a date (`StartDate` and `EndDate` bind to a C# `DateTime`). */
const START_OF_DAY = '00:00'

/** The file id of the edit page, from `location.state` (`{ id }`); undefined when missing or not a positive whole number. */
export const fileIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** A legacy file row as the pages show it. */
const toLibraryFile = (row: LegacyFileUpload): LibraryFile => ({
  id: toPositiveInt(row.ID) ?? 0,
  title: row.Title ?? '',
  fileName: row.Name ?? '',
  description: row.Description ?? '',
  targetSchools: row.TargetSchools ?? '',
  targetAudience: row.TargetAudience ?? '',
  addedDate: fromUsDate(row.AddedDate),
  startDate: fromUsDate(row.StartDate),
  endDate: fromUsDate(row.EndDate),
  isAvailable: flagToBoolean(row.IsAvailable),
})

/** The files of the legacy answer, newest first (by id, as the legacy page sorted them); none for `null`. */
export const toLibraryFiles = (data: LegacyFileListPage | null | undefined): LibraryFile[] =>
  toArray(data?.Files?.FileUpload).map(toLibraryFile).filter((file) => file.id > 0).sort((a, b) => b.id - a.id)

/** The options of a legacy select (an option without a value is left out). */
const toOptions = (options: LegacySelectOption | LegacySelectOption[] | undefined): FileLibraryOption[] =>
  toArray(options).filter((option) => (option.Value ?? '').trim() !== '').map((option) => ({ value: option.Value ?? '', label: option.Display ?? option.Value ?? '' }))

/** The value the legacy answer marks as chosen (`''` when none is). */
const selectedValue = (options: LegacySelectOption | LegacySelectOption[] | undefined): string =>
  toArray(options).find((option) => flagToBoolean(option.IsSelected))?.Value ?? ''

/** A new file form: no file, empty texts, starting today, available (as the legacy page). */
export const emptyFileLibraryForm = (): FileLibraryFormValues => ({
  files: [],
  title: '',
  description: '',
  startDate: todayIsoDate(),
  endDate: '',
  targetSchools: '',
  targetAudience: '',
  isAvailable: true,
})

/** The add or edit page from the legacy answer: the file (if it is the diocese's), the form values with the options the legacy marks as chosen, and the options. */
export const toFileLibraryDetails = (data: LegacyFileDetailsPage | null | undefined): FileLibraryDetails => {
  const file = data?.FileUpload && toPositiveInt(data.FileUpload.ID) !== undefined ? toLibraryFile(data.FileUpload) : undefined
  const empty = emptyFileLibraryForm()
  return {
    file,
    values: {
      ...empty,
      title: file?.title ?? '',
      description: file?.description ?? '',
      startDate: file ? file.startDate : empty.startDate,
      endDate: file?.endDate ?? '',
      targetSchools: selectedValue(data?.Schools?.SelectOption),
      targetAudience: selectedValue(data?.Targets?.SelectOption),
      isAvailable: file ? file.isAvailable : empty.isAvailable,
    },
    schoolOptions: toOptions(data?.Schools?.SelectOption),
    audienceOptions: toOptions(data?.Targets?.SelectOption),
  }
}

/** The access log of one file from the legacy answer; the rows carry no id, so the key is the person's values plus a counter. */
export const toFileAccessLog = (data: LegacyFileAccessPage | null | undefined): FileAccessLog => {
  const seen = new Map<string, number>()
  return {
    fileTitle: data?.FileName ?? '',
    users: toArray(data?.Users?.FileUploadAccess).map((user) => {
      const base = [user.LastName, user.FirstName, user.OrganizationName].map((part) => part ?? '').join('|')
      const count = (seen.get(base) ?? 0) + 1
      seen.set(base, count)
      return {
        key: `${base}|${String(count)}`,
        firstName: user.FirstName ?? '',
        lastName: user.LastName ?? '',
        school: user.OrganizationName ?? '',
        firstAccessed: user.FirstAccessed ?? '',
        lastAccessed: user.LastAccessed ?? '',
      }
    }),
  }
}

/** The multipart fields of the legacy save from the form: `Id` 0 adds (with the file under a unique stored name), an edit sends no file (the legacy save ignores it). */
export const toFileSaveInput = (values: FileLibraryFormValues, id: number | undefined): FileSaveInput => ({
  Id: id ?? 0,
  Title: values.title.trim(),
  Description: values.description.trim(),
  StartDate: joinDateTime(values.startDate, START_OF_DAY),
  EndDate: joinDateTime(values.endDate, START_OF_DAY),
  TargetSchools: toPositiveInt(values.targetSchools) ?? 0,
  TargetAudience: toPositiveInt(values.targetAudience) ?? 0,
  IsAvailable: values.isAvailable,
  file: id || !values.files[0] ? undefined : toStoredFile(values.files[0]),
})

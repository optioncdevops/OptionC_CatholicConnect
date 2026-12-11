import { emptyToUndefined } from '@app/utilities/valueConvert'
import type { ResumeRenameFormValues, ResumeRenameInput, ResumeRow, ResumeUploadFormValues, ResumeUploadInput } from '../types/Resume.types'

/** The extension of a résumé without a dot, in lower case (`.PDF` gives `pdf`). */
const extensionOf = (fileType: string): string => fileType.trim().replace(/^\./, '').toLowerCase()

/** The file type as the list shows it (`PDF`, `DOCX`). */
export const resumeTypeLabel = (row: Pick<ResumeRow, 'fileType'>): string => extensionOf(row.fileType).toUpperCase()

/** The name a downloaded résumé is saved as: the name the API gives the file, `{name}.{ext}` (PHASE.md section 3). */
export const resumeFileName = (row: Pick<ResumeRow, 'name' | 'fileType'>): string => {
  const extension = extensionOf(row.fileType)
  return extension === '' ? row.name : `${row.name}.${extension}`
}

/** A new Upload dialog. */
export const emptyResumeUpload = (): ResumeUploadFormValues => ({ files: [], name: '' })

/** The body of an upload: the chosen file and the trimmed name, `null` when empty (the API then uses the file name). */
export const toResumeUploadInput = (v: ResumeUploadFormValues, file: File): ResumeUploadInput => ({ file, name: emptyToUndefined(v.name) ?? null })

/** The Rename dialog of a résumé. */
export const toResumeRenameFormValues = (row: ResumeRow): ResumeRenameFormValues => ({ name: row.name })

/** The body of a rename. */
export const toResumeRenameInput = (row: ResumeRow, v: ResumeRenameFormValues): ResumeRenameInput => ({ id: row.id, name: v.name.trim() })

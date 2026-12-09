/** A résumé of the signed-in Job Seeker (`Resume/GetResumes`); `fileType` is the extension (`pdf`, `doc`, `docx`), `uploadedAt` a UTC ISO date-time. */
export interface ResumeRow {
  id: number
  name: string
  fileType: string
  sizeBytes: number
  isDefault: boolean
  uploadedAt: string
}

/** The answer of `Resume/UploadResume`: the id of the new résumé. */
export interface ResumeUploadAnswer {
  id: number
}

/** The multipart body of `Resume/UploadResume`: the file and an optional display name (the API takes the file name without its path when it is empty). */
export interface ResumeUploadInput {
  file: File
  name: string | null
}

/** The JSON body of `Resume/RenameResume`. */
export interface ResumeRenameInput {
  id: number
  name: string
}

/** The Upload dialog: the chosen file (one) and the display name. */
export interface ResumeUploadFormValues {
  files: File[]
  name: string
}

/** The Rename dialog. */
export interface ResumeRenameFormValues {
  name: string
}

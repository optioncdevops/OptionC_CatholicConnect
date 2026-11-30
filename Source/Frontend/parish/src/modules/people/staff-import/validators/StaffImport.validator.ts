/** The rules of the upload of the API (`ImportLimits`, `ImportFileDTOValidator`): one .xlsx workbook of at most 5 MB; the API is authoritative. */
export const STAFF_IMPORT_FILE_LIMITS = Object.freeze({ maxSizeMb: 5, extensions: ['xlsx'] } as const)

/** The most staff rows one upload takes (`ImportLimits.StaffMaxRows`); the API refuses a file with more. */
export const STAFF_IMPORT_MAX_ROWS = 1_000

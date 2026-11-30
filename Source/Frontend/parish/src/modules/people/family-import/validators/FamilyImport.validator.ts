/** The rules of the upload of the API (`ImportLimits`, `ImportFileDTOValidator`): one .xlsx workbook of at most 5 MB; the API is authoritative. */
export const FAMILY_IMPORT_FILE_LIMITS = Object.freeze({ maxSizeMb: 5, extensions: ['xlsx'] } as const)

/** The most rows one upload takes (`ImportLimits.FamilyMaxRows`, `MemberMaxRows`); the API refuses a file with more. */
export const FAMILY_IMPORT_MAX_ROWS = Object.freeze({ families: 2_000, members: 10_000 } as const)

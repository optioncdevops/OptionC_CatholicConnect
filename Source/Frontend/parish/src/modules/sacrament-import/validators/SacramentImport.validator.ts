/** The rules of the upload of the API (`ImportLimits`, `ImportFileDTOValidator`): one .xlsx workbook of at most 5 MB; the API is authoritative. */
export const SACRAMENT_IMPORT_FILE_LIMITS = Object.freeze({ maxSizeMb: 5, extensions: ['xlsx'] } as const)

/** The most rows one register upload takes (`ImportLimits.SacramentMaxRows`); the API refuses a file with more. */
export const SACRAMENT_IMPORT_MAX_ROWS = 2_000

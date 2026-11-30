import { admissionsApi, settingsApi, type GradeScaleRow, type InternshipSite, type NamedItem, type Prerequisites, type ReasonCategory, type YearLevel } from '@prototype'

/** Administration > Settings: the seminary's lists and rules. Answers from the prototype layer until the Seminary API exists. */
export const settingsService = {
  get: () => settingsApi.get(),
  /** The sponsors a site can be approved for (the sponsor list of the platform). */
  sponsors: () => admissionsApi.lookups(),
  saveYearLevel: (row: YearLevel) => settingsApi.saveYearLevel(row),
  deleteYearLevel: (id: number) => settingsApi.deleteYearLevel(id),
  moveYearLevel: (id: number, step: -1 | 1) => settingsApi.moveYearLevel(id, step),
  saveGrade: (row: GradeScaleRow) => settingsApi.saveGrade(row),
  deleteGrade: (id: number) => settingsApi.deleteGrade(id),
  saveCourseArea: (row: NamedItem) => settingsApi.saveCourseArea(row),
  deleteCourseArea: (id: number) => settingsApi.deleteCourseArea(id),
  saveSite: (row: InternshipSite) => settingsApi.saveSite(row),
  deleteSite: (id: number) => settingsApi.deleteSite(id),
  saveReason: (row: ReasonCategory) => settingsApi.saveReason(row),
  deleteReason: (id: number) => settingsApi.deleteReason(id),
  savePrerequisites: (input: Prerequisites) => settingsApi.savePrerequisites(input),
  saveRetention: (years: number) => settingsApi.saveRetention(years),
  saveTemplateVersion: (criteria: Record<string, string[]>) => settingsApi.saveTemplateVersion(criteria),
}

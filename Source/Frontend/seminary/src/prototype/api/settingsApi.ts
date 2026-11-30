import { currentSeminaryId, currentStaff, hasGroup, writeAudit } from '../access'
import { TODAY } from '../clock'
import { db, nextId } from '../db'
import type { GradeScaleRow, InternshipSite, NamedItem, Prerequisites, ReasonCategory, SeminarySettings, YearLevel } from '../model'
import { ok, refuse } from '../respond'

/** The lists of Settings that are edited row by row. */
type ListKey = 'yearLevels' | 'gradeScale' | 'courseAreas' | 'sites' | 'reasons'
type ListRow<K extends ListKey> = SeminarySettings[K][number]

const SECTION_TITLE: Record<ListKey, string> = { yearLevels: 'Year Levels', gradeScale: 'Grade Scale', courseAreas: 'Course Areas', sites: 'Internship Sites', reasons: 'Reason Categories' }

const settings = (): SeminarySettings | undefined => db.settings[currentSeminaryId()]

const guard = () => (hasGroup(currentStaff(), 'Administration') ? null : refuse(403, 'You Need The Administration Group To Change Settings.'))

/** Adds (`id` 0) or replaces a row of a list; a new year level or grade goes to the end of the order. */
function saveRow<K extends ListKey>(key: K, row: ListRow<K>) {
  const refused = guard()
  if (refused) return refused
  const store = settings()
  if (!store) return refuse(404, 'No Record Found.')
  const list = store[key] as ListRow<K>[]
  if (row.id === 0) {
    const added = { ...row, id: nextId(list) }
    if ('order' in added) (added as YearLevel | GradeScaleRow).order = list.length + 1
    list.push(added)
    writeAudit('Create', `Settings · ${SECTION_TITLE[key]}`, 'Row added.', 'Administration')
    return ok(added.id, 'Saved Successfully.')
  }
  const index = list.findIndex((item) => item.id === row.id)
  if (index < 0) return refuse(404, 'No Record Found.')
  list[index] = row
  writeAudit('Edit', `Settings · ${SECTION_TITLE[key]}`, 'Row changed.', 'Administration')
  return ok(row.id, 'Updated Successfully.')
}

function deleteRow(key: ListKey, id: number) {
  const refused = guard()
  if (refused) return refused
  const store = settings()
  if (!store) return refuse(404, 'No Record Found.')
  const list = store[key] as { id: number; order?: number }[]
  const index = list.findIndex((item) => item.id === id)
  if (index < 0) return refuse(404, 'No Record Found.')
  list.splice(index, 1)
  list.forEach((item, position) => { if (item.order !== undefined) item.order = position + 1 })
  writeAudit('Edit', `Settings · ${SECTION_TITLE[key]}`, 'Row deleted.', 'Administration')
  return ok(null, 'Deleted Successfully.')
}

export const settingsApi = {
  get: () => {
    const store = settings()
    return store ? ok<SeminarySettings>(store) : refuse(404, 'No Record Found.')
  },
  saveYearLevel: (row: YearLevel) => saveRow('yearLevels', row),
  deleteYearLevel: (id: number) => deleteRow('yearLevels', id),
  /** Moves a year level one place up (-1) or down (+1). */
  moveYearLevel: (id: number, step: -1 | 1) => {
    const refused = guard()
    if (refused) return refused
    const list = settings()?.yearLevels ?? []
    const index = list.findIndex((item) => item.id === id)
    const target = index + step
    const moving = list[index]
    const other = list[target]
    if (!moving || !other) return refuse(400, 'This Year Level Cannot Move Further.')
    list[index] = other
    list[target] = moving
    list.forEach((item, position) => { item.order = position + 1 })
    return ok(null, 'Updated Successfully.')
  },
  saveGrade: (row: GradeScaleRow) => saveRow('gradeScale', row),
  deleteGrade: (id: number) => deleteRow('gradeScale', id),
  saveCourseArea: (row: NamedItem) => saveRow('courseAreas', row),
  deleteCourseArea: (id: number) => deleteRow('courseAreas', id),
  saveSite: (row: InternshipSite) => saveRow('sites', row),
  deleteSite: (id: number) => deleteRow('sites', id),
  saveReason: (row: ReasonCategory) => saveRow('reasons', row),
  deleteReason: (id: number) => deleteRow('reasons', id),
  savePrerequisites: (input: Prerequisites) => {
    const refused = guard()
    if (refused) return refused
    const store = settings()
    if (!store) return refuse(404, 'No Record Found.')
    store.prerequisites = input
    writeAudit('Edit', 'Settings · Theology Prerequisites', `Philosophy ${String(input.philosophyCredits)}, undergraduate theology ${String(input.theologyCredits)} credit hours.`, 'Administration')
    return ok(null, 'Saved Successfully.')
  },
  saveRetention: (years: number) => {
    const refused = guard()
    if (refused) return refused
    const store = settings()
    if (!store) return refuse(404, 'No Record Found.')
    store.retentionYears = years
    writeAudit('Edit', 'Settings · Data Retention', `Closed records kept for ${String(years)} years.`, 'Administration')
    return ok(null, 'Saved Successfully.')
  },
  /** Saves the evaluation form as a new version; the cycles already open keep the version they started with. */
  saveTemplateVersion: (criteria: Record<string, string[]>) => {
    const refused = guard()
    if (refused) return refused
    const store = settings()
    if (!store) return refuse(404, 'No Record Found.')
    store.template = {
      ...store.template,
      version: store.template.version + 1,
      savedOn: TODAY,
      dimensions: store.template.dimensions.map((dimension) => ({ ...dimension, criteria: criteria[dimension.name] ?? dimension.criteria })),
    }
    writeAudit('Create', 'Settings · Evaluation Form Template', `Version ${String(store.template.version)} saved.`, 'Administration')
    return ok(store.template.version, 'Saved Successfully.')
  },
}

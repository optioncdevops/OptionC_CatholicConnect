import type { Option } from '@app/components/formControls'
import { formatDate, isIsoDateTime } from '@app/utilities/dateFormat'
import { escapeXml, flagToBoolean, splitList, toArray, toPositiveInt, valueToText } from '@app/utilities/valueConvert'
import type {
  AdHocColumnGroup,
  AdHocDefinition,
  AdHocFormValues,
  AdHocReportState,
  AdHocReportSummary,
  AdHocResultTable,
  AdHocResultsQuery,
  AdHocType,
  LegacyAdHocFilter,
  LegacyAdHocPage,
  LegacyAdHocResults,
  SaveAdHocReportInput,
} from '../types/AdHocReport.types'
import type { CatalogueReport, ReportRow } from '../types/SchoolReport.types'
import { AD_HOC_TYPES, isAdHocType } from '../validators/AdHocReport.validator'
import { toReportHeader } from './reportHeader'
import { toOptions } from './schoolReportUtils'

/** The title of the ad hoc list page. */
export const AD_HOC_LIST_TITLE = 'Ad Hoc Reports'

/** The page title of the builder of a type ("Student Ad Hoc Report"). */
export const adHocTitle = (type: AdHocType): string => `${AD_HOC_TYPES.find((item) => item.type === type)?.label ?? ''} Ad Hoc Report`

/** The legacy type id of a type (1 student, 2 parent, 3 staff, 4 school). */
export const adHocTypeId = (type: AdHocType): number => AD_HOC_TYPES.find((item) => item.type === type)?.typeId ?? 0

/** The type of a legacy type id; undefined for an unknown one. */
export const adHocTypeOf = (typeId: number | undefined): AdHocType | undefined => AD_HOC_TYPES.find((item) => item.typeId === typeId)?.type

/** The radio options of the four types. */
export const AD_HOC_TYPE_OPTIONS: Option[] = AD_HOC_TYPES.map((item) => ({ value: item.type, label: item.label }))

/** The builder's state from `location.state` (`{ type, id? }`); undefined when the type is missing. */
export const adHocStateFrom = (state: unknown): AdHocReportState | undefined => {
  if (typeof state !== 'object' || state === null || !('type' in state) || !isAdHocType(state.type)) return undefined
  const id = 'id' in state && typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
  return { type: state.type, id }
}

/** The saved ad hoc reports of the catalogue (the catalogue lists only the reports the caller may see). */
export const toAdHocReports = (reports: readonly CatalogueReport[]): AdHocReportSummary[] =>
  reports.flatMap((report) => {
    if (report.target.kind !== 'adHoc') return []
    const type = adHocTypeOf(report.target.typeId)
    return [{ id: report.target.id, name: report.name, category: report.category, type, typeLabel: AD_HOC_TYPES.find((item) => item.type === type)?.label ?? '', description: report.description }]
  })

//#region Saved definition (the legacy ReportSettings XML)

/** The filter names the legacy pages saved, per type (the school of every type but `school` is saved too; the legacy staff and parent pages lost it). */
const FILTER_NAMES = Object.freeze({
  orgOrGroup: 'org or group',
  religions: 'religions',
  groups: 'groups',
  types: 'types',
  gender: 'gender',
  active: 'active',
  section: 'section',
  youngestOldest: 'youngest oldest',
  teaches: 'Teaches',
  religiousStatus: 'ReligiousStatus',
  staffType: 'StaffType',
  staffActive: 'Active',
  relationship: 'relationship',
  virtus: 'virtus',
  schoolType: 'type',
  customerFilter: 'customer filter',
} as const)

/** The defaults of the filters when a report saved none (the legacy pages' defaults). */
const FILTER_DEFAULTS = Object.freeze({
  studentTypes: ['S'],
  gender: 'A',
  youngestOldest: 'A',
  active: 'A',
  teaches: 'A',
  staffType: 'B',
  religiousStatus: 'B',
  relationship: 'P',
  virtus: 'B',
  schoolType: 'B',
  customerFilter: 'B',
  visibleTo: '1',
} as const)

/** The filters to save for a type, as legacy name and value pairs. */
const filtersOf = (type: AdHocType, values: AdHocFormValues): { name: string; value: string }[] => {
  const school = values.orgOrGroupId.trim() === '' ? [] : [{ name: FILTER_NAMES.orgOrGroup, value: values.orgOrGroupId }]
  const groups = values.groups.length > 0 ? [{ name: FILTER_NAMES.groups, value: values.groups.join(',') }] : []
  const religions = values.religions.length > 0 ? [{ name: FILTER_NAMES.religions, value: values.religions.join(',') }] : []
  switch (type) {
    case 'student':
      return [
        ...school, ...religions, ...groups,
        ...(values.studentTypes.length > 0 ? [{ name: FILTER_NAMES.types, value: values.studentTypes.join(',') }] : []),
        { name: FILTER_NAMES.gender, value: values.gender },
        { name: FILTER_NAMES.active, value: values.active },
        { name: FILTER_NAMES.section, value: '' },
        { name: FILTER_NAMES.youngestOldest, value: values.youngestOldest },
      ]
    case 'parent':
      return [
        ...school, ...groups, ...religions,
        { name: FILTER_NAMES.gender, value: values.gender },
        { name: FILTER_NAMES.active, value: values.active },
        { name: FILTER_NAMES.relationship, value: values.relationship },
        { name: FILTER_NAMES.virtus, value: values.virtus },
      ]
    case 'staff':
      return [
        ...school,
        { name: FILTER_NAMES.teaches, value: values.teaches },
        { name: FILTER_NAMES.religiousStatus, value: values.religiousStatus },
        { name: FILTER_NAMES.staffType, value: values.staffType },
        { name: FILTER_NAMES.staffActive, value: values.active },
      ]
    case 'school':
      return [{ name: FILTER_NAMES.schoolType, value: values.schoolType }, { name: FILTER_NAMES.customerFilter, value: values.customerFilter }]
  }
}

/** The legacy `ReportSettings` XML of the builder: the chosen columns in order and the filters of the type. */
export const toReportSettings = (type: AdHocType, values: AdHocFormValues): string => {
  const columns = values.columns.map((column) => `<AdHocColumn><DatabaseName>${escapeXml(column)}</DatabaseName><Selected>true</Selected></AdHocColumn>`).join('')
  const filters = filtersOf(type, values).map((filter) => `<AdHocFilter><Name>${escapeXml(filter.name)}</Name><Value>${escapeXml(filter.value)}</Value></AdHocFilter>`).join('')
  return `<AdHocReportSettings><Columns>${columns}</Columns><Filters>${filters}</Filters></AdHocReportSettings>`
}

/** The body of the legacy save (the id is 0 for a new report). */
export const toSaveAdHocInput = (type: AdHocType, values: AdHocFormValues, id: number | undefined): SaveAdHocReportInput => ({
  adHocReportId: id ?? 0,
  name: values.name.trim(),
  description: values.description.trim(),
  visibleTo: toPositiveInt(values.visibleTo) ?? 1,
  adHocReportTypeId: adHocTypeId(type),
  reportCategoryId: toPositiveInt(values.category) ?? 0,
  reportSettings: toReportSettings(type, values),
})

//#endregion

//#region Builder page

/** The value of a saved filter by its legacy name (any case); `''` when it was not saved. */
const savedFilter = (filters: readonly LegacyAdHocFilter[], ...names: string[]): string => {
  const wanted = names.map((name) => name.toLowerCase())
  return (filters.find((filter) => wanted.includes((filter.Name ?? '').trim().toLowerCase()))?.Value ?? '').trim()
}

/** The values the legacy answer marks as selected. */
const selectedValues = (list: LegacyAdHocPage['Groups']): string[] => toArray(list?.SelectOption).filter((option) => flagToBoolean(option.IsSelected)).map((option) => (option.Value ?? '').trim()).filter((value) => value !== '')

/** The column categories of the type from the legacy answer, in the legacy order. */
const toColumnGroups = (page: LegacyAdHocPage | null | undefined): AdHocColumnGroup[] =>
  toArray(page?.Categories?.AdHocCategory).map((category) => ({
    category: (category.Name ?? '').trim(),
    columns: toArray(category.Columns?.AdHocColumn)
      .filter((column) => (column.DatabaseName ?? '').trim() !== '')
      .map((column) => ({ value: (column.DatabaseName ?? '').trim(), label: (column.Name ?? '').trim() || (column.DatabaseName ?? '').trim() })),
  }))

/** The saved columns in their saved order (`SelectedColumns`), else the columns the catalogue marks as selected. */
const savedColumns = (page: LegacyAdHocPage | null | undefined): string[] => {
  const ordered = toArray(page?.SelectedColumns?.AdHocColumn).map((column) => (column.DatabaseName ?? '').trim()).filter((name) => name !== '')
  if (ordered.length > 0) return ordered
  return toArray(page?.Categories?.AdHocCategory).flatMap((category) => toArray(category.Columns?.AdHocColumn)).filter((column) => flagToBoolean(column.Selected)).map((column) => (column.DatabaseName ?? '').trim()).filter((name) => name !== '')
}

/** The builder page from the legacy answer: the saved report's values (or the defaults of a new one) and the option lists of the type. */
export const toAdHocDefinition = (page: LegacyAdHocPage | null | undefined): AdHocDefinition => {
  const filters = toArray(page?.Filters?.AdHocFilter)
  const categoryOptions = toOptions(page?.ReportCategories)
  const schoolOptions = toOptions(page?.SchoolsAndGroups)
  const savedGroups = savedFilter(filters, FILTER_NAMES.groups)
  const savedReligions = savedFilter(filters, FILTER_NAMES.religions)
  const savedTypes = savedFilter(filters, FILTER_NAMES.types, 'studentTypes')
  return {
    found: toPositiveInt(page?.ID) !== undefined,
    name: (page?.Name ?? '').trim(),
    values: {
      name: (page?.Name ?? '').trim(),
      description: (page?.Description ?? '').trim(),
      category: toArray(page?.ReportCategories?.SelectOption).find((option) => flagToBoolean(option.IsSelected))?.Value?.trim() ?? categoryOptions[0]?.value ?? '',
      visibleTo: (page?.VisibleTo ?? '').trim() || FILTER_DEFAULTS.visibleTo,
      columns: savedColumns(page),
      orgOrGroupId: savedFilter(filters, FILTER_NAMES.orgOrGroup, 'orgOrGroup', 'school') || selectedValues(page?.SchoolsAndGroups)[0] || '',
      studentTypes: savedTypes === '' ? [...FILTER_DEFAULTS.studentTypes] : splitList(savedTypes),
      groups: savedGroups === '' ? selectedValues(page?.Groups) : splitList(savedGroups),
      religions: savedReligions === '' ? selectedValues(page?.Religions) : splitList(savedReligions),
      gender: savedFilter(filters, FILTER_NAMES.gender) || FILTER_DEFAULTS.gender,
      youngestOldest: savedFilter(filters, FILTER_NAMES.youngestOldest, 'youngestOldest') || FILTER_DEFAULTS.youngestOldest,
      active: savedFilter(filters, FILTER_NAMES.active) || FILTER_DEFAULTS.active,
      teaches: savedFilter(filters, FILTER_NAMES.teaches) || FILTER_DEFAULTS.teaches,
      staffType: savedFilter(filters, FILTER_NAMES.staffType, 'Type') || FILTER_DEFAULTS.staffType,
      religiousStatus: savedFilter(filters, FILTER_NAMES.religiousStatus) || FILTER_DEFAULTS.religiousStatus,
      relationship: savedFilter(filters, FILTER_NAMES.relationship) || FILTER_DEFAULTS.relationship,
      virtus: savedFilter(filters, FILTER_NAMES.virtus) || FILTER_DEFAULTS.virtus,
      schoolType: savedFilter(filters, FILTER_NAMES.schoolType) || FILTER_DEFAULTS.schoolType,
      customerFilter: savedFilter(filters, FILTER_NAMES.customerFilter) || FILTER_DEFAULTS.customerFilter,
    },
    schoolOptions,
    groupOptions: toOptions(page?.Groups),
    religionOptions: toOptions(page?.Religions),
    categoryOptions,
    columnGroups: toColumnGroups(page),
  }
}

/**
 * The chosen columns after the options of ONE category changed to `next`: the columns of other categories stay, the unticked ones of this
 * category go, and the newly ticked ones are appended in the order of the click (the report shows its columns in the order chosen).
 */
export const applyCategorySelection = (selected: readonly string[], categoryColumns: readonly string[], next: readonly string[]): string[] => {
  const kept = selected.filter((name) => !categoryColumns.includes(name) || next.includes(name))
  return [...kept, ...next.filter((name) => !kept.includes(name))]
}

/** The count line above the column picker. */
export const selectedColumnsText = (count: number): string => `${String(count)} ${count === 1 ? 'Column' : 'Columns'} Selected`

//#endregion

//#region Results

/** The query of a legacy results call of the type: its filters and the chosen columns as a space-separated list. */
export const toAdHocResultsQuery = (type: AdHocType, values: AdHocFormValues): AdHocResultsQuery => {
  const columnList = values.columns.join(' ')
  switch (type) {
    case 'student':
      return { orgOrGroupId: values.orgOrGroupId, groups: values.groups.join(','), religions: values.religions.join(','), gender: values.gender, section: '', studentTypes: values.studentTypes.join(','), active: values.active, youngestOldest: values.youngestOldest, columnList }
    case 'parent':
      return { orgOrGroupId: values.orgOrGroupId, groups: values.groups.join(','), religions: values.religions.join(','), gender: values.gender, active: values.active, relationship: values.relationship, virtus: values.virtus, columnList }
    case 'staff':
      return { orgOrGroupId: values.orgOrGroupId, type: values.staffType, teaches: values.teaches, religiousStatus: values.religiousStatus, active: values.active, columnList }
    case 'school':
      return { schoolType: values.schoolType, customerFilter: values.customerFilter, columnList }
  }
}

/** An ad hoc value as text: a date-time as a date, a number as written, `null` as `''`. */
const adHocCellText = (value: unknown): string => (typeof value === 'string' && isIsoDateTime(value) ? formatDate(value) : valueToText(value))

/**
 * The ad hoc result table: the columns the answer lists, in the chosen order, and only those cells of each row (the legacy procedure
 * sends every column of the type). The rows carry no id: the key is built from the shown values plus a counter for exact duplicates.
 */
export const toAdHocResultTable = (data: LegacyAdHocResults | null | undefined): AdHocResultTable => {
  const columns = (data?.columns ?? [])
    .filter((column) => (column.databaseName ?? '').trim() !== '')
    .map((column) => ({ key: (column.databaseName ?? '').trim(), header: (column.name ?? '').trim() || toReportHeader((column.databaseName ?? '').trim()) }))
  const seen = new Map<string, number>()
  const rows = (data?.rows ?? []).map((record): ReportRow => {
    const cells: Record<string, string> = {}
    for (const column of columns) cells[column.key] = adHocCellText(record[column.key])
    const base = Object.values(cells).join('|')
    const count = (seen.get(base) ?? 0) + 1
    seen.set(base, count)
    return { key: `${base}|${String(count)}`, cells }
  })
  return { columns, rows }
}

//#endregion

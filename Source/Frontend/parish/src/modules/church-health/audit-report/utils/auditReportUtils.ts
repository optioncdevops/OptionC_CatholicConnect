import { todayIsoDate } from '@app/utilities/dateFormat'
import { intToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { AuditReportCategory, AuditReportFormValues, AuditReportQuery, AuditReportYear } from '../types/AuditReport.types'
import { AUDIT_REPORT_CATEGORY } from '../validators/AuditReport.validator'

/** The choices of the Category select (the legacy filter). */
export const AUDIT_REPORT_CATEGORY_OPTIONS = [
  { value: AUDIT_REPORT_CATEGORY.all, label: 'All' },
  { value: AUDIT_REPORT_CATEGORY.families, label: 'Families' },
  { value: AUDIT_REPORT_CATEGORY.baptisms, label: 'Baptisms' },
  { value: AUDIT_REPORT_CATEGORY.confirmations, label: 'Confirmations' },
  { value: AUDIT_REPORT_CATEGORY.matrimonies, label: 'Matrimonies' },
] as const

/** The count columns of the report, in the order of the categories. */
export const AUDIT_REPORT_SERIES = [
  { key: 'families', label: 'Families' },
  { key: 'baptisms', label: 'Baptisms' },
  { key: 'confirmations', label: 'Confirmations' },
  { key: 'matrimonies', label: 'Matrimonies' },
] as const

/** One count column of the report. */
export type AuditReportSeriesKey = (typeof AUDIT_REPORT_SERIES)[number]['key']

/** The first filters: the last five years, every category. */
export const defaultAuditReportFilters = (): AuditReportFormValues => {
  const year = toPositiveInt(todayIsoDate().slice(0, 4)) ?? 0
  return { fromYear: intToText(year - 4), toYear: intToText(year), category: AUDIT_REPORT_CATEGORY.all }
}

/** The categories the API knows. */
const CATEGORIES: readonly AuditReportCategory[] = [0, 1, 2, 3, 4]

/** The query of the API from valid filters (an unknown category is All). */
export const toAuditReportQuery = (v: AuditReportFormValues): AuditReportQuery => {
  const category = toPositiveInt(v.category) ?? 0
  return {
    fromYear: toPositiveInt(v.fromYear) ?? 0,
    toYear: toPositiveInt(v.toYear) ?? 0,
    category: CATEGORIES.find((known) => known === category) ?? 0,
  }
}

/** The count columns the report holds (a category not asked is null in every row). */
export const reportSeries = (rows: AuditReportYear[]) => AUDIT_REPORT_SERIES.filter((series) => rows.some((row) => row[series.key] !== null))

/** The bars of one count column: each year with its count. */
export const seriesBars = (rows: AuditReportYear[], key: AuditReportSeriesKey) => rows.map((row) => ({ name: intToText(row.year), value: row[key] ?? 0 }))

/** The total of one count column over the years. */
export const seriesTotal = (rows: AuditReportYear[], key: AuditReportSeriesKey): number => rows.reduce((sum, row) => sum + (row[key] ?? 0), 0)

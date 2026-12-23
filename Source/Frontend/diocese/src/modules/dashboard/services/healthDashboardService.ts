import type { ApiResult, PageQuery, PagedResult } from '@app/api/unwrapEnvelope'
import type {
  ClergyAssignmentRow, HealthClergyCongregations, HealthGovernance, HealthLeadership, HealthMinistriesActivities, HealthOverview, HealthParishAnalytics, HealthParishOption, HealthParishRow, HealthPeriod,
  CongregationHistoryRow, CongregationRow, HealthClergyPeople, HealthInstitutions, InstitutionHistoryRow, InstitutionRow, LeadershipQuery, MinistriesQuery, ParishDrilldown, PastorHistoryRow, PastorHistoryQuery,
} from '../types/HealthDashboard.types'
import {
  PROTOTYPE_APPOINTMENTS, PROTOTYPE_CONGREGATIONS, PROTOTYPE_CONGREGATION_HISTORY, PROTOTYPE_CLERGY_ASSIGNMENTS, PROTOTYPE_CLERGY_CONGREGATIONS, PROTOTYPE_CLERGY_OPTIONS, PROTOTYPE_DRILLDOWN, PROTOTYPE_GOVERNANCE, PROTOTYPE_LEADERSHIP,
  PROTOTYPE_MINISTRIES_ACTIVITIES, PROTOTYPE_MINISTRY_ROWS, PROTOTYPE_OVERVIEW, PROTOTYPE_PARISH_ANALYTICS, PROTOTYPE_PARISH_ROWS, PROTOTYPE_PASTOR_HISTORY,
  PROTOTYPE_CLERGY_PEOPLE, PROTOTYPE_INSTITUTION_HISTORY, PROTOTYPE_INSTITUTION_ROWS, PROTOTYPE_INSTITUTIONS_SUMMARY,
} from '../utils/dashboardPrototypeData'

/** The notice every prototype save and export shows in its toast. */
export const PROTOTYPE_NOTICE = 'Prototype: nothing was saved or exported. The Health Dashboard backend is not built yet.'

/*
 * PROTOTYPE (owner instruction 2026-12-22): this service does not call the API. It answers with the sample data of `utils/dashboardPrototypeData.ts`, shaped like the contract of
 * `Doc/Backend/DioceseHealthDashboard.md` section 3, so the real `HealthDashboard/*` calls can replace the bodies one by one without touching the hooks or pages.
 */
const ok = <T,>(data: T, statusMessage = ''): Promise<ApiResult<T>> => Promise.resolve({ data, statusCode: 200, statusMessage })

const page = <T,>(rows: readonly T[], pageNumber: number, pageSize: number): PagedResult<T> => ({ items: rows.slice((pageNumber - 1) * pageSize, pageNumber * pageSize), totalCount: rows.length, pageNumber, pageSize })

/** Puts the chosen period on a sample answer, as the server would. */
const withPeriod = <T extends { period: unknown; comparison: unknown }>(answer: T, period: HealthPeriod): T => ({
  ...answer,
  period: { fromDate: period.fromDate, toDate: period.toDate },
  comparison: period.compareMode === 0 ? null : answer.comparison,
})

export const healthDashboardService = {
  overview: (period: HealthPeriod): Promise<ApiResult<HealthOverview>> => ok(withPeriod(PROTOTYPE_OVERVIEW, period)),

  leadership: (query: LeadershipQuery): Promise<ApiResult<HealthLeadership>> => {
    const roles = [...new Set(PROTOTYPE_APPOINTMENTS.map((row) => row.designation))]
    const rows = query.designation ? PROTOTYPE_APPOINTMENTS.filter((row) => row.designation === query.designation) : PROTOTYPE_APPOINTMENTS
    return ok(withPeriod({ ...PROTOTYPE_LEADERSHIP, roles, timeline: page([...rows].sort((a, b) => b.startsOn.localeCompare(a.startsOn)),  query.pageNumber, query.pageSize) }, query))
  },

  pastorHistory: (query: PastorHistoryQuery): Promise<ApiResult<PagedResult<PastorHistoryRow>>> =>
    ok(page([...(query.parishId === undefined ? PROTOTYPE_PASTOR_HISTORY : PROTOTYPE_PASTOR_HISTORY.filter((row) => row.parishId === query.parishId))].sort((a, b) => b.dateFrom.localeCompare(a.dateFrom)), query.pageNumber, query.pageSize)),

  congregations: (query: PageQuery): Promise<ApiResult<PagedResult<CongregationRow>>> => {
    const text = (query.search ?? '').trim().toLowerCase()
    return ok(page(text === '' ? PROTOTYPE_CONGREGATIONS : PROTOTYPE_CONGREGATIONS.filter((row) => row.name.toLowerCase().includes(text)), query.pageNumber, query.pageSize))
  },

  congregationHistory: (congregationId: number, pageNumber: number, pageSize: number): Promise<ApiResult<PagedResult<CongregationHistoryRow>>> =>
    ok(page([...(PROTOTYPE_CONGREGATION_HISTORY[congregationId] ?? [])].sort((a, b) => b.dateFrom.localeCompare(a.dateFrom)), pageNumber, pageSize)),

  institutions: (): Promise<ApiResult<HealthInstitutions>> => ok(PROTOTYPE_INSTITUTIONS_SUMMARY),

  institutionDirectory: (query: PageQuery): Promise<ApiResult<PagedResult<InstitutionRow>>> => {
    const text = (query.search ?? '').trim().toLowerCase()
    return ok(page(text === '' ? PROTOTYPE_INSTITUTION_ROWS : PROTOTYPE_INSTITUTION_ROWS.filter((row) => row.name.toLowerCase().includes(text)), query.pageNumber, query.pageSize))
  },

  institutionHistory: (institutionId: number, pageNumber: number, pageSize: number): Promise<ApiResult<PagedResult<InstitutionHistoryRow>>> =>
    ok(page([...(PROTOTYPE_INSTITUTION_HISTORY[institutionId] ?? [])].sort((a, b) => b.dateFrom.localeCompare(a.dateFrom) || b.id - a.id), pageNumber, pageSize)),

  parishAnalytics: (period: HealthPeriod): Promise<ApiResult<HealthParishAnalytics>> => ok(withPeriod(PROTOTYPE_PARISH_ANALYTICS, period)),

  parishDrilldown: (parishId: number, period: HealthPeriod): Promise<ApiResult<ParishDrilldown>> => {
    void parishId
    return ok(withPeriod(PROTOTYPE_DRILLDOWN, period))
  },

  parishDirectory: (query: PageQuery): Promise<ApiResult<PagedResult<HealthParishRow>>> => {
    const text = (query.search ?? '').trim().toLowerCase()
    const rows = text === '' ? PROTOTYPE_PARISH_ROWS : PROTOTYPE_PARISH_ROWS.filter((row) => row.name.toLowerCase().includes(text))
    return ok(page(rows, query.pageNumber, query.pageSize))
  },

  clergyOptions: (): Promise<ApiResult<HealthParishOption[]>> => ok(PROTOTYPE_CLERGY_OPTIONS),

  clergyCongregations: (period: HealthPeriod): Promise<ApiResult<HealthClergyCongregations>> => ok(withPeriod(PROTOTYPE_CLERGY_CONGREGATIONS, period)),

  clergyPeople: (period: HealthPeriod): Promise<ApiResult<HealthClergyPeople>> => {
    void period
    return ok(PROTOTYPE_CLERGY_PEOPLE)
  },

  clergyAssignments: (personId: number, period: HealthPeriod): Promise<ApiResult<ClergyAssignmentRow[]>> => {
    void personId
    void period
    return ok(PROTOTYPE_CLERGY_ASSIGNMENTS)
  },

  ministriesActivities: (query: MinistriesQuery): Promise<ApiResult<HealthMinistriesActivities>> =>
    ok(withPeriod({ ...PROTOTYPE_MINISTRIES_ACTIVITIES, ministries: { ...PROTOTYPE_MINISTRIES_ACTIVITIES.ministries, rows: page(PROTOTYPE_MINISTRY_ROWS, query.pageNumber, query.pageSize) } }, query)),

  governance: (period: HealthPeriod): Promise<ApiResult<HealthGovernance>> => ok(withPeriod(PROTOTYPE_GOVERNANCE, period)),

  /** Prototype: no file is made; the page shows the notice. */
  exportReport: (report: string): Promise<ApiResult<null>> => {
    void report
    return ok<null>(null, PROTOTYPE_NOTICE)
  },
}

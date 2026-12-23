/*
 * PROTOTYPE ONLY - SAMPLE DATA. Owner override of rule F-9 for this prototype alone (2026-12-22): no backend exists for the Diocese Health Dashboard until the owner approves it.
 * Every figure, name and date below is invented to show the layout; none is a record of a real diocese. The shapes follow `Doc/Backend/DioceseHealthDashboard.md` section 3, so the real API
 * can replace `services/healthDashboardService.ts` later and this file can then be deleted. Nothing outside the service imports it.
 */
import type {
  ClergyAssignmentRow, HealthClergyCongregations, HealthGovernance, HealthLeadership, HealthMinistriesActivities, HealthOverview, HealthParishAnalytics, HealthParishOption, HealthParishRow, LeadershipAppointment,
  CongregationHistoryRow, CongregationRow, HealthClergyPeople, HealthInstitutions, InstitutionHistoryRow, InstitutionRow, MinistryRow, ParishDrilldown, PastorHistoryRow,
} from '../types/HealthDashboard.types'

export const PROTOTYPE_OVERVIEW: HealthOverview = {
  period: { fromDate: '2026-01-01', toDate: '2026-12-22' },
  comparison: { fromDate: '2025-01-01', toDate: '2025-12-22' },
  canSeePeople: true,
  canSeeFinance: true,
  kpis: [
    { key: 'totalParishes', label: 'Total Parishes', group: 'Parishes', current: 124, previous: 121, available: true, missingSource: null },
    { key: 'activeParishes', label: 'Active Parishes', group: 'Parishes', current: 119, previous: 117, available: true, missingSource: null },
    { key: 'inactiveParishes', label: 'Inactive Parishes', group: 'Parishes', current: 5, previous: 4, available: true, missingSource: null },
    { key: 'vicariates', label: 'Deaneries', group: 'Structure', current: 9, previous: 9, available: true, missingSource: null },
    { key: 'totalClergy', label: 'Total Clergy', group: 'Clergy', current: 168, previous: 171, available: true, missingSource: null },
    { key: 'diocesanPriests', label: 'Diocesan Priests', group: 'Clergy', current: 112, previous: 115, available: true, missingSource: null },
    { key: 'religiousPriests', label: 'Religious Priests', group: 'Clergy', current: 41, previous: 41, available: true, missingSource: null },
    { key: 'deacons', label: 'Deacons', group: 'Clergy', current: 14, previous: 13, available: true, missingSource: null },
    { key: 'bishops', label: 'Bishops', group: 'Clergy', current: 2, previous: 1, available: true, missingSource: null },
    { key: 'religiousInstitutes', label: 'Religious Institutes', group: 'Religious', current: 18, previous: 17, available: true, missingSource: null },
    { key: 'religiousCommunities', label: 'Religious Communities', group: 'Religious', current: 33, previous: null, available: false, missingSource: 'Community start dates are not recorded, so there is no earlier figure.' },
    { key: 'activeMinistries', label: 'Active Ministries', group: 'Ministries', current: 27, previous: 24, available: true, missingSource: null },
    { key: 'institutions', label: 'Catholic Institutions', group: 'Institutions', current: 46, previous: 44, available: true, missingSource: null },
    { key: 'totalActivities', label: 'Total Activities', group: 'Activities', current: 212, previous: 190, available: true, missingSource: null },
    { key: 'completedActivities', label: 'Completed Activities', group: 'Activities', current: 148, previous: 131, available: true, missingSource: null },
    { key: 'pendingActivities', label: 'Pending Activities', group: 'Activities', current: 31, previous: 28, available: true, missingSource: null },
    { key: 'overdueActivities', label: 'Overdue Activities', group: 'Activities', current: 9, previous: 12, available: true, missingSource: null },
  ],
  growth: [
    { year: 2022, parishes: 110, ministries: null, institutions: 40, religiousInstitutes: null, clergy: null },
    { year: 2023, parishes: 114, ministries: 19, institutions: 42, religiousInstitutes: 15, clergy: null },
    { year: 2024, parishes: 118, ministries: 22, institutions: 43, religiousInstitutes: 16, clergy: null },
    { year: 2025, parishes: 121, ministries: 24, institutions: 44, religiousInstitutes: 17, clergy: null },
    { year: 2026, parishes: 124, ministries: 27, institutions: 46, religiousInstitutes: 18, clergy: null },
  ],
  distribution: {
    parishesByVicariate: [{ name: 'North', count: 16 }, { name: 'South', count: 14 }, { name: 'East', count: 15 }, { name: 'West', count: 13 }, { name: 'Central', count: 18 }, { name: 'Coastal', count: 12 }, { name: 'Valley', count: 11 }, { name: 'Hills', count: 13 }, { name: 'Lakeside', count: 12 }],
    clergyByParish: [{ name: 'St. Mary', count: 5 }, { name: 'St. Joseph', count: 4 }, { name: 'Holy Family', count: 4 }, { name: 'St. Peter', count: 3 }, { name: 'Sacred Heart', count: 3 }, { name: 'St. Anne', count: 3 }],
    ministriesByLevel: [{ name: 'Diocese', count: 11 }, { name: 'Parish', count: 16 }],
    institutesPresence: [{ name: 'Serve 1 parish', count: 7 }, { name: 'Serve 2 to 4 parishes', count: 8 }, { name: 'Serve 5 or more', count: 3 }],
  },
  monitoring: {
    pendingApprovals: { value: null, available: false, missingSource: 'Activities have no approval workflow (submitted, approved, rejected) yet.' },
    overdueActivities: { value: 9, available: true, missingSource: null },
    parishesMissingInformation: { value: 17, available: true, missingSource: null },
    expiringDocuments: { value: null, available: false, missingSource: 'Documents carry no expiry date yet.' },
  },
  alerts: [
    { key: 'noPastor', severity: 'warning', text: '6 parishes have no assigned pastor.', tab: 'parishes' },
    { key: 'vacantOffices', severity: 'info', text: '3 diocesan offices have no current holder.', tab: 'leadership' },
    { key: 'overdue', severity: 'error', text: '9 activities are overdue.', tab: 'ministries' },
    { key: 'missingInfo', severity: 'warning', text: '17 parish profiles are missing information.', tab: 'parishes' },
  ],
  dataGaps: [
    'Clergy history by year: ordination and retirement dates are not recorded.',
    'Ministry history before 2023: no establishment dates were entered.',
    'Religious institute history before 2023: presence start dates are not recorded.',
    'Catholic membership and sacramental statistics are not aggregated by year.',
  ],
}

/* No sample photo is set: a person with no picture shows the initials of the first and last name. */
const appointment = (id: number, personName: string, designation: string, startsOn: string, endsOn: string | null, status: LeadershipAppointment['status'], extra: Partial<LeadershipAppointment> = {}): LeadershipAppointment => ({
  id, personId: id, personName, designation, designationKind: 'Bishop', appointmentAuthority: 'Apostolic See', appointedOn: startsOn, startsOn, endsOn, decreeNote: `Decree ${String(id)}/${startsOn.slice(0, 4)}`,
  previousDesignation: null, status, vision: 'A diocese where every parish is a welcoming family of disciples.', mission: 'To proclaim the Gospel, celebrate the sacraments and serve the poor in every deanery.', priorities: 'Vocations, family life, youth ministry and the care of the poor.', achievements: 'Three new parishes established, two clergy formation programs started and the pastoral plan renewed.', ...extra,
})

export const PROTOTYPE_APPOINTMENTS: LeadershipAppointment[] = [
  appointment(1, 'Most Rev. Thomas A. Whitfield', 'Diocesan Bishop', '2019-03-12', null, 'Current', { designationKind: 'Bishop' }),
  appointment(2, 'Most Rev. Robert J. Callahan', 'Diocesan Bishop', '2008-06-01', '2019-02-28', 'Former', { designationKind: 'Bishop' }),
  appointment(3, 'Most Rev. William H. Sheridan', 'Diocesan Bishop', '1994-09-14', '2008-03-31', 'Former', { designationKind: 'Bishop' }),
  appointment(4, 'Most Rev. Edmund P. Lawlor', 'Diocesan Bishop', '1981-05-02', '1994-06-30', 'Former', { designationKind: 'Bishop' }),
  appointment(5, 'Most Rev. Joseph M. Carrigan', 'Diocesan Bishop', '1968-11-20', '1981-03-31', 'Former', { designationKind: 'Bishop' }),
  appointment(6, 'Most Rev. Francis D. Harrington', 'Diocesan Bishop', '1955-04-08', '1968-09-30', 'Former', { designationKind: 'Bishop' }),
  appointment(7, 'Most Rev. Michael A. Tierney', 'Diocesan Bishop', '1943-10-15', '1955-02-28', 'Former', { designationKind: 'Bishop' }),
  appointment(8, 'Most Rev. Luis F. Ortega', 'Auxiliary Bishop', '2024-10-10', null, 'Current', { designationKind: 'Bishop' }),
  appointment(9, 'Most Rev. Anthony B. Castellano', 'Auxiliary Bishop', '2015-02-05', '2024-06-30', 'Former', { designationKind: 'Bishop' }),
  appointment(10, 'Most Rev. Dennis R. Hallahan', 'Auxiliary Bishop', '2006-07-19', '2014-12-31', 'Former', { designationKind: 'Bishop' }),
  appointment(11, 'Most Rev. Peter J. Brennan', 'Auxiliary Bishop', '1998-03-25', '2006-05-31', 'Former', { designationKind: 'Bishop' }),
  appointment(12, 'Most Rev. Leo S. Malone', 'Auxiliary Bishop', '1989-09-01', '1998-01-31', 'Former', { designationKind: 'Bishop' }),
  appointment(13, 'Rev. Msgr. Patrick O\'Connell', 'Vicar General', '2020-01-15', null, 'Current', { designationKind: 'Vicar' }),
  appointment(14, 'Rev. Msgr. Henry T. Brennan', 'Vicar General', '2014-09-01', '2019-12-31', 'Former', { designationKind: 'Vicar' }),
  appointment(15, 'Rev. Msgr. Raymond J. Doherty', 'Vicar General', '2008-08-01', '2014-08-31', 'Former', { designationKind: 'Vicar' }),
  appointment(16, 'Rev. Msgr. Thomas E. Keane', 'Vicar General', '2001-01-10', '2008-07-31', 'Former', { designationKind: 'Vicar' }),
  appointment(17, 'Rev. Msgr. Lawrence P. Hogan', 'Vicar General', '1994-10-01', '2000-12-31', 'Former', { designationKind: 'Vicar' }),
  appointment(18, 'Rev. Msgr. John B. Cassidy', 'Vicar General', '1986-06-01', '1994-09-30', 'Former', { designationKind: 'Vicar' }),
  appointment(19, 'Rev. Michael J. Kowalski', 'Chancellor', '2021-05-20', null, 'Current', { designationKind: 'Office' }),
  appointment(20, 'Rev. Stephen A. Marino', 'Chancellor', '2012-03-01', '2021-04-30', 'Former', { designationKind: 'Office' }),
  appointment(21, 'Rev. Msgr. Charles W. Dunne', 'Chancellor', '2003-09-15', '2012-02-29', 'Former', { designationKind: 'Office' }),
  appointment(22, 'Rev. Gregory L. Foley', 'Chancellor', '1995-01-05', '2003-08-31', 'Former', { designationKind: 'Office' }),
  appointment(23, 'Rev. Philip N. Gallagher', 'Chancellor', '1984-07-01', '1994-12-31', 'Former', { designationKind: 'Office' }),
  appointment(24, 'Rev. Anthony R. Delgado', 'Judicial Vicar', '2022-02-02', null, 'Current', { designationKind: 'Office' }),
  appointment(25, 'Rev. Msgr. Walter J. Pruitt', 'Judicial Vicar', '2013-05-10', '2022-01-31', 'Former', { designationKind: 'Office' }),
  appointment(26, 'Rev. Kevin M. Donnelly', 'Judicial Vicar', '2005-02-01', '2013-04-30', 'Former', { designationKind: 'Office' }),
  appointment(27, 'Rev. Msgr. Arthur L. Beck', 'Judicial Vicar', '1997-09-01', '2005-01-31', 'Former', { designationKind: 'Office' }),
  appointment(28, 'Rev. Hugh T. Mahoney', 'Judicial Vicar', '1988-03-15', '1997-08-31', 'Former', { designationKind: 'Office' }),
]

export const PROTOTYPE_LEADERSHIP: Omit<HealthLeadership, 'timeline' | 'roles'> = {
  period: PROTOTYPE_OVERVIEW.period,
  comparison: PROTOTYPE_OVERVIEW.comparison,
  current: [
    { personId: 1, personName: 'Most Rev. Thomas A. Whitfield', designation: 'Diocesan Bishop', startsOn: '2019-03-12', recorded: true, appointmentAuthority: 'Apostolic See', },
    { personId: 7, personName: 'Most Rev. Luis F. Ortega', designation: 'Auxiliary Bishop', startsOn: '2024-10-10', recorded: true, appointmentAuthority: 'Apostolic See', },
    { personId: 3, personName: 'Rev. Msgr. Patrick O\'Connell', designation: 'Vicar General', startsOn: '2020-01-15', recorded: true, appointmentAuthority: 'Diocesan Bishop', },
    { personId: 5, personName: 'Rev. Michael J. Kowalski', designation: 'Chancellor', startsOn: '2021-05-20', recorded: true, appointmentAuthority: 'Diocesan Bishop', },
    { personId: 6, personName: 'Rev. Anthony R. Delgado', designation: 'Judicial Vicar', startsOn: '2022-02-02', recorded: true, appointmentAuthority: 'Diocesan Bishop', },
    { personId: 8, personName: 'Ms. Maria L. Gonzales', designation: 'Finance Officer', startsOn: null, recorded: false, appointmentAuthority: null, },
  ],
}

export const PROTOTYPE_PASTOR_HISTORY: PastorHistoryRow[] = [
  { personName: 'Rev. Joseph Nguyen', parishId: 1, parishName: 'St. Mary', role: 'Parish Priest', dateFrom: '2021-07-01', dateTo: null, },
  { personName: 'Rev. Francis X. Murphy', parishId: 1, parishName: 'St. Mary', role: 'Parish Priest', dateFrom: '2012-07-01', dateTo: '2021-06-30', },
  { personName: 'Rev. Gerald T. Walsh', parishId: 1, parishName: 'St. Mary', role: 'Parish Priest', dateFrom: '2001-07-01', dateTo: '2012-06-30', },
  { personName: 'Rev. Msgr. Brendan O\'Hara', parishId: 1, parishName: 'St. Mary', role: 'Parish Priest', dateFrom: '1990-07-01', dateTo: '2001-06-30', },
  { personName: 'Rev. Joseph P. Mullen', parishId: 1, parishName: 'St. Mary', role: 'Parish Priest', dateFrom: '1976-07-01', dateTo: '1988-12-31', },
  { personName: 'Rev. Daniel Okafor', parishId: 2, parishName: 'St. Joseph', role: 'Parish Priest', dateFrom: '2025-01-10', dateTo: null, },
  { personName: 'Rev. Aloysius Pereira', parishId: 2, parishName: 'St. Joseph', role: 'Parish Priest', dateFrom: '2014-07-01', dateTo: '2024-12-31', },
  { personName: 'Rev. Martin J. Boyle', parishId: 2, parishName: 'St. Joseph', role: 'Parish Priest', dateFrom: '2004-07-01', dateTo: '2014-06-30', },
  { personName: 'Rev. Rocco D. Santoro', parishId: 2, parishName: 'St. Joseph', role: 'Parish Priest', dateFrom: '1995-07-01', dateTo: '2004-06-30', },
  { personName: 'Rev. Kenneth F. Lyons', parishId: 2, parishName: 'St. Joseph', role: 'Parish Priest', dateFrom: '1984-07-01', dateTo: '1995-06-30', },
  { personName: 'Rev. Paul Rossi', parishId: 3, parishName: 'Holy Family', role: 'Parish Priest', dateFrom: '2018-08-15', dateTo: null, },
  { personName: 'Rev. Vincent Dsouza', parishId: 3, parishName: 'Holy Family', role: 'Parish Priest', dateFrom: '1979-07-01', dateTo: '1987-06-30', },
  { personName: 'Rev. Terrence G. Moran', parishId: 3, parishName: 'Holy Family', role: 'Parish Priest', dateFrom: '2008-07-01', dateTo: '2018-08-14', },
  { personName: 'Rev. Dominic A. Ferraro', parishId: 3, parishName: 'Holy Family', role: 'Parish Priest', dateFrom: '1998-07-01', dateTo: '2008-06-30', },
  { personName: 'Rev. Owen R. Kearney', parishId: 3, parishName: 'Holy Family', role: 'Parish Priest', dateFrom: '1987-07-01', dateTo: '1998-06-30', },
  { personName: 'Rev. Edward Lang', parishId: 4, parishName: 'St. Peter', role: 'Parish Priest', dateFrom: '2016-01-05', dateTo: null, },
  { personName: 'Rev. Robert E. Quinlan', parishId: 4, parishName: 'St. Peter', role: 'Parish Priest', dateFrom: '2006-07-01', dateTo: '2015-12-31', },
  { personName: 'Rev. Walter S. Nowak', parishId: 4, parishName: 'St. Peter', role: 'Parish Priest', dateFrom: '1996-07-01', dateTo: '2006-06-30', },
  { personName: 'Rev. Brian T. Coyle', parishId: 4, parishName: 'St. Peter', role: 'Parish Priest', dateFrom: '1972-07-01', dateTo: '1983-06-30', },
  { personName: 'Rev. Cyril H. Bannon', parishId: 4, parishName: 'St. Peter', role: 'Parish Priest', dateFrom: '1983-07-01', dateTo: '1994-12-31', },
  { personName: 'Rev. Mark Fitzgerald', parishId: 5, parishName: 'Sacred Heart', role: 'Parish Priest', dateFrom: '2023-09-01', dateTo: null, },
  { personName: 'Rev. Ignatius T. Varghese', parishId: 5, parishName: 'Sacred Heart', role: 'Parish Priest', dateFrom: '2013-07-01', dateTo: '2023-08-31', },
  { personName: 'Rev. Colm P. Gilligan', parishId: 5, parishName: 'Sacred Heart', role: 'Parish Priest', dateFrom: '2003-07-01', dateTo: '2013-06-30', },
  { personName: 'Rev. Raymond A. Pellegrino', parishId: 5, parishName: 'Sacred Heart', role: 'Parish Priest', dateFrom: '1993-07-01', dateTo: '2003-06-30', },
  { personName: 'Rev. Hubert L. Stanton', parishId: 5, parishName: 'Sacred Heart', role: 'Parish Priest', dateFrom: '1981-07-01', dateTo: '1993-06-30', },
  { personName: 'Rev. Samuel Torres', parishId: 6, parishName: 'St. Anne', role: 'Parish Priest', dateFrom: '2024-07-01', dateTo: null, },
  { personName: 'Rev. Andrew K. Whelan', parishId: 6, parishName: 'St. Anne', role: 'Parish Priest', dateFrom: '2015-07-01', dateTo: '2024-06-30', },
  { personName: 'Rev. Lucian M. Ferreira', parishId: 6, parishName: 'St. Anne', role: 'Parish Priest', dateFrom: '2005-07-01', dateTo: '2015-06-30', },
  { personName: 'Rev. Declan J. Rooney', parishId: 6, parishName: 'St. Anne', role: 'Parish Priest', dateFrom: '1994-07-01', dateTo: '2005-06-30', },
  { personName: 'Rev. Alphonse G. Bertrand', parishId: 6, parishName: 'St. Anne', role: 'Parish Priest', dateFrom: '1982-07-01', dateTo: '1994-06-30', },
]

export const PROTOTYPE_PARISH_OPTIONS: HealthParishOption[] = [
  { id: 1, name: 'St. Mary' }, { id: 2, name: 'St. Joseph' }, { id: 3, name: 'Holy Family' }, { id: 4, name: 'St. Peter' }, { id: 5, name: 'Sacred Heart' }, { id: 6, name: 'St. Anne' },
]

export const PROTOTYPE_CLERGY_OPTIONS: HealthParishOption[] = Array.from({ length: 6 }, (_, index) => ({ id: index + 1, name: ['Rev. Joseph Nguyen', 'Rev. Francis X. Murphy', 'Rev. Daniel Okafor', 'Rev. Paul Rossi', 'Rev. Vincent Dsouza', 'Rev. Edward Lang'][index] ?? 'Rev. Priest' }))

export const PROTOTYPE_PARISH_ROWS: HealthParishRow[] = PROTOTYPE_PARISH_OPTIONS.map((parish, index) => ({
  id: parish.id, code: `P-${String(100 + parish.id)}`, name: parish.name, vicariateName: ['North', 'South', 'East', 'West', 'Central', 'Coastal'][index] ?? null, establishedOn: `${String(1900 + index * 17)}-05-01`, pastorName: PROTOTYPE_PASTOR_HISTORY.find((row) => row.parishId === parish.id && row.dateTo === null)?.personName ?? null, priestCount: PROTOTYPE_PASTOR_HISTORY.filter((row) => row.parishId === parish.id).length,
}))

export const PROTOTYPE_PARISH_ANALYTICS: HealthParishAnalytics = {
  period: PROTOTYPE_OVERVIEW.period,
  comparison: PROTOTYPE_OVERVIEW.comparison,
  lifecycle: { opening: 121, established: 4, reopened: 1, closed: 1, suppressed: 0, mergedAway: 1, closing: 124, missionParishes: 8 },
  comparisonLifecycle: { opening: 118, established: 4, reopened: 0, closed: 1, suppressed: 0, mergedAway: 0, closing: 121, missionParishes: 8 },
  byYear: [
    { year: 2022, closingCount: 110, established: 3, closed: 1 },
    { year: 2023, closingCount: 114, established: 5, closed: 1 },
    { year: 2024, closingCount: 118, established: 5, closed: 1 },
    { year: 2025, closingCount: 121, established: 4, closed: 1 },
    { year: 2026, closingCount: 124, established: 5, closed: 2 },
  ],
  byVicariate: PROTOTYPE_OVERVIEW.distribution.parishesByVicariate,
  withoutPastor: [{ parishId: 2, parishName: 'St. Joseph', vicariateName: 'South' }, { parishId: 7, parishName: 'St. Luke', vicariateName: 'Hills' }, { parishId: 8, parishName: 'St. Paul', vicariateName: 'Valley' }],
  profileCompleteness: [{ field: 'Website', missingCount: 41 }, { field: 'Landline', missingCount: 29 }, { field: 'Pastor', missingCount: 6 }, { field: 'History', missingCount: 17 }],
  dataQuality: [{ parishId: 90, parishName: 'St. Cecilia (Closed)', note: 'Deleted with no recorded date' }],
}

export const PROTOTYPE_DRILLDOWN: ParishDrilldown = {
  period: PROTOTYPE_OVERVIEW.period,
  comparison: PROTOTYPE_OVERVIEW.comparison,
  profile: { code: 'P-101', patron: 'Blessed Virgin Mary', deanery: 'North', establishedOn: '1900-05-01', city: 'Springfield', mobile: '(555) 010-0101', email: 'office@stmary.example.org', pastor: 'Rev. Joseph Nguyen' },
  lifecycleEvents: [{ id: 1, eventType: 1, eventTypeName: 'Established', effectiveOn: '1900-05-01', relatedParishName: null, decreeNote: 'Decree 1/1900' }],
  pastors: PROTOTYPE_PASTOR_HISTORY.filter((row) => row.parishId === 1),
  clergy: [{ personName: 'Rev. Joseph Nguyen', role: 'Pastor' }, { personName: 'Deacon James Whitaker', role: 'Deacon' }],
  ministries: [{ name: 'Youth Ministry', kind: 'Parish', isActive: true }, { name: 'Family Ministry', kind: 'Parish', isActive: true }],
  activities: [{ title: 'Parish Mission Week', startsAt: '2026-03-14T18:00:00', status: 'Completed' }, { title: 'Advent Retreat', startsAt: '2026-12-05T09:00:00', status: 'In Progress' }],
  congregations: [{ name: 'Sisters Of Charity' }],
  gaps: ['Parish councils and organizations are not recorded for the diocese view.', 'Sacramental and membership statistics are not aggregated by year.', 'Documents and approvals have no source yet.'],
}

export const PROTOTYPE_CLERGY_CONGREGATIONS: HealthClergyCongregations = {
  period: PROTOTYPE_OVERVIEW.period,
  comparison: PROTOTYPE_OVERVIEW.comparison,
  canSeePeople: true,
  clergy: {
    byCategory: [
      { key: 'diocesanPriests', label: 'Diocesan Priests', count: 112, available: true, missingSource: null },
      { key: 'religiousPriests', label: 'Religious Priests', count: 41, available: true, missingSource: null },
      { key: 'deacons', label: 'Deacons', count: 14, available: true, missingSource: null },
      { key: 'seminarians', label: 'Seminarians', count: 23, available: true, missingSource: null },
      { key: 'activePriests', label: 'Active Priests', count: 139, available: true, missingSource: null },
      { key: 'retiredPriests', label: 'Retired Priests', count: null, available: false, missingSource: 'Retirement is not recorded for a priest.' },
    ],
    vacantAssignments: [{ parishId: 2, parishName: 'St. Joseph', note: 'Administrator in charge' }, { parishId: 7, parishName: 'St. Luke', note: null }],
    multipleParish: [{ personId: 4, personName: 'Rev. Paul Rossi', parishCount: 3 }, { personId: 6, personName: 'Rev. Edward Lang', parishCount: 2 }],
  },
  institutes: {
    total: 18,
    rows: [
      { id: 1, name: 'Sisters Of Charity', manageBy: 'Religious Women', parishesServed: 9, communities: 4, members: 46, isActive: true },
      { id: 2, name: 'Brothers Of Mercy', manageBy: 'Religious Men', parishesServed: 6, communities: 3, members: 28, isActive: true },
      { id: 3, name: 'Missionary Fathers', manageBy: 'Religious Men', parishesServed: 5, communities: 2, members: 19, isActive: true },
      { id: 4, name: 'Teaching Sisters', manageBy: 'Religious Women', parishesServed: 4, communities: 2, members: 22, isActive: true },
      { id: 5, name: 'Contemplative Sisters Of Nazareth', manageBy: 'Religious Women', parishesServed: 1, communities: 1, members: 12, isActive: false },
      { id: 6, name: 'Servants Of The Poor', manageBy: 'Religious Women', parishesServed: 3, communities: 2, members: 15, isActive: true },
    ],
  },
}

export const PROTOTYPE_CLERGY_ASSIGNMENTS: ClergyAssignmentRow[] = [
  { parishName: 'Holy Family', role: 'Parish Priest', dateFrom: '2018-08-15', dateTo: null },
  { parishName: 'St. Peter', role: 'Parish Priest', dateFrom: '2024-01-01', dateTo: null },
  { parishName: 'St. Anne', role: 'Associate Pastor', dateFrom: '2012-06-01', dateTo: '2018-08-14' },
]

export const PROTOTYPE_MINISTRY_ROWS: MinistryRow[] = [
  { id: 1, name: 'Finance Council', kind: 'Council', level: 'Diocese', isActive: true, establishedOn: '2005-01-01', members: 9 },
  { id: 2, name: 'Presbyteral Council', kind: 'Council', level: 'Diocese', isActive: true, establishedOn: '2005-01-01', members: 14 },
  { id: 3, name: 'Diocesan Pastoral Council', kind: 'Council', level: 'Diocese', isActive: true, establishedOn: '2007-03-01', members: 21 },
  { id: 4, name: 'Vocations Ministry', kind: 'Commission', level: 'Diocese', isActive: true, establishedOn: '2010-09-01', members: 8 },
  { id: 5, name: 'Youth Ministry', kind: 'Association', level: 'Parish', isActive: true, establishedOn: '2015-02-01', members: 32 },
  { id: 6, name: 'Family Ministry', kind: 'Association', level: 'Parish', isActive: true, establishedOn: '2016-02-01', members: 27 },
  { id: 7, name: 'Pro-Life Ministry', kind: 'Community', level: 'Parish', isActive: false, establishedOn: null, members: 11 },
]

export const PROTOTYPE_MINISTRIES_ACTIVITIES: Omit<HealthMinistriesActivities, 'ministries'> & { ministries: Omit<HealthMinistriesActivities['ministries'], 'rows'> } = {
  period: PROTOTYPE_OVERVIEW.period,
  comparison: PROTOTYPE_OVERVIEW.comparison,
  canSeeFinance: true,
  ministries: { byLevel: PROTOTYPE_OVERVIEW.distribution.ministriesByLevel, byKind: [{ name: 'Council', count: 3 }, { name: 'Commission', count: 6 }, { name: 'Community', count: 8 }, { name: 'Association', count: 10 }] },
  activities: {
    total: 212,
    byStatus: [{ name: 'Planned', count: 24 }, { name: 'Pending', count: 31 }, { name: 'In Progress', count: 14 }, { name: 'Completed', count: 148 }, { name: 'Postponed', count: 5 }, { name: 'Cancelled', count: 6 }],
    plannedVsCompleted: [{ month: 'Jan', planned: 14, completed: 12 }, { month: 'Feb', planned: 18, completed: 15 }, { month: 'Mar', planned: 22, completed: 19 }, { month: 'Apr', planned: 20, completed: 17 }, { month: 'May', planned: 19, completed: 16 }, { month: 'Jun', planned: 16, completed: 13 }],
    overdue: [{ id: 1, title: 'Catechist Training Day', startsAt: '2026-10-10T09:00:00', ministryName: 'Youth Ministry' }, { id: 2, title: 'Food Drive', startsAt: '2026-11-02T10:00:00', ministryName: 'Family Ministry' }],
    outcomes: [{ id: 3, title: 'Parish Mission Week', resultsAchieved: 'Outcome: 320 attended.' }, { id: 4, title: 'Vocations Day', resultsAchieved: 'Outcome: 18 inquirers.' }],
  },
  budget: { available: true, expenses: 48250 },
  approval: { available: false, missingSource: 'Activities have no approval workflow (submitted, approved, rejected), approving authority or approved budget yet.' },
}

export const PROTOTYPE_GOVERNANCE: HealthGovernance = {
  period: PROTOTYPE_OVERVIEW.period,
  comparison: PROTOTYPE_OVERVIEW.comparison,
  bodies: [
    { id: 1, name: 'Finance Council', kind: 'Council', members: 9, isActive: true, lastMeeting: '2026-11-18' },
    { id: 2, name: 'Presbyteral Council', kind: 'Council', members: 14, isActive: true, lastMeeting: '2026-10-21' },
    { id: 3, name: 'Diocesan Pastoral Council', kind: 'Council', members: 21, isActive: true, lastMeeting: null },
    { id: 4, name: 'Liturgy Commission', kind: 'Commission', members: 8, isActive: true, lastMeeting: '2026-09-09' },
  ],
  offices: [{ name: 'Chancery', holders: 4 }, { name: 'Tribunal', holders: 3 }, { name: 'Finance Office', holders: 2 }],
  documents: { available: false, missingSource: 'Policies, pastoral plans, decrees and annual reports are not stored with an expiry date yet.' },
  approvals: { available: false, missingSource: 'There is no approval record table yet.' },
  auditLog: { available: false, missingSource: 'The portal has no audit log screen yet.' },
  reports: [{ key: 'parishes', label: 'Parish Directory' }, { key: 'leadership', label: 'Leadership History' }, { key: 'activities', label: 'Activities Summary' }],
}

const sisters = ['Sr. Margaret Ann Doyle', 'Sr. Teresa Maria Alvarez', 'Sr. Catherine Obi', 'Sr. Helen Joseph Park', 'Sr. Rosemary Quinn']
const brothers = ['Br. Anthony Marsh', 'Br. Luke Fernandez', 'Br. Stephen Okoye', 'Br. Martin Kelly', 'Br. Peter Novak']

/** The congregations of the list: the basic details and the current provincial superior. */
export const PROTOTYPE_CONGREGATIONS: CongregationRow[] = [
  { id: 1, name: 'Sisters Of Charity', manageBy: 'Religious Women', provincialSuperior: sisters[0] ?? null, establishedOn: '1949-09-08', parishesServed: 9, communities: 4, isActive: true },
  { id: 2, name: 'Brothers Of Mercy', manageBy: 'Religious Men', provincialSuperior: brothers[0] ?? null, establishedOn: '1957-03-19', parishesServed: 6, communities: 3, isActive: true },
  { id: 3, name: 'Missionary Fathers', manageBy: 'Religious Men', provincialSuperior: 'Rev. Cornelius Byrne', establishedOn: '1962-11-01', parishesServed: 5, communities: 2, isActive: true },
  { id: 4, name: 'Teaching Sisters', manageBy: 'Religious Women', provincialSuperior: sisters[1] ?? null, establishedOn: '1971-08-15', parishesServed: 4, communities: 2, isActive: true },
  { id: 5, name: 'Contemplative Sisters Of Nazareth', manageBy: 'Religious Women', provincialSuperior: null, establishedOn: '1985-02-02', parishesServed: 1, communities: 1, isActive: false },
  { id: 6, name: 'Servants Of The Poor', manageBy: 'Religious Women', provincialSuperior: sisters[2] ?? null, establishedOn: '1993-06-24', parishesServed: 3, communities: 2, isActive: true },
]

/** The history of each congregation in the diocese: provincial superiors (a leadership term, newest first) and the communities it opened in parishes. */
export const PROTOTYPE_CONGREGATION_HISTORY: Record<number, CongregationHistoryRow[]> = Object.fromEntries(PROTOTYPE_CONGREGATIONS.map((congregation) => {
  const names = congregation.manageBy === 'Religious Men' ? brothers : sisters
  const start = Number(congregation.establishedOn?.slice(0, 4) ?? '2000')
  const rows: CongregationHistoryRow[] = [
    { id: 1, title: 'Provincial Superior', place: null, personName: names[0] ?? null, dateFrom: `${String(start + 60)}-01-01`, dateTo: null, note: 'Current term.' },
    { id: 2, title: 'Provincial Superior', place: null, personName: names[1] ?? null, dateFrom: `${String(start + 48)}-01-01`, dateTo: `${String(start + 59)}-12-31`, note: null },
    { id: 3, title: 'Community Opened', place: 'St. Mary', personName: names[2] ?? null, dateFrom: `${String(start + 20)}-08-15`, dateTo: null, note: 'Local superior of the community.' },
    { id: 5, title: 'Provincial Superior', place: null, personName: names[4] ?? null, dateFrom: `${String(start + 36)}-01-01`, dateTo: `${String(start + 47)}-12-31`, note: null },
    { id: 6, title: 'Community Opened', place: 'St. Joseph', personName: names[1] ?? null, dateFrom: `${String(start + 12)}-09-01`, dateTo: null, note: 'The community serves the parish school.' },
    { id: 4, title: 'Community Opened', place: 'Holy Family', personName: names[3] ?? null, dateFrom: `${String(start + 5)}-09-01`, dateTo: `${String(start + 30)}-06-30`, note: 'The community was withdrawn.' },
  ]
  return [congregation.id, rows]
}))

//#region Institutions and schools
export const PROTOTYPE_INSTITUTIONS_SUMMARY: HealthInstitutions = {
  kpis: [
    { key: 'institutions', label: 'Catholic Institutions', group: 'Institutions', current: 46, previous: 46, available: true, missingSource: null },
    { key: 'schools', label: 'Catholic Schools', group: 'Institutions', current: 28, previous: 29, available: true, missingSource: null },
    { key: 'students', label: 'Students Enrolled', group: 'Institutions', current: 10740, previous: 10900, available: true, missingSource: null },
    { key: 'teachers', label: 'Teachers', group: 'Institutions', current: 790, previous: 801, available: true, missingSource: null },
    { key: 'healthcare', label: 'Hospitals And Clinics', group: 'Institutions', current: 4, previous: 4, available: true, missingSource: null },
    { key: 'charities', label: 'Charities And Social Services', group: 'Institutions', current: 8, previous: 7, available: true, missingSource: null },
  ],
  byType: [
    { name: 'Elementary Schools', count: 22 }, { name: 'High Schools', count: 6 }, { name: 'Hospitals And Clinics', count: 4 }, { name: 'Charities', count: 8 }, { name: 'Retreat Centers', count: 3 }, { name: 'Campus Ministries', count: 3 },
  ],
  byLevel: [
    { level: 'Elementary (Pre-K To Grade 8)', schools: 22, students: 6840, teachers: 480 },
    { level: 'High School (Grades 9 To 12)', schools: 6, students: 3900, teachers: 310 },
  ],
  enrolmentByYear: [{ year: 2022, students: 11900 }, { year: 2023, students: 11500 }, { year: 2024, students: 11150 }, { year: 2025, students: 10900 }, { year: 2026, students: 10740 }],
}

/** [id, name, type, parish id, year established, current head, students, active]. */
const INSTITUTION_SEED: readonly [number, string, string, number, number, string, number | null, boolean][] = [
  [1, 'St. Mary Elementary School', 'Elementary School', 1, 1948, 'Mrs. Patricia Hallahan', 412, true],
  [2, 'St. Joseph Elementary School', 'Elementary School', 2, 1955, 'Mr. Thomas Brennan', 368, true],
  [3, 'Holy Family Catholic Academy', 'Elementary School', 3, 1962, 'Dr. Linda Castellano', 295, true],
  [4, 'Bishop Hartley High School', 'High School', 4, 1958, 'Mr. Michael Donnelly', 840, true],
  [5, 'Sacred Heart High School', 'High School', 5, 1971, 'Mrs. Angela Moretti', 655, true],
  [6, 'St. Anne Elementary School', 'Elementary School', 6, 1966, 'Mrs. Karen Whitfield', 238, true],
  [7, 'Mercy Hospital', 'Hospital', 1, 1921, 'Ms. Elena Vargas', null, true],
  [8, 'Catholic Charities Family Center', 'Charity', 2, 1983, 'Mr. Robert Sullivan', null, true],
  [9, 'St. Francis Retreat Center', 'Retreat Center', 5, 1976, 'Fr. Gregory Walsh', null, true],
  [10, 'St. Peter Elementary School', 'Elementary School', 4, 1951, 'Mr. David Kowalski', 190, true],
  [11, 'Newman Center At The State University', 'Campus Ministry', 3, 1989, 'Rev. Anthony Delgado', null, true],
  [12, 'St. Joseph Soup Kitchen', 'Charity', 6, 1994, 'Ms. Dolores Mendez', null, true],
]

const INSTITUTION_HEADS = ['Mrs. Eileen Carmody', 'Mr. Paul Ferraro', 'Mrs. Joan Lindqvist', 'Dr. Raymond Okonkwo', 'Mrs. Susan Delaney']
const FOUNDING_PASTORS = ['Rev. Cornelius Byrne', 'Rev. Edward Lang', 'Rev. Paul Rossi', 'Rev. Daniel Okafor']

export const PROTOTYPE_INSTITUTION_ROWS: InstitutionRow[] = INSTITUTION_SEED.map(([id, name, typeName, parishId, year, headName, enrolment, isActive]) => {
  const parish = PROTOTYPE_PARISH_ROWS.find((row) => row.id === parishId)
  return { id, name, typeName, parishName: parish?.name ?? null, vicariateName: parish?.vicariateName ?? null, headName, enrolment, establishedOn: `${String(year)}-08-15`, isActive }
})

/** The history of each institution: its opening, four leadership terms (newest first, the current one open) and a building project. */
export const PROTOTYPE_INSTITUTION_HISTORY: Record<number, InstitutionHistoryRow[]> = Object.fromEntries(INSTITUTION_SEED.map(([id, , typeName, , year, headName], index) => {
  const role = typeName.includes('School') ? 'Principal' : 'Director'
  const span = 11
  const pastor = FOUNDING_PASTORS[index % FOUNDING_PASTORS.length] ?? null
  const rows: InstitutionHistoryRow[] = [
    { id: 1, title: 'Opened', personName: pastor, dateFrom: `${String(year)}-08-15`, dateTo: null, note: 'Founded by the parish with the approval of the bishop.' },
    { id: 2, title: `${role} (First)`, personName: INSTITUTION_HEADS[index % 5] ?? null, dateFrom: `${String(year)}-08-15`, dateTo: `${String(year + span)}-06-30`, note: null },
    { id: 3, title: `${role} (Second)`, personName: INSTITUTION_HEADS[(index + 1) % 5] ?? null, dateFrom: `${String(year + span)}-07-01`, dateTo: `${String(year + span * 2)}-06-30`, note: null },
    { id: 4, title: 'Building Expanded', personName: pastor, dateFrom: `${String(year + span * 2)}-09-01`, dateTo: `${String(year + span * 2 + 1)}-05-31`, note: 'A new wing was built with funds from the parish campaign.' },
    { id: 5, title: `${role} (Third)`, personName: INSTITUTION_HEADS[(index + 2) % 5] ?? null, dateFrom: `${String(year + span * 2)}-07-01`, dateTo: `${String(year + span * 3)}-06-30`, note: null },
    { id: 6, title: `${role} (Current)`, personName: headName, dateFrom: `${String(year + span * 3)}-07-01`, dateTo: null, note: 'Current term.' },
  ]
  return [id, rows]
}))
//#endregion

//#region Seminarians, transfers and staff
export const PROTOTYPE_CLERGY_PEOPLE: HealthClergyPeople = {
  seminarians: {
    total: 23,
    ordinationsThisYear: 3,
    byYear: [{ name: 'College', count: 6 }, { name: 'Pre-Theology', count: 5 }, { name: 'First Theology', count: 4 }, { name: 'Second Theology', count: 4 }, { name: 'Third Theology', count: 2 }, { name: 'Fourth Theology', count: 2 }],
    rows: [
      { id: 1, name: 'Michael Anthony Reyes', formationYear: 'Fourth Theology', seminary: 'St. Gregory Seminary', sponsoringParish: 'St. Mary', expectedOrdination: '2027-05-29' },
      { id: 2, name: 'Thomas Joseph Nguyen', formationYear: 'Fourth Theology', seminary: 'St. Gregory Seminary', sponsoringParish: 'Holy Family', expectedOrdination: '2027-05-29' },
      { id: 3, name: 'Daniel Patrick Murphy', formationYear: 'Third Theology', seminary: 'Mount St. Joseph Seminary', sponsoringParish: 'St. Peter', expectedOrdination: '2028-05-27' },
      { id: 4, name: 'Joseph Francis Okafor', formationYear: 'Second Theology', seminary: 'Mount St. Joseph Seminary', sponsoringParish: 'Sacred Heart', expectedOrdination: '2029-05-26' },
      { id: 5, name: 'Andrew Luke Castellano', formationYear: 'First Theology', seminary: 'St. Gregory Seminary', sponsoringParish: 'St. Anne', expectedOrdination: '2030-05-25' },
      { id: 6, name: 'Matthew David Kowalski', formationYear: 'Pre-Theology', seminary: 'Holy Trinity College Seminary', sponsoringParish: 'St. Joseph', expectedOrdination: null },
      { id: 7, name: 'Christopher Paul Delgado', formationYear: 'College', seminary: 'Holy Trinity College Seminary', sponsoringParish: null, expectedOrdination: null },
    ],
  },
  transfers: {
    completed: 9,
    pending: 2,
    planned: 4,
    rows: [
      { id: 1, personId: 4, priestName: 'Rev. Paul Rossi', fromParish: 'Holy Family', toParish: 'St. Peter', effectiveOn: '2026-07-01', status: 'Completed' },
      { id: 2, personId: 6, priestName: 'Rev. Edward Lang', fromParish: 'St. Anne', toParish: 'Sacred Heart', effectiveOn: '2026-07-01', status: 'Completed' },
      { id: 3, personId: 1, priestName: 'Rev. Joseph Nguyen', fromParish: 'St. Mary', toParish: 'St. Joseph', effectiveOn: '2026-07-01', status: 'Completed' },
      { id: 4, personId: 2, priestName: 'Rev. Francis X. Murphy', fromParish: 'St. Joseph', toParish: 'Holy Family', effectiveOn: '2026-12-15', status: 'Pending' },
      { id: 5, personId: 3, priestName: 'Rev. Daniel Okafor', fromParish: 'Sacred Heart', toParish: 'St. Mary', effectiveOn: '2027-01-10', status: 'Pending' },
      { id: 6, personId: 5, priestName: 'Rev. Vincent Dsouza', fromParish: 'St. Peter', toParish: 'St. Anne', effectiveOn: '2027-07-01', status: 'Planned' },
    ],
  },
  staff: { total: 212, diocesanOffice: 64, parish: 148, byDepartment: [{ name: 'Chancery', count: 14 }, { name: 'Finance', count: 11 }, { name: 'Education', count: 15 }, { name: 'Tribunal', count: 8 }, { name: 'Communications', count: 6 }, { name: 'Pastoral Services', count: 10 }] },
}
//#endregion

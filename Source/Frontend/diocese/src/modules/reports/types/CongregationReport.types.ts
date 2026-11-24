import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The congregation columns every row of the Congregation Report carries (`CongregationReportBaseResult`): the presence and its congregation, diocese and province. */
export interface CongregationReportBase {
  presenceId: number
  congregationId: number
  congregationName: string
  abbreviation: string | null
  /** 1 Men, 2 Women. */
  congregationType: number
  dioceseName: string
  provinceName: string | null
}

/** One row of the Summary tab (`CongregationSummaryResult`): the counts of one congregation in the diocese. */
export interface CongregationSummaryRow extends CongregationReportBase {
  /** 1 Present, 2 Withdrawn. */
  presenceStatus: number
  houseCount: number
  /** Members with status 1 to 5. */
  memberCount: number
  statusActiveCount: number
  statusInFormationCount: number
  statusRetiredCount: number
  statusInfirmCount: number
  statusExclaustratedCount: number
  statusLeftCount: number
  statusDeceasedCount: number
  /** In formation by the RC3 rule (status In Formation, or Active and neither perpetually professed nor ordained). */
  inFormationCount: number
  awayNowCount: number
  overdueCount: number
  workCount: number
  parishCount: number
}

/** The member columns of a row of the Away & Overdue and Assignments Ending tabs; `id` is the absence or the assignment. */
export interface CongregationReportMember extends CongregationReportBase {
  id: number
  memberId: number
  firstName: string
  lastName: string
}

/** One row of the Away & Overdue tab (`CongregationAwayMemberResult`): `daysOverdue` is `null` when the member is not overdue; `absenceStatus` 2 Away, 3 Overdue. */
export interface CongregationAwayRow extends CongregationReportMember {
  absencePurposeName: string
  countryName: string
  city: string | null
  hostInstitution: string | null
  contactPhone: string | null
  contactEmail: string | null
  startDate: string
  expectedReturnDate: string | null
  daysOverdue: number | null
  isAbroad: boolean
  absenceStatus: number
}

/** One row of the Assignments Ending tab (`CongregationAssignmentEndingResult`): `daysLeft` is negative when overdue; `assignmentStatus` 2 Ending Soon, 3 Overdue. */
export interface CongregationAssignmentEndingRow extends CongregationReportMember {
  assignmentKind: number
  targetName: string | null
  roleName: string
  startDate: string
  expectedEndDate: string
  daysLeft: number
  assignmentStatus: number
}

/** One row of the Houses tab (`CongregationHouseReportResult`). */
export interface CongregationHouseReportRow extends CongregationReportBase {
  id: number
  name: string
  houseTypeName: string
  parishName: string | null
  city: string | null
  localSuperiorName: string | null
  residentCount: number
  establishedOn: string | null
  isActive: boolean
}

/** One row of the Works tab (`CongregationWorkReportResult`). */
export interface CongregationWorkReportRow extends CongregationReportBase {
  id: number
  name: string
  workTypeName: string
  parishName: string | null
  city: string | null
  headName: string | null
  startedOn: string | null
  isActive: boolean
}

/** The query every tab shares: the paging, sort and search, and the type (1 Men, 2 Women; none = both). */
export interface CongregationReportQuery extends PageQuery {
  congregationType?: number
}

/** The query of the Summary tab: the shared query and the presence status (1 Present, 2 Withdrawn). */
export interface CongregationSummaryQuery extends CongregationReportQuery {
  status?: number
}

/** The query of the Away & Overdue tab: the status (1 Away Now, the default; 2 Overdue) and the abroad flag. */
export interface CongregationAwayQuery extends CongregationReportQuery {
  status?: number
  isAbroad?: boolean
}

/** The query of the Assignments Ending tab: the status (1 Ending Soon, 2 Overdue; none = both) and the window in days. */
export interface CongregationAssignmentEndingQuery extends CongregationReportQuery {
  status?: number
  days: number
}

/** The query of the Houses and Works tabs: the active flag (none = both). */
export interface CongregationPlaceQuery extends CongregationReportQuery {
  isActive?: boolean
}

/** The tabs of the Congregation Report. */
export type CongregationReportTabKey = 'summary' | 'away' | 'assignmentsEnding' | 'houses' | 'works'

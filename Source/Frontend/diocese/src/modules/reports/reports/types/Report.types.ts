import type { PageQuery } from '@app/api/unwrapEnvelope'

/** One parish of the Directory report, Parishes tab (`DirectoryParishResult`): `pastors` is one text ("Fr A (Pastor); Fr B (Associate Pastor)"), or `null`. */
export interface DirectoryParish {
  id: number
  name: string
  code: string | null
  city: string | null
  stateName: string | null
  phone: string | null
  email: string | null
  vicariateName: string | null
  pastors: string | null
}

/** One mission parish of the Directory report: `parishName` is its main parish. */
export interface DirectoryMissionParish {
  id: number
  name: string
  code: string | null
  parishName: string | null
  city: string | null
}

/** One active association of the Directory report: `officeBearers` is one text (Director, President, Vice President, Secretary and Treasurer), or `null`. */
export interface DirectoryAssociation {
  id: number
  name: string
  memberCount: number
  officeBearers: string | null
}

/** One active community of the Directory report: `president` is the active President(s), or `null`. */
export interface DirectoryCommunity {
  id: number
  name: string
  memberCount: number
  president: string | null
}

/** One posting of the Pastor Transfer report: `dateTo` is `null` while the posting is in force. */
export interface PastorTransferReportRow {
  id: number
  pastorName: string
  roleName: string | null
  parishName: string | null
  dateFrom: string
  dateTo: string | null
}

/** One option of the Parish filter of the Pastor Transfer report (the diocese's main parishes, "Name, City"). */
export interface ReportParishOption {
  id: number
  name: string
}

/** The query of the Pastor Transfer report: the paging and sort of every list, an optional parish and the date range (both dates or neither, `yyyy-MM-dd`). */
export interface PastorTransferReportQuery extends PageQuery {
  parishId?: number
  fromDate?: string
  toDate?: string
}

/** The applied filter of the Pastor Transfer report page: the parish as the id text of the select (`''` = every parish) and the date range as `yyyy-MM-dd`. */
export interface PastorTransferReportFilter {
  parishId: string
  from: string
  to: string
}

/** The tabs of the Directory report. */
export type DirectoryTabKey = 'parishes' | 'missionParishes' | 'associations' | 'communities'

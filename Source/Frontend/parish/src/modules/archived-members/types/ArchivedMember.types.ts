import type { PageQuery } from '@app/api/unwrapEnvelope'

/** One row of the archived members grid (`Member/GetArchivedMembers`). */
export interface ArchivedMemberRow {
  id: number
  code: string
  familyId: number
  familyCode: string
  familyName: string
  firstName: string
  lastName: string
  roleName: string
  dateOfBirth: string
  mobile: string
  archivedAt: string | null
}

/** The query of the grid: the shared paging, search (prefix of the name, code or family) and sort (`code`, `name`, `familyName`, `familyCode`, `archivedOn`). */
export type ArchivedMemberQuery = PageQuery

/** One row of the archived staff grid (`Staff/GetArchivedStaff`). */
export interface ArchivedStaffRow {
  id: number
  code: string
  firstName: string
  lastName: string | null
  roleName: string
  mobile: string | null
  archivedAt: string | null
}

/** The query of the staff grid: the shared paging, search (prefix of the name, code or sign-in e-mail) and sort (`code`, `name`, `archivedOn`). */
export type ArchivedStaffQuery = PageQuery

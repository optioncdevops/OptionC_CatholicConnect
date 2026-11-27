import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The role of a Congregation portal account: 1 Provincial, 2 Local Superior (`dbo.CongregationUser.PortalRole`). */
export type CongregationPortalRole = 1 | 2

/** A row of the Users tab (`CongregationUser/GetUsers`): a portal account of the congregation. */
export interface CongregationUserSummary {
  id: number
  congregationId: number
  firstName: string
  lastName: string
  email: string
  role: CongregationPortalRole
  provinceId: number | null
  provinceName: string | null
  houseId: number | null
  houseName: string | null
  presenceId: number | null
  dioceseName: string | null
  isActive: boolean
  lastSignInAt: string | null
}

/** The query of the Users tab: the congregation plus paging, search, sort and the optional role and status filters. */
export interface CongregationUserListQuery extends PageQuery {
  congregationId: number
  role?: CongregationPortalRole
  isActive?: boolean
}

/** The body of `SaveUser` (a new Provincial) without the congregation, which the service adds. */
export interface CongregationUserCreateInput {
  firstName: string
  lastName: string
  email: string
  provinceId: number | null
  password: string
  confirmPassword: string
}

/** The body of `UpdateUser` without the congregation and the id, which the service adds. */
export interface CongregationUserUpdateInput {
  firstName: string
  lastName: string
  email: string
  provinceId: number | null
  isActive: boolean
}

/** The values of the Add Provincial / Edit User form page (selects hold text). */
export interface CongregationUserFormValues {
  firstName: string
  lastName: string
  email: string
  provinceId: string
  password: string
  confirmPassword: string
  isActive: boolean
}

/** The values of the Reset Password dialog. */
export interface CongregationUserPasswordValues {
  newPassword: string
  confirmPassword: string
}

/** What the user form page receives in `location.state` (rule F-22): the congregation and, on an edit, the account id and its list row (the API has no
 * get-one action for an account, so the edit form is filled from the row the Users tab showed). */
export interface CongregationUserRouteState {
  congregationId: number
  id?: number
  user?: CongregationUserSummary
}

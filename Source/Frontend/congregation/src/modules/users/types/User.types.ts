import type { PageQuery } from '@app/api/unwrapEnvelope'

/** A house of the scope offered by the House select (`PortalHouse/GetHouseOptions`, its `houses` list). */
export interface UserHouseOption {
  id: number
  name: string
}

/** The house select answer (only the `houses` list of `PortalHouse/GetHouseOptions` is read here). */
export interface UserHouseOptions {
  houses: UserHouseOption[]
}

/**
 * A portal user of the congregation as `PortalUser/GetUsers` lists it: `role` 1 Provincial (created by Acutis), 2 Local Superior (invited by the Provincial, one
 * house). `lastSignInAt` is a UTC ISO date-time or `null` before the first sign-in.
 */
export interface PortalUser {
  id: number
  firstName: string
  lastName: string
  email: string
  role: number
  provinceId: number | null
  provinceName: string | null
  houseId: number | null
  houseName: string | null
  presenceId: number | null
  dioceseName: string | null
  isActive: boolean
  lastSignInAt: string | null
}

/** What `SaveUser` (invite a Local Superior; the API mails the sign-in link) and `UpdateUser` (with `id`) send. */
export interface PortalUserInput {
  firstName: string
  lastName: string
  email: string
  houseId: number
}

/** The values of the user dialog. */
export interface PortalUserFormValues {
  firstName: string
  lastName: string
  email: string
  houseId: string
}

/** The query of the list: the Role and Status filters. */
export interface PortalUserQuery extends PageQuery {
  role?: number
  isActive?: boolean
}

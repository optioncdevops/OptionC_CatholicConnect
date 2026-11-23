import type { PageQuery } from '@app/api/unwrapEnvelope'

/** An id and a name of a lookup (work type). */
export interface WorkLookupOption {
  id: number
  name: string
}

/** A parish of the presence's diocese offered by the parish search. */
export interface WorkParishOption {
  id: number
  name: string
  city: string | null
}

/** A diocese where the congregation is present (a row of `PortalPresence/GetPresences`, only the fields the selects need). */
export interface WorkPresenceOption {
  id: number
  dioceseName: string
}

/**
 * A work of the congregation (school, hospital, retreat house ...) as `PortalWork/GetWorks` lists it (`dbo.CongregationWork`, README 5.3): the head is the member
 * with a current ministry assignment such as Principal or Administrator.
 */
export interface WorkSummary {
  id: number
  presenceId: number
  dioceseName: string
  name: string
  workTypeId: number
  workTypeName: string
  parishId: number | null
  parishName: string | null
  headName: string | null
  startedOn: string | null
  endedOn: string | null
  isActive: boolean
}

/** One work with every field of the dialog (`PortalWork/GetWork`). */
export interface WorkDetail extends Omit<WorkSummary, 'dioceseName'> {
  addressLine1: string | null
  addressLine2: string | null
  city: string | null
  stateId: number | null
  zipCode: string | null
  countryId: number | null
  phone: string | null
  email: string | null
  website: string | null
  notes: string | null
}

/** The selects of the work dialog (`PortalWork/GetWorkOptions`): the work types and at most 20 parishes of the presence's diocese by name prefix. */
export interface WorkOptions {
  workTypes: WorkLookupOption[]
  parishes: WorkParishOption[]
}

/** The fields a work save sends; the add carries `presenceId`, the edit `id`. Country and state are kept as read. */
export interface WorkFields {
  name: string
  workTypeId: number
  parishId: number | null
  startedOn: string | null
  endedOn: string | null
  addressLine1: string | null
  addressLine2: string | null
  city: string | null
  stateId: number | null
  zipCode: string | null
  countryId: number | null
  phone: string | null
  email: string | null
  website: string | null
  notes: string | null
  isActive: boolean
}

/** The values of the work dialog (every field is text except Active; the diocese only on an add). */
export interface WorkFormValues {
  presenceId: string
  name: string
  workTypeId: string
  parishId: string
  startedOn: string
  endedOn: string
  addressLine1: string
  addressLine2: string
  city: string
  zipCode: string
  phone: string
  email: string
  website: string
  notes: string
  isActive: boolean
}

/** The query of the list: every presence of the scope or one, the Type and Active filters. */
export interface WorkQuery extends PageQuery {
  presenceId?: number
  workTypeId?: number
  isActive?: boolean
}

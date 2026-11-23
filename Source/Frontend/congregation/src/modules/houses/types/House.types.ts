import type { PageQuery } from '@app/api/unwrapEnvelope'

/** An id and a name of a lookup (house type) or a house. */
export interface HouseLookupOption {
  id: number
  name: string
}

/** A parish of the presence's diocese offered by the parish search (the shape of the Diocese `GetParishOptions`). */
export interface HouseParishOption {
  id: number
  name: string
  city: string | null
}

/** A diocese where the congregation is present (a row of `PortalPresence/GetPresences`, only the fields the selects need). */
export interface HousePresenceOption {
  id: number
  dioceseName: string
}

/**
 * A house as `PortalHouse/GetHouses` lists it (the shape of the Diocese `CongregationHouseListResult` plus the diocese of the presence): the Local Superior is
 * the member of the current residence with that role.
 */
export interface HouseSummary {
  id: number
  presenceId: number
  dioceseName: string
  name: string
  houseTypeId: number
  houseTypeName: string
  parishId: number | null
  parishName: string | null
  city: string | null
  establishedOn: string | null
  closedOn: string | null
  isActive: boolean
  localSuperiorName?: string | null
  residentCount?: number
}

/** One house with every field of the dialog (`PortalHouse/GetHouse`, the shape of `CongregationHouseDetailResult`). */
export interface HouseDetail extends Omit<HouseSummary, 'dioceseName'> {
  bishopConsentOn: string | null
  addressLine1: string | null
  addressLine2: string | null
  stateId: number | null
  stateName: string | null
  zipCode: string | null
  countryId: number | null
  countryName: string | null
  phone: string | null
  email: string | null
  notes: string | null
}

/** The selects of the house dialog (`PortalHouse/GetHouseOptions`): the house types, the houses of the presence and at most 20 parishes of its diocese by name prefix. */
export interface HouseOptions {
  houseTypes: HouseLookupOption[]
  houses: HouseLookupOption[]
  parishes: HouseParishOption[]
}

/** The fields a house save sends (`CongregationHouseFieldsDTO`); the add carries `presenceId`, the edit `id`. Country and state are kept as read. */
export interface HouseFields {
  name: string
  houseTypeId: number
  parishId: number | null
  bishopConsentOn: string | null
  establishedOn: string | null
  closedOn: string | null
  addressLine1: string | null
  addressLine2: string | null
  city: string | null
  stateId: number | null
  zipCode: string | null
  countryId: number | null
  phone: string | null
  email: string | null
  notes: string | null
  isActive: boolean
}

/** The values of the house dialog (every field is text except Active; the diocese only on an add). */
export interface HouseFormValues {
  presenceId: string
  name: string
  houseTypeId: string
  parishId: string
  bishopConsentOn: string
  establishedOn: string
  closedOn: string
  addressLine1: string
  addressLine2: string
  city: string
  zipCode: string
  phone: string
  email: string
  notes: string
  isActive: boolean
}

/** The query of the list: every presence of the scope, or one (`presenceId`), and the Active filter. */
export interface HouseQuery extends PageQuery {
  presenceId?: number
  isActive?: boolean
}

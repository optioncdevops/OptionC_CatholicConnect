/**
 * The diocese of the signed-in user's parish (`ChurchProfile/GetDiocese`): the details, the bishop and the counts that exist today (the people,
 * council and group counts come with their phases). Every text of the diocese may be missing.
 */
export interface DioceseProfile {
  dioceseId: number
  code: string | null
  name: string
  motto: string | null
  startedOn: string | null
  establishedOn: string | null
  addressLine1: string | null
  addressLine2: string | null
  city: string | null
  stateName: string | null
  zipCode: string | null
  countryName: string | null
  email: string | null
  mobile: string | null
  phone: string | null
  fax: string | null
  website: string | null
  history: string | null
  bishopName: string
  bishopEmail: string | null
  parishCount: number
  missionParishCount: number
  vicariateCount: number
}

/** The vicariate of the signed-in user's parish (`ChurchProfile/GetVicariate`); the API answers 404 with its message when the parish has none. */
export interface VicariateProfile {
  vicariateId: number
  code: string
  name: string
  dioceseName: string
  vicarName: string
  vicarEmail: string | null
  startedOn: string
  establishedOn: string
  mobile: string
  landline: string | null
  email: string
  notes: string | null
  parishCount: number
  missionParishCount: number
}

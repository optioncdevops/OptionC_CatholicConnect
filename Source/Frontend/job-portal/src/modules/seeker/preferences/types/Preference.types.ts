/** A lookup row of the preference options (`{ id, name }`): an employment type, a workplace type. */
export interface PreferenceOption {
  id: number
  name: string
}

/**
 * A place the seeker would work in (`places[]` of `Preference/GetPreferences`, a row of `Preference/GetPreferencePlaces`). `kind`: 1 Diocese, 3 Parish,
 * 4 School. `parentName`: the diocese of a parish, "parish, diocese" of a school, else null.
 */
export interface PreferencePlace {
  kind: number
  id: number
  name: string
  parentName: string | null
}

/** The seeker's job preferences (`Preference/GetPreferences`); `openToWork` is answered as off whenever the account is not adult. */
export interface SeekerPreferences {
  employmentTypeIds: number[]
  workplaceTypeIds: number[]
  places: PreferencePlace[]
  openToWork: boolean
  isAdult: boolean
  options: {
    employmentTypes: PreferenceOption[]
    workplaceTypes: PreferenceOption[]
  }
}

/** The query of the place search (`Preference/GetPreferencePlaces`): a kind, a name prefix, optionally a diocese for parishes and schools, paged. */
export interface PreferencePlaceQuery {
  placeKind: number
  search?: string
  dioceseId?: number
  pageNumber: number
  pageSize: number
}

/** The JSON body of `Preference/SavePreferences`: the whole set. */
export interface PreferencesInput {
  employmentTypeIds: number[]
  workplaceTypeIds: number[]
  places: { kind: number; id: number }[]
  openToWork: boolean
}

/** The Job Preferences form: the ids as select values, the chosen places with their names. */
export interface PreferencesFormValues {
  employmentTypeIds: string[]
  workplaceTypeIds: string[]
  places: PreferencePlace[]
  openToWork: boolean
}

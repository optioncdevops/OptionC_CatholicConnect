/** The employer profile of the poster's unit (`EmployerResult` of the Job Portal API): a row even before the first save. `updatedAt` is a UTC instant without `Z`. */
export interface EmployerProfile {
  /** 1 diocese, 2 parish, 3 organization. */
  unitKind: number
  unitId: number
  unitName: string
  about: string | null
  website: string | null
  hasLogo: boolean
  updatedAt: string | null
}

/** The JSON body of `Employer/SaveEmployer` (`EmployerDTO`): the unit is the token account's, never a value of the request. */
export interface EmployerProfileInput {
  about: string | null
  website: string | null
}

/** The values of the Employer Profile form. */
export interface EmployerProfileFormValues {
  about: string
  website: string
}

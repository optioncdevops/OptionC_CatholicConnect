import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The query of the register (`GetAnointings`): the page, the search, the sort (`code`, `name`, `ministerName`, `anointingDate`) and the date range. */
export interface AnointingQuery extends PageQuery {
  fromDate?: string
  toDate?: string
}

/** One row of the register (`AnointingListResult`). */
export interface AnointingRow {
  id: number
  code: string
  memberId: number | null
  familyName: string | null
  firstName: string
  middleName: string | null
  lastName: string
  anointingDate: string
  location: string | null
  place: string
  massDate: string | null
  ministerName: string
}

/** One entry read whole (`AnointingResult`). */
export interface Anointing extends AnointingRow {
  memberCode: string | null
  bookNumber: string | null
  bookPage: string | null
  entryNumber: string | null
  notations: string | null
  remarks: string | null
}

/** The defaults of the form (`GetAnointingOptions`). */
export interface AnointingOptions {
  isAutomaticCode: boolean
  codePrefix: string | null
  parishName: string
  pastorName: string | null
}

/** One member of the picker (`PersonSearchResult`; the detail is the member code). */
export interface AnointingMemberOption {
  id: number
  name: string
  detail: string | null
}

/** The member the form is prefilled from (`SacramentMemberResult`; the names only are used). */
export interface AnointingMember {
  id: number
  code: string
  firstName: string
  middleName: string | null
  lastName: string
  familyName: string
}

/** The values of the form: the member as text, the dates `yyyy-MM-dd`. */
export interface AnointingFormValues {
  memberId: string
  code: string
  firstName: string
  middleName: string
  lastName: string
  anointingDate: string
  location: string
  place: string
  ministerName: string
  massDate: string
  bookNumber: string
  bookPage: string
  entryNumber: string
  notations: string
  remarks: string
}

/** The JSON body of `SaveAnointing` (`AnointingDTO`); the parish comes from the token. */
export interface AnointingInput {
  memberId?: number
  code?: string
  firstName: string
  middleName?: string
  lastName: string
  anointingDate: string
  location?: string
  place: string
  ministerName: string
  massDate?: string
  bookNumber?: string
  bookPage?: string
  entryNumber?: string
  notations?: string
  remarks?: string
}

/** The JSON body of `UpdateAnointing` (`AnointingUpdateDTO`); the code never changes. */
export interface AnointingUpdateInput extends AnointingInput {
  id: number
}

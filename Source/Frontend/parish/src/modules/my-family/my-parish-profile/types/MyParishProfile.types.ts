/** The parish of the signed-in member (`MyParishProfile/GetMyParishProfile`, `parish`): the details, address, contact and history, read only. */
export interface MyParishProfileParish {
  id: number
  code: string
  name: string
  patron: string | null
  dioceseName: string
  vicariateName: string | null
  /** ISO date. */
  establishedOn: string | null
  addressLine1: string | null
  addressLine2: string | null
  city: string | null
  stateName: string | null
  zipCode: string | null
  countryName: string | null
  mobile: string | null
  landline: string | null
  email: string | null
  website: string | null
  landmark: string | null
  /** HTML from the parish profile editor (sanitised by the API before it was stored) or plain text. */
  history: string | null
}

/** The parish priest or a member of the clergy (`clergy`, the parish priest first). */
export interface MyParishClergy {
  id: number
  name: string
  roleName: string
}

/** One time of the mass schedule (`massSchedule`, the id is the time's): a weekly, daily or monthly schedule with its days, or a dated feast or special service from today. */
export interface MyParishMassTime {
  id: number
  typeId: number
  typeName: string
  /** The days of a recurring schedule ("Sunday, Wednesday"), or null for a dated one. */
  days: string | null
  /** ISO date of a dated schedule, or null for a recurring one. */
  scheduleDate: string | null
  description: string | null
  /** The time of day as `HH:mm:ss`. */
  startsAt: string
  placeName: string
  languageName: string
  note: string | null
}

/** The kind of a ministry: 1 Association, 2 Council, 4 Community. */
export type MyParishMinistryKind = 1 | 2 | 4

/** One active ministry of the parish (`ministries`). */
export interface MyParishMinistry {
  id: number
  kind: MyParishMinistryKind
  name: string
}

/** One active staff member of the parish (`staff`): the name, the designation and the contact e-mail (never the sign-in e-mail). */
export interface MyParishStaff {
  id: number
  name: string
  designation: string | null
  email: string | null
}

/** One opening period of the parish office (`officeTimings`, script 862): the week day (1 Monday to 7 Sunday) with its name, the times as `HH:mm:ss`. */
export interface MyParishOfficeTiming {
  dayId: number
  dayName: string
  opensAt: string
  closesAt: string
}

/** One row of the Office Timings tab: a week day and its opening hours ("09:00 - 12:30, 15:00 - 18:00", or "Closed"). */
export interface MyParishOfficeDay {
  dayId: number
  dayName: string
  hours: string
}

/** The answer of `MyParishProfile/GetMyParishProfile`: the parish and its lists in one call (bounded per parish, not paged). */
export interface MyParishProfile {
  parish: MyParishProfileParish
  clergy: MyParishClergy[]
  massSchedule: MyParishMassTime[]
  ministries: MyParishMinistry[]
  staff: MyParishStaff[]
  officeTimings: MyParishOfficeTiming[]
}

/** The tabs of the page. */
export type MyParishProfileTabKey = 'information' | 'clergy' | 'massSchedule' | 'officeTimings' | 'ministries' | 'staff'

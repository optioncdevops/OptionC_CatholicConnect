export const PARISH_STATUSES = ['Active', 'Pending', 'Inactive'] as const
export type ParishStatus = (typeof PARISH_STATUSES)[number]

export interface Parish {
  id: string
  name: string
  dioceseId: string
  diocese: string
  city: string
  priest: string
  email: string
  phone: string
  members: number
  status: ParishStatus
  foundedOn: string
  languages: string[]
  services: string[]
  description: string
  tags: string[]
}

/** The writable part of a parish: what a create / update call sends. */
export type ParishInput = Omit<Parish, 'id' | 'diocese'>

export interface ParishSummary {
  total: number
  members: number
  byStatus: { name: string; value: number }[]
  byDiocese: { name: string; value: number }[]
  growth: { name: string; value: number }[]
}

/** The reference lists the parish form chooses from (dioceses, mass languages, services offered). */
export interface ParishOptions {
  dioceses: { id: string; name: string }[]
  languages: string[]
  services: string[]
}

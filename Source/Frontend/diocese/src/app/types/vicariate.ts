import type { LookupOption } from './diocese'

/** A vicariate as the list shows it (`VicariateBaseResult`). */
export interface VicariateSummary {
  id: number
  code: string
  name: string
  vicarId: number | null
  vicarName: string | null
  establishedOn: string
  email: string
  mobile: string
}

/** A vicariate with every field of the edit form (`VicariateResult`). */
export interface Vicariate extends VicariateSummary {
  startedOn: string
  landline: string | null
  notes: string | null
}

/** What the vicariate form sends (`VicariateBaseDTO`); `code` only on an add, `id` only on an update. */
export interface VicariateInput {
  name: string
  vicarId: number
  startedOn: string
  establishedOn: string
  mobile: string
  landline: string | null
  email: string
  notes: string | null
  code?: string | null
}

/** The lists of the vicariate form (`VicariateOptionsResult`): the possible vicars and whether the server generates the Id. */
export interface VicariateOptions {
  vicars: LookupOption[]
  isAutoCode: boolean
  vicariatePrefix: string | null
}

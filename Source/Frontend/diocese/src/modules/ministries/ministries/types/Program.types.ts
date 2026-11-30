/** A program as the list receives it (`ProgramSummaryResult`): `status` is 1 Pending, 2 In Progress or 3 Completed. */
export interface ProgramSummary {
  id: number
  name: string
  establishedOn: string
  status: number
}

/** One program with its vision, mission and description (`ProgramResult`). */
export interface Program extends ProgramSummary {
  vision: string | null
  mission: string | null
  description: string | null
}

/** What the program form sends (`ProgramBaseDTO`); `id` is added by the service on an update. */
export interface ProgramInput {
  name: string
  establishedOn: string
  status: number
  vision: string | null
  mission: string | null
  description: string | null
}

/** The values of the program form: every field is text (the status select holds the code as text). */
export interface ProgramFormValues {
  name: string
  establishedOn: string
  status: string
  vision: string
  mission: string
  description: string
}

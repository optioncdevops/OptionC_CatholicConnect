import type { PageQuery } from '@app/api/unwrapEnvelope'

/** The query of the grid (`GetPrograms`); the sort keys the API whitelists are `name`, `establishedOn` and `status`. */
export type ProgramQuery = PageQuery

/** One row of the grid (`ParishProgramListResult`); the status is 1 Pending, 2 In Progress, 3 Completed. */
export interface ProgramRow {
  id: number
  name: string
  establishedOn: string
  status: number
  vision: string | null
  mission: string | null
}

/** The program of the edit form (`ParishProgramResult`). */
export interface Program extends ProgramRow {
  description: string | null
}

/** The values of the form: the status holds its id as text, the date `yyyy-MM-dd`. */
export interface ProgramFormValues {
  name: string
  establishedOn: string
  status: string
  vision: string
  mission: string
  description: string
}

/** The JSON body of `SaveProgram` (`ParishProgramDTO`); the parish is the token's. */
export interface ProgramInput {
  name: string
  establishedOn: string
  status: number
  vision?: string
  mission?: string
  description?: string
}

/** The JSON body of `UpdateProgram` (`ParishProgramUpdateDTO`). */
export interface ProgramUpdateInput extends ProgramInput {
  id: number
}

/** The tabs of one program (owner request 2026-12-22): Details (the edit form) and Activities. */
export type ProgramTabKey = 'details' | 'activities'

/** Where a tab opens: its route and the `location.state` that names the program (rule F-22). */
export interface ProgramTabTarget {
  path: string
  state: { id: number } | { kind: 'program'; parentId: number }
}

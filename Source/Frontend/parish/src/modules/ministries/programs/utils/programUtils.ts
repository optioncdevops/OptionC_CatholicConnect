import type { TableState } from '@app/components/dataTable'
import { isoDatePart } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { Program, ProgramFormValues, ProgramInput, ProgramQuery, ProgramTabKey, ProgramTabTarget, ProgramUpdateInput } from '../types/Program.types'
import { PROGRAM_STATUS } from '../validators/Program.validator'

/** The id the edit screen received in `location.state` (`{ id }`), or `undefined` when the state is missing or holds no positive id. */
export const programIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The query of the grid from the table state: the page, the sort and the search. */
export const toProgramQuery = (state: TableState): ProgramQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** The status options of the form (legacy Pending, Inprogress, Completed). */
export const PROGRAM_STATUS_OPTIONS = [
  { value: PROGRAM_STATUS.pending, label: 'Pending' },
  { value: PROGRAM_STATUS.inProgress, label: 'In Progress' },
  { value: PROGRAM_STATUS.completed, label: 'Completed' },
] as const

/** The text of a status. */
export const programStatusText = (status: number): string => PROGRAM_STATUS_OPTIONS.find((option) => option.value === idToText(status))?.label ?? ''

/** The badge tone of a status: pending grey, in progress blue, completed green. */
export const programStatusTone = (status: number): 'neutral' | 'info' | 'success' => {
  const text = idToText(status)
  if (text === PROGRAM_STATUS.completed) return 'success'
  return text === PROGRAM_STATUS.inProgress ? 'info' : 'neutral'
}

/** A new form: nothing typed, pending. */
export const emptyProgram = (): ProgramFormValues => ({ name: '', establishedOn: '', status: PROGRAM_STATUS.pending, vision: '', mission: '', description: '' })

/** Fills the edit form from the API row: a missing text is an empty field, the date `yyyy-MM-dd`, the status as text. */
export const toProgramFormValues = (program: Program): ProgramFormValues => ({
  name: program.name,
  establishedOn: isoDatePart(program.establishedOn),
  status: idToText(program.status),
  vision: program.vision ?? '',
  mission: program.mission ?? '',
  description: program.description ?? '',
})

/** The JSON body of an add: the trimmed texts (a blank optional one left out), the status as a number. */
export const toProgramInput = (v: ProgramFormValues): ProgramInput => ({
  name: v.name.trim(),
  establishedOn: v.establishedOn,
  status: toPositiveInt(v.status) ?? 0,
  vision: emptyToUndefined(v.vision),
  mission: emptyToUndefined(v.mission),
  description: emptyToUndefined(v.description),
})

/** The JSON body of an update: the add body plus the id. */
export const toProgramUpdateInput = (id: number, v: ProgramFormValues): ProgramUpdateInput => ({ ...toProgramInput(v), id })

/** The tabs of an edited program, in their order (owner request 2026-12-22); each tab is its own route (F-22). */
export const PROGRAM_TABS: readonly { key: ProgramTabKey; id: string; label: string }[] = Object.freeze([
  { key: 'details', id: 'tabDetails', label: 'Details' },
  { key: 'activities', id: 'tabActivities', label: 'Activities' },
])

/** The route and state a tab of one program opens: Details the edit form, Activities `/parent-activities`. */
export const programTabTarget = (id: number, key: ProgramTabKey): ProgramTabTarget =>
  key === 'activities' ? { path: '/parent-activities', state: { kind: 'program', parentId: id } } : { path: '/edit-program', state: { id } }

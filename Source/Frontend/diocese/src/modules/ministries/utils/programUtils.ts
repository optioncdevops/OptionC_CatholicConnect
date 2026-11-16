import { isoDatePart, todayIsoDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, toPositiveInt } from '@app/utilities/valueConvert'
import type { Program, ProgramFormValues, ProgramInput } from '../types/Program.types'
import { PROGRAM_STATUS_OPTIONS } from '../validators/Program.validator'

/** The page title and toast title of the Programs screens. */
export const PROGRAM_TITLE = 'Program Details'

/** The routes of the Programs screens (rule F-22): the list (also the menu route that carries the feature right), and the add and edit form (the id and the open tab travel in `location.state`). */
export const PROGRAM_PATHS = Object.freeze({ list: '/programs', add: '/add-program', edit: '/edit-program' } as const)

/** The text of a program status code (`''` for a code the select does not know). */
export const programStatusLabel = (status: string | number): string => PROGRAM_STATUS_OPTIONS.find((option) => option.value === String(status))?.label ?? ''

/** The badge tone of a program status: Completed (3) green, every other neutral. */
export const programStatusTone = (status: number): 'success' | 'neutral' => (status === 3 ? 'success' : 'neutral')

/** A new program form: Pending, established today, every text empty. */
export const emptyProgram = (): ProgramFormValues => ({ name: '', establishedOn: todayIsoDate(), status: '1', vision: '', mission: '', description: '' })

/** Fills the edit form from the API record: the status becomes the text of the select, the date `yyyy-MM-dd`, a missing text an empty field. */
export const toProgramFormValues = (program: Program): ProgramFormValues => ({
  name: program.name,
  establishedOn: isoDatePart(program.establishedOn),
  status: String(program.status),
  vision: program.vision ?? '',
  mission: program.mission ?? '',
  description: program.description ?? '',
})

/** The body of an add or update call: an empty text becomes `null`, the status becomes its number. */
export const toProgramInput = (values: ProgramFormValues): ProgramInput => ({
  name: values.name.trim(),
  establishedOn: values.establishedOn,
  status: toPositiveInt(values.status) ?? 0,
  vision: emptyToUndefined(values.vision) ?? null,
  mission: emptyToUndefined(values.mission) ?? null,
  description: emptyToUndefined(values.description) ?? null,
})

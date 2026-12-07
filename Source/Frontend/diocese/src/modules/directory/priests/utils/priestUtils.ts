import type { TableState } from '@app/components/dataTable'
import { isoDatePart } from '@app/utilities/dateFormat'
import { formatUsPhone, formatUsZip } from '@app/utilities/inputFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  PriestDetail, PriestEducation, PriestEducationLevelOption, PriestEducationProgramOption, PriestEducationRow, PriestFormation, PriestFormationRow, PriestFormValues, PriestInput,
  PriestLookup, PriestMissionParishOption, PriestParishOption, PriestQuery, PriestSacrament, PriestSacramentValues, PriestStateOption,
} from '../types/Priest.types'

/** The routes of the pastor screens (rule F-22): the list, and the add and edit form (the id travels in `location.state`). */
export const PRIEST_PATHS = Object.freeze({
  list: '/priests',
  add: '/add-priest',
  edit: '/edit-priest',
} as const)

/** The role ids of `dbo.Role` a pastor can have. */
export const PRIEST_ROLE = Object.freeze({ bishop: 4, pastor: 6, associatePastor: 11, assistantPastor: 12 } as const)

/** The role a pastor is shown with when he is the parish priest of his parish (or the posting was as parish priest). */
export const PARISH_PRIEST_ROLE_NAME = 'Parish Priest'

/** The role as the screens show it: "Parish Priest" for the parish priest, otherwise the role name ("Pastor", "Associate Pastor" ...). */
export const priestRoleText = (row: { roleName: string; isParishPriest: boolean }): string => (row.isParishPriest ? PARISH_PRIEST_ROLE_NAME : row.roleName)

/** The id a pastor screen received in `location.state` (`navigate(path, { state: { id } })`), or `undefined` when there is none or it is not a positive whole number. */
export const priestIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The list query from the table state: the page, the sort and the search. */
export const toPriestQuery = (state: TableState): PriestQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

/** A form list of the API as select options (the id as text). */
export const toSelectOptions = (list: readonly PriestLookup[]) => list.map((item) => ({ value: idToText(item.id), label: item.name }))

/** The parishes as select options: "Name, City". */
export const toParishOptions = (parishes: readonly PriestParishOption[]) => parishes.map((parish) => ({ value: idToText(parish.id), label: `${parish.name}, ${parish.city}` }))

/** The mission parishes of the chosen parish as select options. */
export const toMissionParishOptions = (missionParishes: readonly PriestMissionParishOption[], parishId: string) =>
  toParishOptions(missionParishes.filter((missionParish) => idToText(missionParish.parishId) === parishId))

/** The states of the chosen country as select options (a state belongs to one country; the API refuses the pair otherwise). */
export const toStateOptions = (states: readonly PriestStateOption[], countryId: string) =>
  toSelectOptions(states.filter((state) => idToText(state.countryId) === countryId))

/** The programs of the chosen education level as select options. */
export const toProgramOptions = (programs: readonly PriestEducationProgramOption[], levelId: string) =>
  toSelectOptions(programs.filter((program) => idToText(program.educationLevelId) === levelId))

/** Whether the chosen education level asks for a program (the legacy rule, now a flag of the level list). */
export const levelHasPrograms = (levels: readonly PriestEducationLevelOption[], levelId: string): boolean =>
  levels.some((level) => idToText(level.id) === levelId && level.hasPrograms)

/** The key of the next new row of a tab list: rows from the API keep their id, new rows are numbered after the highest one. */
export const nextRowKey = (rows: readonly { key: string }[]): string => `row${String(rows.reduce((highest, row) => Math.max(highest, toPositiveInt(row.key.replace('row', '')) ?? 0), 0) + 1)}`

/** An empty sacrament block set. */
export const emptySacrament = (): PriestSacramentValues => ({
  baptismDate: '', baptismGodFather: '', baptismGodMother: '', baptismParish: '', baptismPastor: '', baptismPlace: '',
  eucharistDate: '', eucharistParish: '', eucharistPastor: '', eucharistPlace: '',
  confirmationDate: '', confirmationParish: '', confirmationPastor: '', confirmationPlace: '',
  ordinationDate: '', ordinationParish: '', ordinationBishop: '', ordinationPlace: '',
  anointingDate: '', anointingPlace: '', anointingParish: '', anointingPastor: '', burialPlace: '', burialRites: '',
})

/** A new form: sign-in access is on by default, as the legacy form had it, and the mailing address is the physical address. */
export const emptyPriest = (): PriestFormValues => ({
  roleId: '', parishId: '', isParishPriest: true, prefixId: '', firstName: '', middleName: '', lastName: '', birthDate: '', bloodGroupId: '', designationId: '', consecrators: '', missionParishId: '',
  mobile: '', contactEmail: '', addressLine1: '', addressLine2: '', city: '', countryId: '', stateId: '', zipCode: '', mailingSameAsAddress: true, mailingAddressLine1: '',
  mailingAddressLine2: '', mailingCity: '', mailingCountryId: '', mailingStateId: '', mailingZipCode: '', hasPortalAccess: false, loginEmail: '', password: '', confirmPassword: '',
  isLocked: false, isActive: true, notes: '', sacrament: emptySacrament(), education: [], formation: [],
})

/** The sacrament form values of the API record: a missing value is empty text and a date is `yyyy-MM-dd`. */
export const toSacramentValues = (sacrament: PriestSacrament | null): PriestSacramentValues => {
  if (!sacrament) return emptySacrament()
  return {
    baptismDate: isoDatePart(sacrament.baptismDate), baptismGodFather: sacrament.baptismGodFather ?? '', baptismGodMother: sacrament.baptismGodMother ?? '',
    baptismParish: sacrament.baptismParish ?? '', baptismPastor: sacrament.baptismPastor ?? '', baptismPlace: sacrament.baptismPlace ?? '',
    eucharistDate: isoDatePart(sacrament.eucharistDate), eucharistParish: sacrament.eucharistParish ?? '', eucharistPastor: sacrament.eucharistPastor ?? '', eucharistPlace: sacrament.eucharistPlace ?? '',
    confirmationDate: isoDatePart(sacrament.confirmationDate), confirmationParish: sacrament.confirmationParish ?? '', confirmationPastor: sacrament.confirmationPastor ?? '',
    confirmationPlace: sacrament.confirmationPlace ?? '',
    ordinationDate: isoDatePart(sacrament.ordinationDate), ordinationParish: sacrament.ordinationParish ?? '', ordinationBishop: sacrament.ordinationBishop ?? '',
    ordinationPlace: sacrament.ordinationPlace ?? '',
    anointingDate: isoDatePart(sacrament.anointingDate), anointingPlace: sacrament.anointingPlace ?? '', anointingParish: sacrament.anointingParish ?? '',
    anointingPastor: sacrament.anointingPastor ?? '', burialPlace: sacrament.burialPlace ?? '', burialRites: sacrament.burialRites ?? '',
  }
}

/** The education rows of the form from the API rows. */
export const toEducationRows = (rows: readonly PriestEducation[]): PriestEducationRow[] =>
  rows.map((row) => ({
    key: `row${String(row.id)}`,
    educationLevelId: idToText(row.educationLevelId),
    educationLevelName: row.educationLevelName,
    educationProgramId: idToText(row.educationProgramId),
    educationProgramName: row.educationProgramName ?? '',
    institution: row.institution,
    yearOfPassing: String(row.yearOfPassing),
    notes: row.notes ?? '',
  }))

/** The formation rows of the form from the API rows. */
export const toFormationRows = (rows: readonly PriestFormation[]): PriestFormationRow[] =>
  rows.map((row) => ({
    key: `row${String(row.id)}`,
    formationStageId: idToText(row.formationStageId),
    formationStageName: row.formationStageName,
    institution: row.institution,
    dateFrom: isoDatePart(row.dateFrom),
    dateTo: isoDatePart(row.dateTo),
    place: row.place ?? '',
    head: row.head,
  }))

/** The edit form of an existing pastor; the password fields start empty (the API never sends a password). */
export const toFormValues = ({ priest, sacrament, education, formation }: PriestDetail): PriestFormValues => ({
  ...emptyPriest(),
  roleId: idToText(priest.roleId),
  parishId: idToText(priest.parishId),
  isParishPriest: priest.isParishPriest,
  prefixId: idToText(priest.prefixId),
  firstName: priest.firstName,
  middleName: priest.middleName ?? '',
  lastName: priest.lastName ?? '',
  birthDate: isoDatePart(priest.birthDate),
  bloodGroupId: idToText(priest.bloodGroupId),
  designationId: idToText(priest.designationId),
  consecrators: priest.consecrators ?? '',
  missionParishId: idToText(priest.missionParishId),
  mobile: formatUsPhone(priest.mobile),
  contactEmail: priest.contactEmail ?? '',
  addressLine1: priest.addressLine1 ?? '',
  addressLine2: priest.addressLine2 ?? '',
  city: priest.city ?? '',
  countryId: idToText(priest.countryId),
  stateId: idToText(priest.stateId),
  zipCode: formatUsZip(priest.zipCode),
  mailingSameAsAddress: priest.mailingSameAsAddress,
  mailingAddressLine1: priest.mailingAddressLine1 ?? '',
  mailingAddressLine2: priest.mailingAddressLine2 ?? '',
  mailingCity: priest.mailingCity ?? '',
  mailingCountryId: idToText(priest.mailingCountryId),
  mailingStateId: idToText(priest.mailingStateId),
  mailingZipCode: formatUsZip(priest.mailingZipCode),
  hasPortalAccess: priest.hasPortalAccess,
  loginEmail: priest.email,
  isLocked: priest.isLocked,
  isActive: priest.isActive,
  notes: priest.notes ?? '',
  sacrament: toSacramentValues(sacrament),
  education: toEducationRows(education),
  formation: toFormationRows(formation),
})

/** The sacrament body of the API: an empty value is sent as null. */
const toSacramentInput = (values: PriestSacramentValues): PriestInput['sacrament'] =>
  Object.fromEntries(Object.entries(values).map(([name, value]) => [name, emptyToUndefined(value) ?? null]))

/** The body of an add or update call: the role and the parish only on an add, the password only when typed and sign-in access is on. */
export const toInput = (v: PriestFormValues, isNew: boolean): PriestInput => ({
  ...(isNew ? { roleId: toPositiveInt(v.roleId) ?? 0, parishId: toPositiveInt(v.parishId) ?? null, isParishPriest: v.isParishPriest } : {}),
  firstName: v.firstName.trim(),
  lastName: v.lastName.trim(),
  prefixId: toPositiveInt(v.prefixId) ?? null,
  middleName: emptyToUndefined(v.middleName) ?? null,
  birthDate: v.birthDate,
  bloodGroupId: toPositiveInt(v.bloodGroupId) ?? null,
  designationId: toPositiveInt(v.designationId) ?? null,
  contactEmail: v.contactEmail.trim(),
  mobile: v.mobile.trim(),
  consecrators: v.roleId === String(PRIEST_ROLE.bishop) ? emptyToUndefined(v.consecrators) ?? null : null,
  missionParishId: toPositiveInt(v.missionParishId) ?? null,
  addressLine1: v.addressLine1.trim(),
  addressLine2: emptyToUndefined(v.addressLine2) ?? null,
  city: v.city.trim(),
  stateId: toPositiveInt(v.stateId) ?? null,
  zipCode: v.zipCode.trim(),
  countryId: toPositiveInt(v.countryId) ?? null,
  mailingSameAsAddress: v.mailingSameAsAddress,
  mailingAddressLine1: v.mailingSameAsAddress ? null : emptyToUndefined(v.mailingAddressLine1) ?? null,
  mailingAddressLine2: v.mailingSameAsAddress ? null : emptyToUndefined(v.mailingAddressLine2) ?? null,
  mailingCity: v.mailingSameAsAddress ? null : emptyToUndefined(v.mailingCity) ?? null,
  mailingStateId: v.mailingSameAsAddress ? null : toPositiveInt(v.mailingStateId) ?? null,
  mailingZipCode: v.mailingSameAsAddress ? null : emptyToUndefined(v.mailingZipCode) ?? null,
  mailingCountryId: v.mailingSameAsAddress ? null : toPositiveInt(v.mailingCountryId) ?? null,
  notes: emptyToUndefined(v.notes) ?? null,
  hasPortalAccess: v.hasPortalAccess,
  loginEmail: v.hasPortalAccess ? emptyToUndefined(v.loginEmail) ?? null : null,
  password: v.hasPortalAccess ? emptyToUndefined(v.password) ?? null : null,
  confirmPassword: v.hasPortalAccess ? emptyToUndefined(v.confirmPassword) ?? null : null,
  isLocked: v.isLocked,
  isActive: v.isActive,
  sacrament: toSacramentInput(v.sacrament),
  education: v.education.map((row) => ({
    educationLevelId: toPositiveInt(row.educationLevelId) ?? 0,
    educationProgramId: toPositiveInt(row.educationProgramId) ?? null,
    institution: row.institution.trim(),
    yearOfPassing: toPositiveInt(row.yearOfPassing) ?? 0,
    notes: emptyToUndefined(row.notes) ?? null,
  })),
  formation: v.formation.map((row) => ({
    formationStageId: toPositiveInt(row.formationStageId) ?? 0,
    institution: row.institution.trim(),
    dateFrom: row.dateFrom,
    dateTo: row.dateTo,
    place: emptyToUndefined(row.place) ?? null,
    head: row.head.trim(),
  })),
})

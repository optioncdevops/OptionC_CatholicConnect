import type { TableState } from '@app/components/dataTable'
import { isoDatePart } from '@app/utilities/dateFormat'
import { digitsOnly, formatUsPhone, formatUsZip } from '@app/utilities/inputFormat'
import { emptyToUndefined, idToText, toPositiveInt } from '@app/utilities/valueConvert'
import type {
  ReligiousEducationFormRow, ReligiousEducationInput, ReligiousFormationFormRow, ReligiousFormationInput, ReligiousKind, ReligiousPersonDetail,
  ReligiousPersonFormValues, ReligiousPersonInput, ReligiousPersonQuery, ReligiousPersonUpdateInput, ReligiousSacrament, ReligiousSacramentFormValues,
} from '../types/ReligiousPerson.types'

/** The screens of one page of the module: the API controller, the routes, the menu route of the right, the titles and the button text. */
export interface ReligiousKindConfig {
  controller: 'ReligiousMen' | 'ReligiousWomen' | 'Seminarians'
  listPath: string
  addPath: string
  editPath: string
  listTitle: string
  formTitle: string
  addLabel: string
  singular: string
  exportName: string
}

/** The three pages (legacy "Religious Men Details", "Religious Women Details", "Semenarian Details"); the list path is the menu route the right is read from. */
export const RELIGIOUS_KINDS: Readonly<Record<ReligiousKind, ReligiousKindConfig>> = Object.freeze({
  men: { controller: 'ReligiousMen', listPath: '/religious-men', addPath: '/add-religious-man', editPath: '/edit-religious-man', listTitle: 'Religious Orders Men', formTitle: 'Religious Man Details', addLabel: 'Add Religious Man', singular: 'Religious Man', exportName: 'religious-men' },
  women: { controller: 'ReligiousWomen', listPath: '/religious-women', addPath: '/add-religious-woman', editPath: '/edit-religious-woman', listTitle: 'Religious Orders Women', formTitle: 'Religious Woman Details', addLabel: 'Add Religious Woman', singular: 'Religious Woman', exportName: 'religious-women' },
  seminarians: { controller: 'Seminarians', listPath: '/seminarians', addPath: '/add-seminarian', editPath: '/edit-seminarian', listTitle: 'Seminarians', formTitle: 'Seminarian Details', addLabel: 'Add Seminarian', singular: 'Seminarian', exportName: 'seminarians' },
})

/** The page a route belongs to (every list, add and edit route of the module names exactly one kind). */
/** The Congregation column of the lists: the abbreviation, else the name, of the person's congregation, or "Diocesan" when he or she has none. */
export const congregationText = (row: { congregationName: string | null; congregationAbbreviation: string | null }): string =>
  row.congregationAbbreviation ?? row.congregationName ?? 'Diocesan'

export const religiousKindFromPath = (pathname: string): ReligiousKind => {
  const found = (Object.keys(RELIGIOUS_KINDS) as ReligiousKind[]).find((kind) => {
    const config = RELIGIOUS_KINDS[kind]
    return [config.listPath, config.addPath, config.editPath].includes(pathname)
  })
  return found ?? 'men'
}

/** The id the edit screen received in `location.state` (`{ id }`), or `undefined` when the state is missing or holds no positive id. */
export const religiousIdFromState = (state: unknown): number | undefined => {
  if (typeof state !== 'object' || state === null || !('id' in state)) return undefined
  return typeof state.id === 'number' ? toPositiveInt(String(state.id)) : undefined
}

/** The query of the grid from the table state: the page, the sort and the search. */
export const toReligiousPersonQuery = (state: TableState): ReligiousPersonQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0]?.id,
  sortDescending: state.sorting[0]?.desc,
})

const SACRAMENT_KEYS: readonly (keyof ReligiousSacrament)[] = [
  'baptismDate', 'baptismGodfather', 'baptismGodmother', 'baptismParish', 'baptismPastor', 'baptismPlace', 'eucharistDate', 'reconciliationDate', 'eucharistParish',
  'eucharistPastor', 'eucharistPlace', 'confirmationDate', 'confirmationParish', 'confirmationPastor', 'confirmationPlace', 'ordinationDate', 'ordinationParish',
  'ordinationBishop', 'ordinationPlace', 'ordinationWitness1', 'ordinationWitness2', 'anointingDate', 'anointingPlace', 'anointingParish', 'anointingPastor',
  'burialPlace', 'burialRites',
]

const DATE_KEYS: readonly (keyof ReligiousSacrament)[] = ['baptismDate', 'eucharistDate', 'reconciliationDate', 'confirmationDate', 'ordinationDate', 'anointingDate']

const emptySacraments = (): ReligiousSacramentFormValues => Object.fromEntries(SACRAMENT_KEYS.map((key) => [key, ''])) as ReligiousSacramentFormValues

/** A new person form: nothing typed, the mailing address the physical one, no sign-in access (the legacy default of these pages), active, no grid rows. */
export const emptyReligiousPerson = (): ReligiousPersonFormValues => ({
  ...emptySacraments(),
  parishId: '', missionParishId: '', prefixId: '', firstName: '', middleName: '', lastName: '', dateOfBirth: '', bloodGroupId: '', designationId: '', consecrators: '',
  mobile: '', email: '', fax: '', addressLine1: '', addressLine2: '', city: '', stateId: '', countryId: '', zipCode: '',
  isMailingSameAsPhysical: true, mailingAddressLine1: '', mailingAddressLine2: '', mailingCity: '', mailingStateId: '', mailingCountryId: '', mailingZipCode: '', mailingFax: '',
  notes: '', hasPortalAccess: false, loginEmail: '', password: '', confirmPassword: '', isActive: true, isLocked: false, educations: [], formations: [],
})

/** Fills the edit form from the API answer: a missing text is an empty field, the ids become text for the selects, the dates `yyyy-MM-dd`, the password fields empty. */
export const toReligiousPersonFormValues = (detail: ReligiousPersonDetail): ReligiousPersonFormValues => {
  const p = detail.person
  const sacraments = Object.fromEntries(SACRAMENT_KEYS.map((key) => [key, DATE_KEYS.includes(key) ? isoDatePart(detail.sacrament[key]) : (detail.sacrament[key] ?? '')])) as ReligiousSacramentFormValues
  return {
    ...sacraments,
    parishId: idToText(p.parishId), missionParishId: idToText(p.missionParishId), prefixId: idToText(p.prefixId),
    firstName: p.firstName, middleName: p.middleName ?? '', lastName: p.lastName, dateOfBirth: isoDatePart(p.dateOfBirth), bloodGroupId: idToText(p.bloodGroupId),
    designationId: idToText(p.designationId), consecrators: p.consecrators ?? '', mobile: formatUsPhone(p.mobile), email: p.email, fax: digitsOnly(p.fax),
    addressLine1: p.addressLine1, addressLine2: p.addressLine2 ?? '', city: p.city, stateId: idToText(p.stateId), countryId: idToText(p.countryId), zipCode: formatUsZip(p.zipCode),
    isMailingSameAsPhysical: p.isMailingSameAsPhysical, mailingAddressLine1: p.mailingAddressLine1 ?? '', mailingAddressLine2: p.mailingAddressLine2 ?? '',
    mailingCity: p.mailingCity ?? '', mailingStateId: idToText(p.mailingStateId), mailingCountryId: idToText(p.mailingCountryId), mailingZipCode: formatUsZip(p.mailingZipCode),
    mailingFax: digitsOnly(p.mailingFax), notes: p.notes ?? '', hasPortalAccess: p.hasPortalAccess, loginEmail: p.loginEmail ?? '', password: '', confirmPassword: '',
    isActive: p.isActive, isLocked: p.isLocked,
    educations: detail.educations.map((row) => ({
      educationLevelId: idToText(row.educationLevelId), educationLevelName: row.educationLevelName, educationProgramId: idToText(row.educationProgramId),
      educationProgramName: row.educationProgramName ?? '', institution: row.institution, yearOfPassing: String(row.yearOfPassing), notes: row.notes ?? '',
    })),
    formations: detail.formations.map((row) => ({
      formationStageId: idToText(row.formationStageId), formationStageName: row.formationStageName, institution: row.institution, headOfInstitution: row.headOfInstitution,
      dateFrom: isoDatePart(row.dateFrom), dateTo: isoDatePart(row.dateTo), place: row.place ?? '',
    })),
  }
}

/** A new education row of the dialog. */
export const emptyEducationRow = (): ReligiousEducationFormRow => ({ educationLevelId: '', educationLevelName: '', educationProgramId: '', educationProgramName: '', institution: '', yearOfPassing: '', notes: '' })

/** A new formation row of the dialog. */
export const emptyFormationRow = (): ReligiousFormationFormRow => ({ formationStageId: '', formationStageName: '', institution: '', headOfInstitution: '', dateFrom: '', dateTo: '', place: '' })

const toEducationInput = (row: ReligiousEducationFormRow): ReligiousEducationInput => ({
  educationLevelId: toPositiveInt(row.educationLevelId) ?? 0,
  educationProgramId: toPositiveInt(row.educationProgramId),
  institution: row.institution.trim(),
  yearOfPassing: toPositiveInt(row.yearOfPassing) ?? 0,
  notes: emptyToUndefined(row.notes),
})

const toFormationInput = (row: ReligiousFormationFormRow): ReligiousFormationInput => ({
  formationStageId: toPositiveInt(row.formationStageId) ?? 0,
  institution: row.institution.trim(),
  headOfInstitution: row.headOfInstitution.trim(),
  dateFrom: row.dateFrom,
  dateTo: row.dateTo,
  place: emptyToUndefined(row.place),
})

/**
 * The JSON body of an add: the trimmed texts (a blank one is left out), the selects as numbers, the mailing address only when it differs, the sign-in data only
 * with sign-in access, the grids. `choosesParish` is false in the Parish portal, where the parish is never sent (the API takes the user's own).
 */
export const toReligiousPersonInput = (v: ReligiousPersonFormValues, choosesParish: boolean): ReligiousPersonInput => {
  const separate = !v.isMailingSameAsPhysical
  const sacraments = Object.fromEntries(SACRAMENT_KEYS.map((key) => [key, emptyToUndefined(v[key])]).filter(([, value]) => value !== undefined)) as Partial<Record<keyof ReligiousSacrament, string>>
  return {
    ...sacraments,
    parishId: choosesParish ? toPositiveInt(v.parishId) : undefined,
    missionParishId: toPositiveInt(v.missionParishId),
    prefixId: toPositiveInt(v.prefixId),
    firstName: v.firstName.trim(),
    middleName: emptyToUndefined(v.middleName),
    lastName: v.lastName.trim(),
    dateOfBirth: v.dateOfBirth,
    bloodGroupId: toPositiveInt(v.bloodGroupId),
    designationId: toPositiveInt(v.designationId) ?? 0,
    consecrators: emptyToUndefined(v.consecrators),
    mobile: v.mobile.trim(),
    email: v.email.trim(),
    fax: emptyToUndefined(v.fax),
    addressLine1: v.addressLine1.trim(),
    addressLine2: emptyToUndefined(v.addressLine2),
    city: v.city.trim(),
    stateId: toPositiveInt(v.stateId),
    zipCode: v.zipCode.trim(),
    countryId: toPositiveInt(v.countryId) ?? 0,
    isMailingSameAsPhysical: v.isMailingSameAsPhysical,
    mailingAddressLine1: separate ? emptyToUndefined(v.mailingAddressLine1) : undefined,
    mailingAddressLine2: separate ? emptyToUndefined(v.mailingAddressLine2) : undefined,
    mailingCity: separate ? emptyToUndefined(v.mailingCity) : undefined,
    mailingStateId: separate ? toPositiveInt(v.mailingStateId) : undefined,
    mailingZipCode: separate ? emptyToUndefined(v.mailingZipCode) : undefined,
    mailingCountryId: separate ? toPositiveInt(v.mailingCountryId) : undefined,
    mailingFax: separate ? emptyToUndefined(v.mailingFax) : undefined,
    notes: emptyToUndefined(v.notes),
    hasPortalAccess: v.hasPortalAccess,
    loginEmail: v.hasPortalAccess ? emptyToUndefined(v.loginEmail) : undefined,
    password: v.hasPortalAccess ? emptyToUndefined(v.password) : undefined,
    confirmPassword: v.hasPortalAccess ? emptyToUndefined(v.confirmPassword) : undefined,
    isActive: v.isActive,
    isLocked: v.isLocked,
    educations: v.educations.map(toEducationInput),
    formations: v.formations.map(toFormationInput),
  }
}

/** The JSON body of an update: the add body plus the id (an empty password keeps the current one; the photo has its own actions). */
export const toReligiousPersonUpdateInput = (id: number, v: ReligiousPersonFormValues, choosesParish: boolean): ReligiousPersonUpdateInput => ({ ...toReligiousPersonInput(v, choosesParish), id })

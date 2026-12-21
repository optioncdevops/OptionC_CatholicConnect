import type { TableState } from '@app/components/dataTable'
import type { FieldOption } from '@app/components/formControls'
import type { BadgeTone } from '@app/components/ui'
import { isoDatePart, todayIsoDate } from '@app/utilities/dateFormat'
import { digitsOnly, formatUsPhone } from '@app/utilities/inputFormat'
import { emptyToUndefined, intToText, toPositiveInt } from '@app/utilities/valueConvert'
import type { AcceptInput, AcceptValues, AdmissionLookups, AdmissionsTab, Application, ApplicationCounts, ApplicationFormValues, ApplicationInput, ApplicationQuery } from '../types/Admissions.types'
import { PATHS, PATH_MINOR, STAGES, STAGE_MINOR_PATHWAY, STAGE_PROPAEDEUTIC, UNITED_STATES_COUNTRY_ID, US_CITIZEN_NO } from '../validators/Admissions.validator'

export const ADMISSIONS_PATHS = { list: '/admissions', add: '/add-application', edit: '/edit-application', review: '/review-application' } as const

/** The answers of "Are You A United States Citizen?". */
export const US_CITIZEN_OPTIONS: FieldOption[] = [{ value: 'yes', label: 'Yes' }, { value: US_CITIZEN_NO, label: 'No' }]

/** The text of a yes / no answer that may be missing. */
export const yesNoLabel = (value: boolean | null): string => (value === null ? '-' : value ? 'Yes' : 'No')

/** Application status (backend byte): 1 New, 2 Missing Items, 3 Ready, 4 Accepted, 5 Returned. */
const STATUS_LABEL: Record<number, string> = { 1: 'New', 2: 'Missing Items', 3: 'Ready', 4: 'Accepted', 5: 'Returned' }
const STATUS_TONE: Record<number, BadgeTone> = { 1: 'neutral', 2: 'warning', 3: 'info', 4: 'success', 5: 'danger' }
export const statusLabel = (status: number): string => STATUS_LABEL[status] ?? ''
export const statusTone = (status: number): BadgeTone => STATUS_TONE[status] ?? 'neutral'

export const ADMISSIONS_TABS: readonly { key: AdmissionsTab; label: string }[] = [
  { key: 'all', label: 'All' }, ...(['1', '2', '3', '4', '5'] as const).map((key) => ({ key, label: statusLabel(Number(key)) })),
]

/** The field of `ApplicationCounts` each tab shows beside its label. */
export const TAB_COUNT: Record<AdmissionsTab, keyof ApplicationCounts> = {
  all: 'allCount', 1: 'newCount', 2: 'missingItemsCount', 3: 'readyCount', 4: 'acceptedCount', 5: 'returnedCount',
}

/** The label of a tab with its count in brackets ("Ready (3)"); the plain label until the counts arrive. */
export const tabLabelWithCount = (label: string, count: number | undefined): string => (count === undefined ? label : `${label} (${intToText(count)})`)

/** Checklist row status: 1 Missing, 2 Received, 3 Waived. */
const CHECKLIST_LABEL: Record<number, string> = { 1: 'Missing', 2: 'Received', 3: 'Waived' }
const CHECKLIST_TONE: Record<number, BadgeTone> = { 1: 'warning', 2: 'success', 3: 'neutral' }
export const checklistLabel = (status: number): string => CHECKLIST_LABEL[status] ?? ''
export const checklistTone = (status: number): BadgeTone => CHECKLIST_TONE[status] ?? 'neutral'

/** Sponsor type: 1 Diocese, 2 Congregation. */
export const sponsorTypeLabel = (type: number): string => (type === 2 ? 'Congregation' : 'Diocese')
export const sponsorTypeTone = (type: number): BadgeTone => (type === 2 ? 'gold' : 'primary')

/** Source: 1 Sent From Sponsor, 2 Paper Application. */
export const isSentFromSponsor = (source: number): boolean => source === 1
export const sourceLabel = (source: number): string => (isSentFromSponsor(source) ? 'Sent From Sponsor' : 'Paper Application')

/** Duplicate kind: 1 Seminarian, 2 Application. */
export const duplicateKindLabel = (kind: number): string => (kind === 1 ? 'Seminarian' : 'Application')

export const pathLabel = (path: number): string => PATHS.find((item) => item.id === path)?.name ?? ''
export const stageLabel = (stageId: number | null): string => STAGES.find((item) => item.id === stageId)?.name ?? ''

export const PATH_OPTIONS: FieldOption[] = PATHS.map((path) => ({ value: String(path.id), label: path.name }))

/** The stages other than Propaedeutic an applicant may ask to start in (with a written reason). */
export const OTHER_STAGE_OPTIONS: FieldOption[] = STAGES.filter((stage) => stage.id !== STAGE_PROPAEDEUTIC && stage.id !== STAGE_MINOR_PATHWAY).map((stage) => ({ value: String(stage.id), label: stage.name }))

/** The start years offered: the current academic year of the seminary (else this year) and the two after it. */
export function startYearOptions(currentAcademicYear: string | null | undefined): FieldOption[] {
  const first = Number((currentAcademicYear ?? todayIsoDate()).slice(0, 4))
  return [0, 1, 2].map((offset) => `${String(first + offset)}-${String(first + offset + 1)}`).map((year) => ({ value: year, label: year }))
}

/** The option value of a sponsor: its type and id (`1:12`), since a diocese and a congregation may share an id. */
const sponsorValue = (sponsor: { sponsorType: number; id: number }): string => `${String(sponsor.sponsorType)}:${String(sponsor.id)}`

/** A sponsor option: the value holds the sponsor type and id (`1:12`). */
export const sponsorOptions = (lookups: AdmissionLookups | undefined): FieldOption[] =>
  (lookups?.sponsors ?? []).map((sponsor) => ({ value: sponsorValue(sponsor), label: sponsor.name, description: sponsorTypeLabel(sponsor.sponsorType) }))

/** The default Sponsor Contact of a sponsor option value, its parts separated by commas; a part of ten digits is shown as a phone `(999) 999-9999`. '' when the sponsor has none or none is chosen. */
export const sponsorContactOf = (lookups: AdmissionLookups | undefined, value: string): string =>
  (lookups?.sponsors.find((sponsor) => sponsorValue(sponsor) === value)?.contact ?? '')
    .split(', ')
    .map((part) => (!part.includes('@') && digitsOnly(part).length === 10 ? formatUsPhone(part) : part))
    .join(', ')

/** The country options of the address. */
export const countryOptions = (lookups: AdmissionLookups | undefined): FieldOption[] => (lookups?.countries ?? []).map((country) => ({ value: String(country.id), label: country.name }))

/** The ethnicity options of the master list; the value is the name, which the application keeps. A saved name no longer in the list stays as an option. */
export const ethnicityOptions = (lookups: AdmissionLookups | undefined, current: string): FieldOption[] => {
  const options = (lookups?.ethnicities ?? []).map((ethnicity) => ({ value: ethnicity.name, label: ethnicity.name }))
  return current !== '' && !options.some((option) => option.value === current) ? [...options, { value: current, label: current }] : options
}

/** The states of the chosen country (none until a country is chosen). */
export const statesOfCountry = (lookups: AdmissionLookups | undefined, countryId: string): FieldOption[] =>
  (lookups?.states ?? []).filter((state) => String(state.countryId) === countryId).map((state) => ({ value: String(state.id), label: state.name }))

/** True when the application asks to start in a PPF stage after Propaedeutic. */
export const asksOtherStage = (application: Pick<Application, 'path' | 'intendedStageId'>): boolean =>
  application.path !== PATH_MINOR && application.intendedStageId !== null && application.intendedStageId > STAGE_PROPAEDEUTIC && application.intendedStageId < STAGE_MINOR_PATHWAY

/** The stages an accepted man can start in: Propaedeutic by default, the Minor Seminary pathway for a minor seminarian, another PPF stage only when the application asked with a reason. */
export function stageOptions(application: Pick<Application, 'path' | 'intendedStageId'>): FieldOption[] {
  if (application.path === PATH_MINOR) return [{ value: String(STAGE_MINOR_PATHWAY), label: stageLabel(STAGE_MINOR_PATHWAY) }]
  return STAGES.filter((stage) => stage.id === STAGE_PROPAEDEUTIC || (asksOtherStage(application) && stage.id !== STAGE_MINOR_PATHWAY)).map((stage) => ({ value: String(stage.id), label: stage.name }))
}

export const toAcceptValues = (application: Application | undefined): AcceptValues => ({
  startDate: todayIsoDate(),
  stage: String(application?.path === PATH_MINOR ? STAGE_MINOR_PATHWAY : application && asksOtherStage(application) ? application.intendedStageId : STAGE_PROPAEDEUTIC),
  yearLevel: '',
  formatorId: '',
})

export const toAcceptInput = (id: number, values: AcceptValues): AcceptInput => ({
  id, startDate: values.startDate, stageId: Number(values.stage), yearLevelId: toPositiveInt(values.yearLevel), formatorStaffId: toPositiveInt(values.formatorId),
})

export const EMPTY_APPLICATION_VALUES: ApplicationFormValues = {
  firstName: '', lastName: '', dateOfBirth: '', email: '', phone: '', address: '', city: '', countryId: UNITED_STATES_COUNTRY_ID, stateId: '', zipCode: '', parish: '', parishCity: '', parishPastor: '', parishPhone: '',
  fatherName: '', fatherOccupation: '', fatherPhone: '', fatherEmail: '', motherName: '', motherOccupation: '', motherPhone: '', motherEmail: '', usCitizen: '', originCountryId: '', ethnicity: '', guardianName: '', guardianEmail: '', guardianPhone: '',
  sponsorId: '', sponsorContact: '', path: '', startYear: '', education: [{ school: '', program: '', years: '' }], priorFormation: '', startingStageOther: false, startingStage: '',
  startingStageReason: '',
}

export function toApplicationInput(values: ApplicationFormValues, minor: boolean): ApplicationInput {
  const [sponsorType, sponsorId] = values.sponsorId.split(':').map(Number)
  const otherStage = values.path !== String(PATH_MINOR) && values.priorFormation.trim() !== '' && values.startingStageOther
  return {
    firstName: values.firstName.trim(), lastName: values.lastName.trim(), dateOfBirth: values.dateOfBirth, email: emptyToUndefined(values.email.trim()), mobile: emptyToUndefined(values.phone.trim()),
    addressLine: emptyToUndefined(values.address.trim()), city: emptyToUndefined(values.city.trim()),
    countryId: Number(values.countryId), stateId: Number(values.stateId), zipCode: values.zipCode.trim(), homeParish: emptyToUndefined(values.parish.trim()),
    sponsorType: sponsorType ?? 0, sponsorId: sponsorId ?? 0, sponsorContact: emptyToUndefined(values.sponsorContact.trim()), path: Number(values.path), startYear: values.startYear,
    stageId: otherStage ? toPositiveInt(values.startingStage) : undefined, startStageReason: otherStage ? values.startingStageReason.trim() : undefined,
    priorFormation: emptyToUndefined(values.priorFormation.trim()),
    education: values.education.map((row) => ({ school: row.school.trim(), program: row.program.trim(), years: row.years.trim() })),
    guardianName: minor ? values.guardianName.trim() : undefined, guardianEmail: minor ? emptyToUndefined(values.guardianEmail.trim()) : undefined,
    guardianPhone: minor ? emptyToUndefined(values.guardianPhone.trim()) : undefined,
    parishCity: emptyToUndefined(values.parishCity.trim()), parishPastor: emptyToUndefined(values.parishPastor.trim()), parishPhone: emptyToUndefined(values.parishPhone.trim()),
    fatherName: emptyToUndefined(values.fatherName.trim()), fatherOccupation: emptyToUndefined(values.fatherOccupation.trim()), fatherPhone: emptyToUndefined(values.fatherPhone.trim()),
    fatherEmail: emptyToUndefined(values.fatherEmail.trim()), motherName: emptyToUndefined(values.motherName.trim()), motherOccupation: emptyToUndefined(values.motherOccupation.trim()),
    motherPhone: emptyToUndefined(values.motherPhone.trim()), motherEmail: emptyToUndefined(values.motherEmail.trim()),
    isUsCitizen: values.usCitizen === '' ? undefined : values.usCitizen !== US_CITIZEN_NO,
    originCountryId: values.usCitizen === US_CITIZEN_NO ? toPositiveInt(values.originCountryId) : undefined, ethnicity: emptyToUndefined(values.ethnicity.trim()),
  }
}

/** The form values of Edit Application from the saved application; the sponsor option value holds its type and id (`1:12`). */
export function toApplicationFormValues(application: Application): ApplicationFormValues {
  const otherStage = asksOtherStage(application)
  return {
    firstName: application.firstName, lastName: application.lastName, dateOfBirth: isoDatePart(application.dateOfBirth), email: application.email ?? '', phone: application.mobile ?? '',
    address: application.addressLine ?? '', city: application.city ?? '', countryId: application.countryId ? String(application.countryId) : UNITED_STATES_COUNTRY_ID,
    stateId: application.stateId ? String(application.stateId) : '', zipCode: application.zipCode ?? '', parish: application.homeParish ?? '',
    parishCity: application.parishCity ?? '', parishPastor: application.parishPastor ?? '', parishPhone: application.parishPhone ?? '',
    fatherName: application.fatherName ?? '', fatherOccupation: application.fatherOccupation ?? '', fatherPhone: application.fatherPhone ?? '', fatherEmail: application.fatherEmail ?? '',
    motherName: application.motherName ?? '', motherOccupation: application.motherOccupation ?? '', motherPhone: application.motherPhone ?? '', motherEmail: application.motherEmail ?? '',
    usCitizen: application.isUsCitizen === null ? '' : application.isUsCitizen ? 'yes' : US_CITIZEN_NO,
    originCountryId: application.originCountryId ? String(application.originCountryId) : '', ethnicity: application.ethnicity ?? '',
    guardianName: application.guardianName ?? '', guardianEmail: application.guardianEmail ?? '', guardianPhone: application.guardianPhone ?? '',
    sponsorId: application.sponsorId ? sponsorValue({ sponsorType: application.sponsorType, id: application.sponsorId }) : '', sponsorContact: application.sponsorContact ?? '', path: String(application.path), startYear: application.startYear,
    education: application.education.length > 0 ? application.education.map((row) => ({ school: row.school, program: row.program ?? '', years: row.years ?? '' })) : [{ school: '', program: '', years: '' }],
    priorFormation: application.priorFormation ?? '', startingStageOther: otherStage, startingStage: otherStage ? String(application.intendedStageId) : '',
    startingStageReason: application.startStageReason ?? '',
  }
}

/** The list's sortable columns and the API's sort names. */
const SORT_BY: Record<string, string> = { applicant: 'Applicant', sponsor: 'Sponsor', sponsorType: 'SponsorType', path: 'Path', startYear: 'StartYear', source: 'Source', receivedOn: 'ReceivedOn', missingCount: 'MissingCount', status: 'Status' }

/** The list query from the table state and the status tab. */
export const toApplicationQuery = (state: TableState, tab: AdmissionsTab): ApplicationQuery => ({
  pageNumber: state.pageIndex + 1,
  pageSize: state.pageSize,
  search: emptyToUndefined(state.search),
  sortBy: state.sorting[0] ? SORT_BY[state.sorting[0].id] : undefined,
  sortDescending: state.sorting[0]?.desc,
  status: tab === 'all' ? undefined : Number(tab),
})

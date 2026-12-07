import type { FieldOption } from '@app/components/formControls'
import { toPositiveInt } from '@app/utilities/valueConvert'
import type { SeminaryProfile, SeminaryProfileInput, SeminaryProfileValues } from '../types/SeminaryProfile.types'
import { SEMINARY_TYPE_IDS } from '../validators/SeminaryProfile.validator'

export const SEMINARY_TYPE_OPTIONS: FieldOption[] = [
  { value: SEMINARY_TYPE_IDS.minor, label: 'Minor Seminary' },
  { value: SEMINARY_TYPE_IDS.major, label: 'Major Seminary' },
  { value: SEMINARY_TYPE_IDS.religious, label: 'Religious Seminary' },
]

/** The four stages of the Program of Priestly Formation a seminary can offer (Seminary.Stage ids 1 to 4). */
export const STAGE_OPTIONS: FieldOption[] = [
  { value: '1', label: 'Propaedeutic' },
  { value: '2', label: 'Discipleship' },
  { value: '3', label: 'Configuration' },
  { value: '4', label: 'Vocational Synthesis' },
]

/** The stage a Minor Seminary offers instead of the PPF stages (Seminary.Stage id 5). */
const MINOR_PATHWAY_STAGE_ID = 5

/** The owner types (Seminary.Seminary.OwnerType). */
const OWNER_TYPE_LABELS: Record<number, string> = { 1: 'Diocese', 2: 'Congregation' }

export const isCongregationOwned = (ownerType: string): boolean => ownerType === OWNER_TYPE_LABELS[2]

/** The seminary types the owner allows: a Religious Seminary only under a congregation. */
export const seminaryTypeOptionsFor = (ownerType: string): FieldOption[] => (isCongregationOwned(ownerType) ? SEMINARY_TYPE_OPTIONS : SEMINARY_TYPE_OPTIONS.filter((option) => option.value !== SEMINARY_TYPE_IDS.religious))

export function toSeminaryProfileValues(seminary: SeminaryProfile | undefined): SeminaryProfileValues {
  return {
    name: seminary?.name ?? '', type: seminary ? String(seminary.seminaryType) : '',
    stagesOffered: (seminary?.stageIds ?? []).filter((stage) => stage !== MINOR_PATHWAY_STAGE_ID).map(String),
    address: seminary?.addressLine1 ?? '', city: seminary?.city ?? '', state: seminary?.stateName ?? '', country: seminary?.countryName ?? '', zipCode: seminary?.zipCode ?? '',
    countryId: seminary ? String(seminary.countryId) : '', phone: seminary?.phone ?? '', fax: seminary?.fax ?? '',
    email: seminary?.email ?? '', website: seminary?.website ?? '', academicYear: seminary?.currentAcademicYear ?? '', ownerType: seminary ? OWNER_TYPE_LABELS[seminary.ownerType] ?? '' : '',
    owner: seminary?.ownerName ?? '', province: seminary?.ownerProvinceName ?? '', locatedIn: seminary?.locatedInDioceseName ?? '', status: seminary ? (seminary.isActive ? 'Active' : 'Inactive') : '',
  }
}

const orNull = (text: string): string | null => text.trim() || null

/** The editable part of the form; the fields the page does not show (established date, second address line, county, state, country, start month) go back unchanged. */
export const toSeminaryProfileInput = (values: SeminaryProfileValues, seminary: SeminaryProfile): SeminaryProfileInput => ({
  name: values.name.trim(), abbreviation: seminary.abbreviation, seminaryType: toPositiveInt(values.type) ?? seminary.seminaryType,
  stageIds: values.type === SEMINARY_TYPE_IDS.minor ? [MINOR_PATHWAY_STAGE_ID] : values.stagesOffered.map((stage) => toPositiveInt(stage)).filter((stage): stage is number => stage !== undefined),
  establishedOn: seminary.establishedOn, addressLine1: orNull(values.address), addressLine2: seminary.addressLine2, city: values.city.trim(), county: seminary.county, stateId: seminary.stateId,
  zipCode: orNull(values.zipCode), countryId: seminary.countryId, phone: orNull(values.phone), fax: orNull(values.fax), email: values.email.trim(), website: orNull(values.website),
  academicYearStartMonth: seminary.academicYearStartMonth, currentAcademicYear: values.academicYear.trim(),
})

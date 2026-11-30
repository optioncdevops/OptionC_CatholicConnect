import type { FieldOption } from '@app/components/formControls'
import { PPF_STAGES } from '@prototype'
import type { FormationStage, Seminary, SeminaryProfileInput, SeminaryProfileValues, SeminaryType } from '../types/SeminaryProfile.types'
import { SEMINARY_TYPES } from '../validators/SeminaryProfile.validator'

export const SEMINARY_TYPE_OPTIONS: FieldOption[] = SEMINARY_TYPES.map((type) => ({ value: type, label: type }))

/** The four stages of the Program of Priestly Formation a seminary can offer. */
export const STAGE_OPTIONS: FieldOption[] = PPF_STAGES.map((stage) => ({ value: stage, label: stage }))

export function toSeminaryProfileValues(seminary: Seminary | undefined): SeminaryProfileValues {
  return {
    name: seminary?.name ?? '', abbreviation: seminary?.abbreviation ?? '', type: seminary?.type ?? '', stagesOffered: (seminary?.stagesOffered ?? []).filter((stage) => stage !== 'Minor Seminary Pathway'),
    address: seminary?.address ?? '', city: seminary?.city ?? '', state: seminary?.state ?? '', country: seminary?.country ?? '', phone: seminary?.phone ?? '', email: seminary?.email ?? '',
    website: seminary?.website ?? '', academicYear: seminary?.academicYear ?? '', ownerType: seminary?.ownerType ?? '', owner: seminary?.owner ?? '', province: seminary?.province ?? '',
    locatedIn: seminary?.locatedIn ?? '', status: seminary?.status ?? '',
  }
}

/** The editable part of the form (the owner's fields are never sent). */
export const toSeminaryProfileInput = (values: SeminaryProfileValues): SeminaryProfileInput => ({
  name: values.name.trim(), abbreviation: values.abbreviation.trim(), type: values.type as SeminaryType, stagesOffered: values.stagesOffered as FormationStage[], address: values.address.trim(),
  city: values.city.trim(), state: values.state.trim(), country: values.country.trim(), phone: values.phone.trim(), email: values.email.trim(), website: values.website.trim(), academicYear: values.academicYear.trim(),
})

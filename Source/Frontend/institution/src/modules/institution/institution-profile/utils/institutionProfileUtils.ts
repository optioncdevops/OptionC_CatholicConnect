import { formatDate } from '@app/utilities/dateFormat'
import { emptyToUndefined, idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type { InstitutionProfile, InstitutionProfileFormValues, InstitutionProfileInput, SupportingParish } from '../types/InstitutionProfile.types'

/** An empty form (shown until the profile arrives). */
export const emptyInstitutionProfile = (): InstitutionProfileFormValues => ({
  addressLine1: '', addressLine2: '', city: '', countryId: '', stateId: '', zipCode: '', phone: '', email: '', website: '', motto: '', vision: '', mission: '', logo: [], removeLogo: false,
})

/** Fills the form from the profile: a missing text is an empty field, the ids become text for the selects. */
export const toInstitutionProfileFormValues = (institution: InstitutionProfile): InstitutionProfileFormValues => ({
  addressLine1: institution.addressLine1 ?? '',
  addressLine2: institution.addressLine2 ?? '',
  city: institution.city ?? '',
  countryId: idToText(institution.countryId),
  stateId: idToText(institution.stateId),
  zipCode: institution.zipCode ?? '',
  phone: institution.phone ?? '',
  email: institution.email ?? '',
  website: institution.website ?? '',
  motto: institution.motto ?? '',
  vision: institution.vision ?? '',
  mission: institution.mission ?? '',
  logo: [],
  removeLogo: false,
})

/** The body of a save: the trimmed texts (an empty one is not sent), the ids as numbers, the chosen logo; `removeLogo` only when no new logo is sent. */
export const toInstitutionProfileInput = (v: InstitutionProfileFormValues): InstitutionProfileInput => ({
  addressLine1: emptyToUndefined(v.addressLine1),
  addressLine2: emptyToUndefined(v.addressLine2),
  city: emptyToUndefined(v.city),
  stateId: toPositiveInt(v.stateId),
  zipCode: emptyToUndefined(v.zipCode),
  countryId: toPositiveInt(v.countryId),
  phone: emptyToUndefined(v.phone),
  email: emptyToUndefined(v.email),
  website: emptyToUndefined(v.website),
  motto: emptyToUndefined(v.motto),
  vision: emptyToUndefined(v.vision),
  mission: emptyToUndefined(v.mission),
  logo: v.logo[0],
  removeLogo: v.removeLogo && v.logo.length === 0,
})

/** The owner kinds of the register (`dbo.Institution.SponsorKind`). */
const OWNER_KIND_NAMES: Readonly<Record<number, string>> = Object.freeze({ 1: 'Diocese', 2: 'Parish', 3: 'Congregation', 4: 'Independent Catholic' })

/** The owner of the institution as one text ("Parish: St Mary"; an independent Catholic institution is its kind only). */
export const ownerText = (institution: InstitutionProfile): string => {
  const kind = OWNER_KIND_NAMES[institution.sponsorKind] ?? ''
  return institution.sponsorKind === 4 ? kind : joinFilled([kind, institution.ownerName], ': ')
}

/** The supporting parishes on one line, or `-`. */
export const supportingParishesText = (parishes: readonly SupportingParish[]): string => joinFilled(parishes.map((parish) => parish.parishName))

/** The status of the institution as the owner set it. */
export const institutionStatusText = (institution: InstitutionProfile): string => {
  if (institution.closedOn) return `Closed On ${formatDate(institution.closedOn)}`
  return institution.isActive ? 'Active' : 'Inactive'
}

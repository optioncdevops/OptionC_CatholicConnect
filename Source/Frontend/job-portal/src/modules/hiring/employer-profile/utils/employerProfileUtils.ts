import { emptyToUndefined } from '@app/utilities/valueConvert'
import type { EmployerProfile, EmployerProfileFormValues, EmployerProfileInput } from '../types/EmployerProfile.types'

/** The form before the profile has loaded. */
export const emptyEmployerProfile = (): EmployerProfileFormValues => ({ about: '', website: '' })

/** Fills the form from the API answer. */
export const toEmployerProfileFormValues = (profile: EmployerProfile): EmployerProfileFormValues => ({ about: profile.about ?? '', website: profile.website ?? '' })

/** The JSON body of a save: an empty value is sent as `null`. */
export const toEmployerProfileInput = (values: EmployerProfileFormValues): EmployerProfileInput => ({
  about: emptyToUndefined(values.about) ?? null,
  website: emptyToUndefined(values.website) ?? null,
})

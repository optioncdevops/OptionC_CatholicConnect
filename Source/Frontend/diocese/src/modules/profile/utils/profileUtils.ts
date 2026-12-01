import { formatUsPhone, formatUsZip } from '@app/utilities/inputFormat'
import { idToText, joinFilled, toPositiveInt } from '@app/utilities/valueConvert'
import type { ChangePasswordFormValues, ContactFormValues, ContactInput, Profile } from '../types/Profile.types'

/** An empty change password form. */
export const emptyChangePassword = (): ChangePasswordFormValues => ({ currentPassword: '', newPassword: '', confirmPassword: '' })

/** The full name of the user. */
export const profileFullName = (profile: Pick<Profile, 'firstName' | 'lastName'>): string => `${profile.firstName} ${profile.lastName ?? ''}`.trim()

/** An address as one line for the read-only card: the filled parts joined with commas, or `-` when nothing is filled. */
export const addressLine = (parts: (string | null | undefined)[]): string => joinFilled(parts)

/** Fills the Contact Details form from the profile (a missing value is an empty field; the ids become text for the selects). */
export const toContactFormValues = (profile: Profile): ContactFormValues => ({
  mobile: formatUsPhone(profile.mobile),
  addressLine1: profile.addressLine1 ?? '',
  addressLine2: profile.addressLine2 ?? '',
  city: profile.city ?? '',
  stateId: idToText(profile.stateId),
  zipCode: formatUsZip(profile.zipCode),
  countryId: idToText(profile.countryId),
  mailingSameAsAddress: profile.mailingSameAsAddress,
  mailingAddressLine1: profile.mailingAddressLine1 ?? '',
  mailingAddressLine2: profile.mailingAddressLine2 ?? '',
  mailingCity: profile.mailingCity ?? '',
  mailingStateId: idToText(profile.mailingStateId),
  mailingZipCode: formatUsZip(profile.mailingZipCode),
  mailingCountryId: idToText(profile.mailingCountryId),
})

/** The body of a contact save: the trimmed texts, the ids as numbers (a blank select is left out), the mailing fields only when the mailing address differs. */
export const toContactInput = (values: ContactFormValues): ContactInput => {
  const input: ContactInput = {
    mobile: values.mobile.trim(),
    addressLine1: values.addressLine1.trim(),
    addressLine2: values.addressLine2.trim() || undefined,
    city: values.city.trim(),
    stateId: toPositiveInt(values.stateId),
    zipCode: values.zipCode.trim(),
    countryId: toPositiveInt(values.countryId) ?? 0,
    mailingSameAsAddress: values.mailingSameAsAddress,
  }
  if (!values.mailingSameAsAddress) {
    input.mailingAddressLine1 = values.mailingAddressLine1.trim()
    input.mailingAddressLine2 = values.mailingAddressLine2.trim() || undefined
    input.mailingCity = values.mailingCity.trim()
    input.mailingStateId = toPositiveInt(values.mailingStateId)
    input.mailingZipCode = values.mailingZipCode.trim()
    input.mailingCountryId = toPositiveInt(values.mailingCountryId)
  }
  return input
}

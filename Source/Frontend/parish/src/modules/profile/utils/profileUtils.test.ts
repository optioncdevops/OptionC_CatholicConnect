import { describe, expect, it } from 'vitest'
import type { Profile } from '../types/Profile.types'
import { PROFILE_MESSAGES, contactSchema, validatePhoto } from '../validators/Profile.validator'
import { addressLine, emptyContact, profileFullName, toContactFormValues, toContactInput } from './profileUtils'

const profile: Profile = {
  userId: 7,
  firstName: 'Ann',
  lastName: 'Lee',
  email: 'ann@example.org',
  roleName: 'Staff',
  parishName: 'St. Mary',
  mobile: '5551234567',
  mailingAddressLine1: '1 Main St',
  mailingAddressLine2: null,
  mailingCity: 'Springfield',
  mailingStateId: 5,
  mailingStateName: 'Texas',
  mailingCountryId: 1,
  mailingCountryName: 'United States',
  mailingZipCode: '12345',
  isPhysicalSameAsMailing: true,
  physicalAddressLine1: '1 Main St',
  physicalAddressLine2: null,
  physicalCity: 'Springfield',
  physicalStateId: 5,
  physicalStateName: 'Texas',
  physicalCountryId: 1,
  physicalCountryName: 'United States',
  physicalZipCode: '12345',
  hasPhoto: false,
}

const stateRequired = (countryId: string) => countryId === '1'

describe('profile utils', () => {
  it('builds the full name and an address line', () => {
    expect(profileFullName(profile)).toBe('Ann Lee')
    expect(profileFullName({ firstName: 'Ann', lastName: null })).toBe('Ann')
    expect(addressLine(['1 Main St', null, 'Springfield', ' ', 'Texas'])).toBe('1 Main St, Springfield, Texas')
    expect(addressLine([null, ''])).toBe('-')
  })

  it('fills the form from the profile and starts empty with the same physical address', () => {
    expect(toContactFormValues(profile)).toMatchObject({ mobile: '5551234567', mailingStateId: '5', mailingCountryId: '1', mailingAddressLine2: '', isPhysicalSameAsMailing: true })
    expect(emptyContact()).toMatchObject({ mobile: '', mailingCountryId: '', isPhysicalSameAsMailing: true })
  })

  it('sends the physical fields only when they differ and leaves blank selects out', () => {
    const values = { ...toContactFormValues(profile), mailingAddressLine2: ' Suite 2 ', physicalAddressLine1: 'ignored' }
    expect(toContactInput(values)).toEqual({ mobile: '5551234567', mailingAddressLine1: '1 Main St', mailingAddressLine2: 'Suite 2', mailingCity: 'Springfield', mailingStateId: 5, mailingCountryId: 1, mailingZipCode: '12345', isPhysicalSameAsMailing: true })
    const different = toContactInput({ ...values, isPhysicalSameAsMailing: false, physicalAddressLine1: '2 Side St', physicalCity: 'Shelbyville', physicalCountryId: '2', physicalStateId: '', physicalZipCode: 'A1B 2C3' })
    expect(different).toMatchObject({ isPhysicalSameAsMailing: false, physicalAddressLine1: '2 Side St', physicalCountryId: 2, physicalStateId: undefined, physicalZipCode: 'A1B 2C3' })
  })
})

describe('contactSchema', () => {
  it('accepts the stored details and requires the state where the country has states', () => {
    expect(contactSchema(stateRequired).safeParse(toContactFormValues(profile)).success).toBe(true)
    const noState = contactSchema(stateRequired).safeParse({ ...toContactFormValues(profile), mailingStateId: '' })
    expect(noState.error?.issues.map((issue) => issue.message)).toEqual([PROFILE_MESSAGES.stateRequired])
  })

  it('checks the mobile digits and the United States zip format', () => {
    const messages = contactSchema(stateRequired).safeParse({ ...toContactFormValues(profile), mobile: '555-1234', mailingZipCode: '1234' }).error?.issues.map((issue) => issue.message)
    expect(messages).toEqual([PROFILE_MESSAGES.mobileInvalid, PROFILE_MESSAGES.zipInvalidUnitedStates])
  })

  it('requires the physical address only when it differs', () => {
    const same = contactSchema(stateRequired).safeParse({ ...toContactFormValues(profile), physicalAddressLine1: '' })
    expect(same.success).toBe(true)
    const different = contactSchema(stateRequired).safeParse({ ...emptyContact(), ...toContactFormValues(profile), isPhysicalSameAsMailing: false, physicalAddressLine1: '', physicalCity: '', physicalCountryId: '', physicalZipCode: '' })
    expect(different.error?.issues.map((issue) => issue.message)).toEqual([PROFILE_MESSAGES.address1Required, PROFILE_MESSAGES.cityRequired, PROFILE_MESSAGES.countryRequired, PROFILE_MESSAGES.zipRequired])
  })
})

describe('validatePhoto', () => {
  it('accepts a PNG or JPEG within 1 MB and refuses the rest', () => {
    expect(validatePhoto(new File(['x'], 'me.png'))).toBeUndefined()
    expect(validatePhoto(new File(['x'], 'me.gif'))).toBe(PROFILE_MESSAGES.photoType)
    expect(validatePhoto(new File([new Uint8Array(1_048_576 + 1)], 'me.jpg'))).toBe(PROFILE_MESSAGES.photoSize)
  })
})

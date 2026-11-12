import { describe, expect, it } from 'vitest'
import type { ParishProfile } from '../types/ParishProfile.types'
import { PARISH_PROFILE_MESSAGES, parishProfileSchema, validateParishLogo } from '../validators/ParishProfile.validator'
import { clergyRoleTone, emptyParishProfile, parishAddressLine, toFormValues, toUpdateInput } from './parishProfileUtils'

const parish: ParishProfile = {
  id: 12, code: 'SM', name: 'St. Mary', patron: 'Mary', dioceseId: 1, dioceseName: 'Springfield', vicariateId: 3, vicariateName: 'North', pastorId: 10, pastorName: 'Fr. John',
  startedOn: '1950-01-01T00:00:00', establishedOn: '1951-06-15T00:00:00', addressLine1: '1 Main St', addressLine2: null, city: 'Springfield', stateId: 33, stateName: 'New York',
  zipCode: '12345', countryId: 1, countryName: 'United States', mobile: '(555) 123-4567', landline: null, email: 'parish@example.org', website: null, landmark: null, history: null, notes: null,
  hasLogo: false, missionParishCount: 2,
}
const clergy = [{ userId: 10, roleId: 6 }, { userId: 11, roleId: 11 }, { userId: 12, roleId: 12 }]
const stateRequired = (countryId: string) => countryId === '1'

describe('toFormValues and toUpdateInput', () => {
  it('fills the form from the profile with the clergy split by role and the dates as yyyy-MM-dd', () => {
    expect(toFormValues(parish, clergy)).toMatchObject({ startedOn: '1950-01-01', establishedOn: '1951-06-15', countryId: '1', stateId: '33', vicariateId: '3', pastorId: '10', associatePastorIds: ['11'], assistantPastorIds: ['12'], addressLine2: '', logo: [], removeLogo: false })
  })

  it('sends the ids as numbers, leaves blank optional texts out and removes the logo only without a new file', () => {
    const values = toFormValues(parish, clergy)
    expect(toUpdateInput({ ...values, landline: '  ', removeLogo: true })).toMatchObject({ countryId: 1, stateId: 33, vicariateId: 3, pastorId: 10, associatePastorIds: [11], assistantPastorIds: [12], landline: undefined, logo: undefined, removeLogo: true })
    const logo = new File(['x'], 'logo.png')
    expect(toUpdateInput({ ...values, logo: [logo], removeLogo: true, vicariateId: '', pastorId: '' })).toMatchObject({ logo, removeLogo: false, vicariateId: undefined, pastorId: undefined })
  })

  it('starts an empty form and joins the address', () => {
    expect(emptyParishProfile()).toMatchObject({ name: '', countryId: '', associatePastorIds: [] })
    expect(parishAddressLine(parish)).toBe('1 Main St, Springfield, New York, 12345, United States')
    expect(clergyRoleTone(6)).toBe('primary')
    expect(clergyRoleTone(12)).toBe('neutral')
  })
})

describe('parishProfileSchema', () => {
  it('accepts the filled form and reports the missing fields of an empty one', () => {
    expect(parishProfileSchema(stateRequired).safeParse(toFormValues(parish, clergy)).success).toBe(true)
    const messages = parishProfileSchema(stateRequired).safeParse(emptyParishProfile()).error?.issues.map((issue) => issue.message)
    expect(messages).toContain(PARISH_PROFILE_MESSAGES.nameRequired)
    expect(messages).toContain(PARISH_PROFILE_MESSAGES.countryRequired)
  })

  it('refuses a priest chosen twice, a United States zip in the wrong format, a missing state and a website without http', () => {
    const values = toFormValues(parish, clergy)
    const issues = (changes: Partial<typeof values>) => parishProfileSchema(stateRequired).safeParse({ ...values, ...changes }).error?.issues.map((issue) => issue.message)
    expect(issues({ assistantPastorIds: ['11'] })).toEqual([PARISH_PROFILE_MESSAGES.clergyDuplicate])
    expect(issues({ zipCode: '1234' })).toEqual([PARISH_PROFILE_MESSAGES.zipInvalidUnitedStates])
    expect(issues({ stateId: '' })).toEqual([PARISH_PROFILE_MESSAGES.stateRequired])
    expect(issues({ website: 'www.example.org' })).toEqual([PARISH_PROFILE_MESSAGES.websiteInvalid])
    expect(issues({ establishedOn: '1940-01-01' })).toEqual([PARISH_PROFILE_MESSAGES.establishmentBeforeStart])
  })
})

describe('validateParishLogo', () => {
  it('accepts a PNG or JPEG within 1 MB and refuses the rest', () => {
    expect(validateParishLogo(new File(['x'], 'logo.png'))).toBeUndefined()
    expect(validateParishLogo(new File(['x'], 'logo.gif'))).toBe(PARISH_PROFILE_MESSAGES.logoType)
    expect(validateParishLogo(new File([new Uint8Array(1_048_576 + 1)], 'logo.jpg'))).toBe(PARISH_PROFILE_MESSAGES.logoSize)
  })
})

import { describe, expect, it } from 'vitest'
import { dioceseSchema, toInput } from './schema'

const valid = {
  code: 'DIO1', name: 'Diocese', motto: '', bishopId: '', bishopSecretaryId: '', vicarGeneralId: '', administratorId: '', startedOn: '2001-01-01', establishedOn: '2001-06-01',
  addressLine1: '1 Square', addressLine2: '', city: 'City', countryId: '1', stateId: '5', zipCode: '95014', email: 'office@example.org', mobile: '(555) 555-0101', phone: '', fax: '',
  website: '', history: '', notes: '',
}

/** The form preview mirrors the API validator (`DioceseDTOValidator`) and maps the form to the API body. */
describe('dioceseSchema', () => {
  it('accepts a complete form', () => {
    expect(dioceseSchema.safeParse(valid).success).toBe(true)
  })

  it.each([
    ['zipCode', '1234'],
    ['mobile', '555-0101'],
    ['fax', '555-FAX'],
    ['website', 'example.org'],
    ['stateId', ''],
  ])('refuses %s = %s', (field, value) => {
    expect(dioceseSchema.safeParse({ ...valid, [field]: value }).success).toBe(false)
  })

  it('refuses an establishment date before the start date', () => {
    const result = dioceseSchema.safeParse({ ...valid, establishedOn: '2000-01-01' })
    expect(result.success).toBe(false)
    expect(result.error?.issues[0]?.path).toEqual(['establishedOn'])
  })

  it('maps ids to numbers, empty choices and text to null and leaves the code out', () => {
    const input = toInput({ ...valid, bishopId: '101' })
    expect(input).toMatchObject({ bishopId: 101, administratorId: null, stateId: 5, countryId: 1, motto: null, website: null })
    expect(input).not.toHaveProperty('code')
  })
})

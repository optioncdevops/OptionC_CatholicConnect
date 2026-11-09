import { describe, expect, it } from 'vitest'
import type { ParishDetail } from '@app/types/parish'
import { emptyParish, parishSchema, toFormValues, toInput } from './schema'

const valid = {
  ...emptyParish(),
  name: 'St. Mary', patron: 'Our Lady', startedOn: '1990-01-01', establishedOn: '1990-06-01', addressLine1: '1 Church Road', city: 'Springfield', countryId: '1',
  stateId: '5', zipCode: '12345', mobile: '(555) 555-0102', email: 'stmary@example.org', adminFirstName: 'Anne', adminLastName: "O'Neil", adminGender: '1',
  adminEmail: 'office@example.org', adminPassword: 'Adm1n!Password', adminConfirmPassword: 'Adm1n!Password', pastorId: '201', associatePastorIds: ['202'],
}
const addSchema = parishSchema(true)
const editSchema = parishSchema(false)
const messages = (values: typeof valid, isNew = true) => {
  const result = parishSchema(isNew).safeParse(values)
  return result.success ? [] : result.error.issues.map((issue) => issue.message)
}

/** The form preview mirrors the API validators and maps the form to the API body. */
describe('parishSchema', () => {
  it('accepts a complete add form', () => {
    expect(addSchema.safeParse(valid).success).toBe(true)
  })

  it.each([
    ['name', ''],
    ['patron', ''],
    ['zipCode', '1234'],
    ['mobile', '555-0102'],
    ['website', 'ftp://example.org'],
    ['adminFirstName', 'Anne2'],
    ['adminGender', ''],
    ['startedOn', '2999-01-01'],
  ])('refuses %s = %s', (field, value) => {
    expect(addSchema.safeParse({ ...valid, [field]: value }).success).toBe(false)
  })

  it('requires the administrator password on an add only', () => {
    const noPassword = { ...valid, adminPassword: '', adminConfirmPassword: '' }
    expect(messages(noPassword)).toContain('Password is required')
    expect(editSchema.safeParse(noPassword).success).toBe(true)
  })

  it('refuses a weak password and a confirmation that differs', () => {
    expect(messages({ ...valid, adminPassword: 'alllowercase1', adminConfirmPassword: 'alllowercase1' })).toContain('Use upper and lower case letters, a digit and a symbol')
    expect(messages({ ...valid, adminConfirmPassword: 'Other!Pass1' })).toContain('The passwords do not match')
  })

  it('refuses a priest chosen twice and an establishment before the start', () => {
    expect(messages({ ...valid, assistantPastorIds: ['201'] })).toContain('A priest can be chosen only once')
    expect(messages({ ...valid, establishedOn: '1989-01-01' })).toContain('The establishment date cannot be before the start date')
  })
})

describe('parish mapping', () => {
  it('sends the code and clergy only on an add, ids as numbers and empty text as null', () => {
    expect(toInput({ ...valid, code: 'P1' }, true)).toMatchObject({ code: 'P1', pastorId: 201, associatePastorIds: [202], assistantPastorIds: [], vicariateId: null, landline: null, adminGender: 1 })
    const update = toInput({ ...valid, adminPassword: '', adminConfirmPassword: '' }, false)
    expect(update).not.toHaveProperty('code')
    expect(update).not.toHaveProperty('pastorId')
    expect(update.adminPassword).toBeNull()
  })

  it('fills the edit form from the API without any password', () => {
    const detail: ParishDetail = {
      parish: {
        id: 4, code: 'P4', name: 'St. Mary', patron: 'Our Lady', vicariateId: 2, vicariateName: 'South', establishedOn: '1990-06-01T00:00:00', pastorId: null, pastorName: null,
        city: 'Springfield', mobile: '(555) 555-0102', startedOn: '1990-01-01T00:00:00', addressLine1: '1 Church Road', addressLine2: null, stateId: 5, stateName: 'California',
        zipCode: '12345', countryId: 1, countryName: 'United States', landline: null, email: 'stmary@example.org', website: null, landmark: 'Square', history: null, notes: null,
      },
      missionParishes: [],
      administrator: { firstName: 'Anne', lastName: null, gender: 0, email: 'office@example.org' },
      clergy: [],
    }
    expect(toFormValues(detail)).toMatchObject({ vicariateId: '2', stateId: '5', establishedOn: '1990-06-01', adminGender: '0', adminLastName: '', adminPassword: '', landmark: 'Square' })
  })
})

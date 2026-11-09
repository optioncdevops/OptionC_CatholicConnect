import { describe, expect, it } from 'vitest'
import { emptyVicariate, toFormValues, toInput, vicariateSchema } from './schema'

const valid = { ...emptyVicariate(), name: 'North', vicarId: '201', startedOn: '2010-01-01', establishedOn: '2010-02-01', mobile: '(555) 555-0102', email: 'north@example.org' }

/** The form preview mirrors the API validator and maps the form to the API body. */
describe('vicariateSchema', () => {
  it('accepts a complete form without a code', () => {
    expect(vicariateSchema.safeParse(valid).success).toBe(true)
  })

  it.each([
    ['name', ''],
    ['vicarId', ''],
    ['mobile', '5555550102'],
    ['email', 'not-an-email'],
    ['startedOn', '2999-01-01'],
  ])('refuses %s = %s', (field, value) => {
    expect(vicariateSchema.safeParse({ ...valid, [field]: value }).success).toBe(false)
  })
})

describe('vicariate mapping', () => {
  it('sends the code only on an add, ids as numbers and empty text as null', () => {
    expect(toInput({ ...valid, code: 'VN1' }, true)).toMatchObject({ code: 'VN1', vicarId: 201, landline: null, notes: null })
    expect(toInput({ ...valid, code: 'VN1' }, false)).not.toHaveProperty('code')
  })

  it('fills the form from the API record with dates as yyyy-mm-dd', () => {
    const values = toFormValues({ id: 1, code: 'VN1', name: 'North', vicarId: 201, vicarName: 'Fr. A', startedOn: '2010-01-01T00:00:00', establishedOn: '2010-02-01T00:00:00', mobile: '(555) 555-0102', landline: null, email: 'n@example.org', notes: null })
    expect(values).toMatchObject({ vicarId: '201', startedOn: '2010-01-01', establishedOn: '2010-02-01', landline: '', notes: '' })
  })
})

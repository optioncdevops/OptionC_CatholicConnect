import { describe, expect, it } from 'vitest'
import { errorMessage } from '@app/api/unwrapEnvelope'
import type { ParishInput } from '@app/types/parish'
import { parishService } from './parishService'

const input: ParishInput = {
  name: 'St. Test Parish',
  dioceseId: 'd1',
  city: 'Springfield',
  priest: 'Fr. Test',
  email: 'office@example.org',
  phone: '555-0100',
  members: 10,
  status: 'Active',
  foundedOn: '1990-01-01',
  languages: ['English'],
  services: [],
  description: '',
  tags: [],
}

/** In mock mode the service answers with the status and the texts of the backend (`ErrorMessages`), so a toast shows them unchanged (F-11). */
describe('parishService (mock mode)', () => {
  it('answers a create with the backend "Saved Successfully." text', async () => {
    const result = await parishService.create(input)
    expect(result.statusCode).toBe(201)
    expect(result.statusMessage).toBe('Saved Successfully.')
    expect(result.data.name).toBe(input.name)
  })

  it('answers an update with "Updated Successfully." and a delete with "Deleted Successfully."', async () => {
    const created = await parishService.create(input)
    const updated = await parishService.update(created.data.id, { ...input, city: 'Riverton' })
    expect(updated.statusMessage).toBe('Updated Successfully.')
    const removed = await parishService.remove(created.data.id)
    expect(removed.statusMessage).toBe('Deleted Successfully.')
  })

  it('refuses an unknown parish with the backend "No Record Found." text', async () => {
    await expect(parishService.get('missing')).rejects.toSatisfy((error: unknown) => errorMessage(error) === 'No Record Found.')
  })

  it('answers a list as a page of the server-side contract (F-14)', async () => {
    const result = await parishService.list({ pageNumber: 1, pageSize: 5 })
    expect(result.data.items).toHaveLength(5)
    expect(result.data.totalCount).toBeGreaterThan(5)
    expect(result.data.pageSize).toBe(5)
  })

  it('serves the reference lists of the form through the service, not from the page', async () => {
    const result = await parishService.options()
    expect(result.data.dioceses.length).toBeGreaterThan(0)
    expect(result.data.languages).toContain('English')
  })
})

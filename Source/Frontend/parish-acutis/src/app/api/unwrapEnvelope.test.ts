import { describe, expect, it } from 'vitest'
import { ApiError } from '@app/config/httpClient'
import { errorMessage, unwrapEnvelope } from './unwrapEnvelope'

describe('unwrapEnvelope', () => {
  it('returns the data together with the API status and message', () => {
    expect(unwrapEnvelope({ statusCode: 201, statusMessage: 'Saved Successfully.', resultData: { id: 1 } })).toEqual({
      data: { id: 1 },
      statusCode: 201,
      statusMessage: 'Saved Successfully.',
    })
  })
  it('treats an empty body as a missing record', () => {
    expect(() => unwrapEnvelope(undefined)).toThrow(ApiError)
  })
})

describe('errorMessage', () => {
  it('joins the field errors of a 400', () => {
    const error = new ApiError(400, 'bad', { errors: [{ field: 'a', message: 'A is required' }, { field: 'b', message: 'B is too long' }] })
    expect(errorMessage(error)).toBe('A is required\nB is too long')
  })
  it('shows the status message the API sent, unchanged', () => {
    expect(errorMessage(new ApiError(404, 'transport text', { statusMessage: 'No Record Found.' }))).toBe('No Record Found.')
  })
  it('shows the transport error text when the API sent no message', () => {
    expect(errorMessage(new ApiError(0, 'Could not reach the server. Check the connection and try again.'))).toBe('Could not reach the server. Check the connection and try again.')
  })
  it('does not invent a sentence for an unknown error', () => {
    expect(errorMessage('boom')).toBe('An Unknown Error Occurred.')
  })
})

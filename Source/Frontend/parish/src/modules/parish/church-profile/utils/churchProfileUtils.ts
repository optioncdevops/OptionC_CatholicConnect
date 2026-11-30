import { ApiError } from '@app/config/httpClient'
import { joinFilled } from '@app/utilities/valueConvert'
import type { DioceseProfile } from '../types/ChurchProfile.types'

/** The address of the diocese on one line (the filled parts of the two lines, the city, the state, the zip code and the country), or `-`. */
export const dioceseAddressLine = (diocese: DioceseProfile): string =>
  joinFilled([diocese.addressLine1, diocese.addressLine2, diocese.city, diocese.stateName, diocese.zipCode, diocese.countryName])

/** True when a failed read is the API's "not found" answer (the parish has no vicariate): the page shows it as an empty state, not as a failure. */
export const isNotFound = (error: unknown): boolean => error instanceof ApiError && error.status === 404

/**
 * Gateway route prefixes of the backend services (`Source/Backend`, YARP). `apiPath('parish', 'Parish', 'GetAll')`
 * gives `/parish/api/v1/Parish/GetAll`. Services never write a URL inline.
 */
export const API_PREFIX = {
  parishAcutis: 'parish-acutis',
  eventAcutis: 'event-acutis',
  diocese: 'diocese',
  parish: 'parish',
  event: 'event',
  donor: 'donor',
} as const

export type ApiService = keyof typeof API_PREFIX

export const apiPath = (service: ApiService, controller: string, action?: string): string =>
  `/${API_PREFIX[service]}/api/v1/${controller}${action ? `/${action}` : ''}`

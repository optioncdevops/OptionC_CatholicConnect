/**
 * Gateway route prefix of the backend service this app talks to (`Source/Backend`, YARP). This app is the frontend of the
 * Event Acutis API only, so it knows no other service. `apiPath('eventAcutis', '{Controller}', '{Action}')` gives
 * `/event-acutis/api/v1/{Controller}/{Action}`. Services never write a URL inline.
 */
export const API_PREFIX = {
  eventAcutis: 'event-acutis',
} as const

export type ApiService = keyof typeof API_PREFIX

export const apiPath = (service: ApiService, controller: string, action?: string): string =>
  `/${API_PREFIX[service]}/api/v1/${controller}${action ? `/${action}` : ''}`

/**
 * Gateway route prefix of the backend service this app talks to (`Source/Backend`, YARP). This app is the frontend of the
 * Seminary API only, so it knows no other service. `apiPath('seminary', '{Controller}', '{Action}')` gives
 * `/seminary/api/v1/{Controller}/{Action}`. Services never write a URL inline. While the Seminary API is not built, the services answer from
 * the prototype layer (`src/prototype`) instead.
 */
export const API_PREFIX = {
  seminary: 'seminary',
} as const

export type ApiService = keyof typeof API_PREFIX

export const apiPath = (service: ApiService, controller: string, action?: string): string =>
  `/${API_PREFIX[service]}/api/v1/${controller}${action ? `/${action}` : ''}`

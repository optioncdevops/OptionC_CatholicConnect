/**
 * Gateway route prefix of the backend service this app talks to (`Source/Backend`, YARP). This app is the frontend of the
 * Congregation API only (the Congregation portal, its own service since RC10; it replaced the portal controllers on the Diocese API of RC16),
 * so it knows no other service. `apiPath('congregation', '{Controller}', '{Action}')` gives `/congregation/api/v1/{Controller}/{Action}`.
 * Services never write a URL inline.
 */
export const API_PREFIX = {
  congregation: 'congregation',
} as const

export type ApiService = keyof typeof API_PREFIX

export const apiPath = (service: ApiService, controller: string, action?: string): string =>
  `/${API_PREFIX[service]}/api/v1/${controller}${action ? `/${action}` : ''}`

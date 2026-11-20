/**
 * Gateway route prefix of the backend service this app talks to (`Source/Backend`, YARP). The Congregation portal is a second app over the
 * Diocese API (decision RC16 of Doc/Migration/ReligiousCongregation/README.md): its controllers are the portal controllers of section 10.2
 * (`CongregationAuthentication`, `Portal*`), signed with the `Congregation` JWT scheme. `apiPath('diocese', '{Controller}', '{Action}')` gives
 * `/diocese/api/v1/{Controller}/{Action}`. Services never write a URL inline.
 */
export const API_PREFIX = {
  diocese: 'diocese',
} as const

export type ApiService = keyof typeof API_PREFIX

export const apiPath = (service: ApiService, controller: string, action?: string): string =>
  `/${API_PREFIX[service]}/api/v1/${controller}${action ? `/${action}` : ''}`

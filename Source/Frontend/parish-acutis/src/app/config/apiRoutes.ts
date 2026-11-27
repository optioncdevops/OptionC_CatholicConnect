/**
 * Gateway route prefixes of the backend services this app talks to (`Source/Backend`, YARP): the Parish Acutis API, and the Report API whose
 * DevExpress viewer endpoint prints the Parish Acutis reports. `apiPath('parishAcutis', '{Controller}', '{Action}')` gives
 * `/parish-acutis/api/v1/{Controller}/{Action}`; `apiServiceRoot('report')` gives `/report/`. Services never write a URL inline.
 */
export const API_PREFIX = {
  parishAcutis: 'parish-acutis',
  report: 'report',
} as const

export type ApiService = keyof typeof API_PREFIX

export const apiPath = (service: ApiService, controller: string, action?: string): string =>
  `/${API_PREFIX[service]}/api/v1/${controller}${action ? `/${action}` : ''}`

/** The root of a service behind the gateway (`/report/`), for a client that adds its own endpoint (the DevExpress report viewer adds `DXXRDV`). */
export const apiServiceRoot = (service: ApiService): string => `/${API_PREFIX[service]}/`

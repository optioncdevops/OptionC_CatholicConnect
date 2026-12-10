/**
 * Gateway route prefix of the backend services this app talks to (`Source/Backend`, YARP). This app is the frontend of the
 * Parish API; its second key `report` is only for the DevExpress viewer of the Baptism Certificate (the Report API, owner decision); its third key `aiAssistant` is only for the status call of the AI Assistant icon in the top bar.
 * `apiPath('parish', '{Controller}', '{Action}')` gives `/parish/api/v1/{Controller}/{Action}`; `apiServiceRoot('report')` gives `/report/`.
 * Services never write a URL inline.
 */
export const API_PREFIX = {
  parish: 'parish',
  report: 'report',
  aiAssistant: 'ai-assistant',
} as const

export type ApiService = keyof typeof API_PREFIX

export const apiPath = (service: ApiService, controller: string, action?: string): string =>
  `/${API_PREFIX[service]}/api/v1/${controller}${action ? `/${action}` : ''}`

/** The root of a service behind the gateway (`/report/`), for a client that adds its own endpoint (the DevExpress report viewer adds `DXXRDV`). */
export const apiServiceRoot = (service: ApiService): string => `/${API_PREFIX[service]}/`

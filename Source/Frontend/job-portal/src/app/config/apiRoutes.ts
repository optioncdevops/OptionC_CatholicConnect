/**
 * Gateway route prefix of the backend services this app talks to (`Source/Backend`, YARP). This app is the frontend of the
 * Job Portal API (`/job-portal`, port 5090). `apiPath('jobPortal', '{Controller}', '{Action}')` gives `/job-portal/api/v1/{Controller}/{Action}`.
 * Services never write a URL inline.
 */
export const API_PREFIX = {
  jobPortal: 'job-portal',
} as const

export type ApiService = keyof typeof API_PREFIX

export const apiPath = (service: ApiService, controller: string, action?: string): string =>
  `/${API_PREFIX[service]}/api/v1/${controller}${action ? `/${action}` : ''}`

/** The root of a service behind the gateway (`/job-portal/`), for a client that adds its own endpoint. */
export const apiServiceRoot = (service: ApiService): string => `/${API_PREFIX[service]}/`

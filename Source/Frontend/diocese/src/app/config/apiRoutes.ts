/**
 * Gateway route prefix of the backend services this app talks to (`Source/Backend`, YARP). This app is the frontend of the
 * Diocese API; its second key `aiAssistant` is only for the status call of the AI Assistant icon in the top bar.
 * `apiPath('diocese', '{Controller}', '{Action}')` gives `/diocese/api/v1/{Controller}/{Action}`. Services never write a URL inline.
 */
export const API_PREFIX = {
  diocese: 'diocese',
  aiAssistant: 'ai-assistant',
} as const

export type ApiService = keyof typeof API_PREFIX

export const apiPath = (service: ApiService, controller: string, action?: string): string =>
  `/${API_PREFIX[service]}/api/v1/${controller}${action ? `/${action}` : ''}`

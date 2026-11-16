import { z } from 'zod'

/**
 * Typed, validated runtime environment. The only place that reads `import.meta.env`.
 * The environment is the Vite mode (`vite --mode pilot`, `.env.pilot`). Env values are public (compiled into the bundle): no secrets.
 * `VITE_DATA_SOURCE` defaults to `api` (the backend through the gateway); set it to `mock` only for the prototype sign-in of `src/mocks`.
 */
export const APP_ENVIRONMENTS = ['Development', 'Staging', 'Pilot', 'Live'] as const
export type AppEnvironment = (typeof APP_ENVIRONMENTS)[number]

const schema = z.object({
  VITE_DATA_SOURCE: z.enum(['mock', 'api']).default('api'),
  VITE_API_BASE_URL: z.string().trim().min(1).default('http://localhost:5080'),
})

const parsed = schema.safeParse(import.meta.env)
if (!parsed.success) throw new Error(`Invalid environment configuration: ${z.prettifyError(parsed.error)}`)

const environment = APP_ENVIRONMENTS.find((name) => name.toLowerCase() === import.meta.env.MODE.toLowerCase()) ?? 'Development'

export const env = Object.freeze({
  environment,
  apiBaseUrl: parsed.data.VITE_API_BASE_URL,
  useMockApi: parsed.data.VITE_DATA_SOURCE === 'mock',
  isDev: import.meta.env.DEV,
})

import { toLoginResult, type LoginResult } from '@app/services/authService'
import type { SessionAnswer } from '../types/Dashboard.types'

/** The routes the dashboard links to. */
export const DASHBOARD_PATHS = Object.freeze({ changePassword: '/change-password' } as const)

/** The refreshed session to keep: the current token with the user, roles and menu the API read fresh (shared mapping). */
export const toRefreshedSession = (token: string, answer: SessionAnswer): LoginResult => toLoginResult({ ...answer, token, expiresAt: '' })

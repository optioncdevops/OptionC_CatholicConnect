import type { SignInAnswer } from '@app/types/session'

/** The answer of `Authentication/GetSession`: the signed-in user, the roles and the menu of the current role, read fresh by the API (no new token). */
export type SessionAnswer = Omit<SignInAnswer, 'token' | 'expiresAt'>

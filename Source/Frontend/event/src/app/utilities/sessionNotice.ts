const KEY = 'cc-session-notice'

/** Remember the API's message for the sign-in page after the session was ended by a 401 (storage may be blocked, so a failure is ignored). */
export const setSessionNotice = (message: string) => {
  try {
    sessionStorage.setItem(KEY, message)
  } catch {
    /* storage may be blocked */
  }
}

/** Forget a remembered message that nobody read (a new sign-in or a sign-out ends the story it belonged to). */
export const clearSessionNotice = () => {
  try {
    sessionStorage.removeItem(KEY)
  } catch {
    /* storage may be blocked */
  }
}

/** The remembered message, once: it is removed as it is read. */
export const takeSessionNotice = (): string | undefined => {
  try {
    const message = sessionStorage.getItem(KEY) ?? undefined
    sessionStorage.removeItem(KEY)
    return message
  } catch {
    return undefined
  }
}

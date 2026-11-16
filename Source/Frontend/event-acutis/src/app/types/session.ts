/** The signed-in participant as the portal shows it. The id comes from the participant token the Event API issued; the browser never decides it. */
export interface SessionUser {
  id: string
  name: string
  email: string
  /** True when the participant verified the e-mail address with a code. */
  emailVerified: boolean
}

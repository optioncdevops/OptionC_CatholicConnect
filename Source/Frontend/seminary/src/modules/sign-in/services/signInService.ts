import { authApi } from '@prototype'

/** Sign-in of the Seminary Portal. Until the Seminary API issues tokens, the prototype layer answers (any password signs a known e-mail in). */
export const signInService = {
  signIn: (email: string, password: string) => authApi.signIn(email, password),
  mySeminaries: () => authApi.mySeminaries(),
  chooseSeminary: (seminaryId: number) => authApi.chooseSeminary(seminaryId),
  forgotPassword: () => authApi.forgotPassword(),
  prototypeAccounts: () => authApi.prototypeAccounts(),
}

import { profileApi, type MyProfileInput } from '@prototype'

/** The signed-in person's own details and password. Answers from the prototype layer until the Seminary API exists. */
export const myProfileService = {
  get: () => profileApi.get(),
  save: (input: MyProfileInput) => profileApi.save(input),
  changePassword: (currentPassword: string) => profileApi.changePassword(currentPassword),
}

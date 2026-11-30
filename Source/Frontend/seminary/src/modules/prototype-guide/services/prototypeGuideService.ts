import { authApi } from '@prototype'

/** The Prototype Guide: views the portal as the person of a step (prototype only). */
export const prototypeGuideService = {
  viewAs: (accountKey: string) => authApi.viewAs(accountKey),
}

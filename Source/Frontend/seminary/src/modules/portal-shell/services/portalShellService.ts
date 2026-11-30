import { authApi, notificationApi } from '@prototype'

/**
 * The frame of the portal: the person's seminaries, the notifications of the bell, and the prototype's "View As" switch. Until the Seminary API exists the
 * calls answer from the prototype layer; each returns an `ApiResult` (data and the API's message), as a real service does (rule F-2).
 */
export const portalShellService = {
  mySeminaries: () => authApi.mySeminaries(),
  chooseSeminary: (seminaryId: number) => authApi.chooseSeminary(seminaryId),
  prototypeAccounts: () => authApi.prototypeAccounts(),
  viewAs: (key: string) => authApi.viewAs(key),
  notifications: () => notificationApi.list(),
  markRead: (id: number) => notificationApi.markRead(id),
  markAllRead: () => notificationApi.markAllRead(),
}

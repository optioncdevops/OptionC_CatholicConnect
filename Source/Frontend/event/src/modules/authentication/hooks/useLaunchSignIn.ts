import { useMutation } from '@tanstack/react-query'
import { useSession } from '@app/stores/sessionStore'
import { saveCfrSession } from '@app/utilities/cfrSession'
import { launchService } from '../services/launchService'
import type { LaunchCredential } from '../types/Launch.types'

/**
 * Signs in with the one-time code of a CFR launch and keeps the session and the widget values (the switch-app icon shows from them).
 * When the API sends the address of the other app (the person signed in to that one last), the browser goes there and nothing is kept here.
 */
export function useLaunchSignIn() {
  const login = useSession((state) => state.login)
  return useMutation({
    mutationFn: (credential: LaunchCredential) => launchService.signIn(credential),
    onSuccess: (result) => {
      const { login: session, cfr, redirectUrl } = result.data
      if (redirectUrl) {
        globalThis.location.replace(redirectUrl)
        return
      }
      saveCfrSession(cfr)
      login(session.token, session.user, session.roles, session.menu)
    },
  })
}

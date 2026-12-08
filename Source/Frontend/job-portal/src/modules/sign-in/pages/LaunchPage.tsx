import { useEffect, useRef, useState } from 'react'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { AuthShell, Show, Stack } from '@app/components/layout'
import { Alert, Spinner, TextLink } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { saveCfrSession } from '@app/utilities/cfrSession'
import { useLaunchSignIn } from '../hooks/useSignIn'
import type { NoAccessState } from '../types/SignIn.types'
import { isNoAccess, launchInputFromSearch, SIGN_IN_PATHS } from '../utils/signInUtils'

const PAGE_TITLE = 'Sign In From CFR'

/**
 * Where CFR sends a person who opened Job Portal from the app hub (`/sso/authorization?code=...`). The API exchanges the one-time code with CFR, which proves
 * the e-mail, and signs in the first Job Portal account of that person. The session and the switch-app icon (the CFR values) are kept together; a person with
 * several accounts then chooses one, everybody else opens the dashboard. A person with no account in Catholic Connect (a 403) sees the No Access page. The
 * code works once: it is read once and the exchange runs once even when React runs the effect twice.
 */
export default function LaunchPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const login = useSession((state) => state.login)
  const launch = useLaunchSignIn()
  //#endregion

  //#region States
  const [input] = useState(() => launchInputFromSearch(location.search))
  const started = useRef(false)
  //#endregion

  //#region Effects
  const { mutate } = launch
  useEffect(() => {
    if (input === null || started.current) return
    started.current = true
    mutate(input, {
      onSuccess: ({ data }) => {
        saveCfrSession(data.cfr)
        login(data.session.token, data.session.user, [], data.session.menu)
        void navigate(data.requiresChoice ? SIGN_IN_PATHS.chooseAccount : SIGN_IN_PATHS.home, { replace: true })
      },
      onError: (error) => {
        if (!isNoAccess(error)) return
        const state: NoAccessState = { message: errorMessage(error) }
        void navigate(SIGN_IN_PATHS.noAccess, { replace: true, state })
      },
    })
  }, [input, mutate, login, navigate])
  //#endregion

  //#region Render
  if (input === null) return <Navigate to={SIGN_IN_PATHS.login} replace />

  return (
    <AuthShell title={PAGE_TITLE} subtitle="Opening Job Portal from CFR">
      <Stack gap={5}>
        <Show when={launch.isError && !isNoAccess(launch.error)} fallback={<Spinner label="Signing In" />}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(launch.error)}</Alert>
          <TextLink id="lnkBackToSignIn" to={SIGN_IN_PATHS.login}>Back To Sign In</TextLink>
        </Show>
      </Stack>
    </AuthShell>
  )
  //#endregion
}

import { useEffect, useRef, useState } from 'react'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { AuthShell, Show, Stack } from '@app/components/layout'
import { Alert, Spinner, TextLink } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { saveCfrSession } from '@app/utilities/cfrSession'
import { useCfrLaunch } from '../hooks/useCfrLaunch'
import { CFR_LAUNCH_PATHS, launchInputFromSearch } from '../utils/cfrLaunchUtils'

const PAGE_TITLE = 'Sign In From CFR'

/**
 * Where CFR sends a person who opened the app from the app hub (`/sso/authorization?code=...`). The API exchanges the one-time code with CFR, which proves the
 * e-mail, and signs in the matching account. The session and the switch-app icon (the CFR values) are kept together, then the dashboard opens. When the person
 * belongs in the other app, the browser goes to that address instead. The code works once: it is read once, kept in memory only, and the exchange runs once
 * even when React runs the effect twice.
 */
export default function CfrLaunchPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const login = useSession((state) => state.login)
  const launch = useCfrLaunch()
  //#endregion

  //#region States
  const [input] = useState(() => launchInputFromSearch(location.search))
  const [unresolved, setUnresolved] = useState<string>()
  const started = useRef(false)
  //#endregion

  //#region Effects
  const { mutate } = launch
  useEffect(() => {
    if (input === null || started.current) return
    started.current = true
    // The one-time code is removed from the address bar at once (replace navigation), as the auto-login page does.
    void navigate(CFR_LAUNCH_PATHS.launch, { replace: true })
    mutate(input, {
      onSuccess: ({ data, statusMessage }) => {
        if (data.redirectUrl) {
          globalThis.location.replace(data.redirectUrl)
          return
        }
        if (data.session === null) {
          setUnresolved(statusMessage)
          return
        }
        saveCfrSession(data.cfr)
        login(data.session.token, data.session.user, data.session.roles, data.session.menu)
        void navigate(CFR_LAUNCH_PATHS.dashboard, { replace: true })
      },
    })
  }, [input, mutate, login, navigate])
  //#endregion

  //#region Render
  if (input === null) return <Navigate to={CFR_LAUNCH_PATHS.login} replace />

  return (
    <AuthShell title={PAGE_TITLE} subtitle="Opening Your Account From CFR">
      <Stack gap={5}>
        <Show when={launch.isError || unresolved !== undefined} fallback={<Spinner label="Signing In" />}>
          <Alert tone="danger" title={PAGE_TITLE}>{launch.isError ? errorMessage(launch.error) : unresolved}</Alert>
          <TextLink id="lnkBackToSignIn" to={CFR_LAUNCH_PATHS.login}>Back To Sign In</TextLink>
        </Show>
      </Stack>
    </AuthShell>
  )
  //#endregion
}

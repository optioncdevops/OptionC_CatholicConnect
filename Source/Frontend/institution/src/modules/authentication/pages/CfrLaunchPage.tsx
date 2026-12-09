import { useEffect, useRef, useState } from 'react'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { AuthShell, Show, Stack } from '@app/components/layout'
import { Alert, Spinner, TextLink } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { saveCfrSession } from '@app/utilities/cfrSession'
import { useCfrLaunch } from '../hooks/useAuthentication'
import type { ChooseInstitutionState } from '../types/Authentication.types'
import { AUTHENTICATION_PATHS, launchInputFromSearch } from '../utils/authenticationUtils'

const PAGE_TITLE = 'Sign In From CFR'

/**
 * Where CFR sends a person who opened the Institution portal from the app hub (`/sso/authorization?code=...&entityType=institution&entityId=...`). The API
 * exchanges the one-time code with CFR, which proves the e-mail, and opens the institution of the launch; without an institution id an account of several
 * institutions gets Choose Your Institution (IN19). The session and the switch-app values are kept together, then the dashboard opens. The code works once: it
 * is read once, kept in memory only, removed from the address bar, and the exchange runs once even when React runs the effect twice.
 */
export default function CfrLaunchPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const login = useSession((state) => state.login)
  const logout = useSession((state) => state.logout)
  const launch = useCfrLaunch()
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
    void navigate(AUTHENTICATION_PATHS.launch, { replace: true })
    mutate(input, {
      onSuccess: ({ data }) => {
        if (data.session) {
          saveCfrSession(data.cfr)
          login(data.session.token, data.session.user, data.session.roles, data.session.menu)
          void navigate(AUTHENTICATION_PATHS.dashboard, { replace: true })
        } else if (data.choice) {
          // A stored session of an earlier sign-in would replace the choice token on the next call: it is cleared first; the widget values travel with the choice.
          logout()
          const state: ChooseInstitutionState = { choice: data.choice, cfr: data.cfr }
          void navigate(AUTHENTICATION_PATHS.chooseInstitution, { replace: true, state })
        }
      },
    })
  }, [input, mutate, login, logout, navigate])
  //#endregion

  //#region Render
  if (input === null) return <Navigate to={AUTHENTICATION_PATHS.login} replace />

  return (
    <AuthShell title={PAGE_TITLE} subtitle="Opening Your Institution From CFR">
      <Stack gap={5}>
        <Show when={launch.isError} fallback={<Spinner label="Signing In" />}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(launch.error)}</Alert>
          <TextLink id="lnkBackToSignIn" to={AUTHENTICATION_PATHS.login}>Back To Sign In</TextLink>
        </Show>
      </Stack>
    </AuthShell>
  )
  //#endregion
}

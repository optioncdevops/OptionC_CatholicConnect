import { useEffect, useRef, useState } from 'react'
import { Navigate, useNavigate, useSearchParams } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { AuthShell, Show, Stack } from '@app/components/layout'
import { Alert, Spinner, TextLink } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { saveCfrSession, type CfrSession } from '@app/utilities/cfrSession'
import { useLaunchSignIn } from '../hooks/useSignIn'
import type { DonorOrganization, SignInOutcome } from '../types/SignIn.types'
import { SIGN_IN_PATHS } from '../utils/signInUtils'
import { OrganizationChooser } from './partials/OrganizationChooser'

const PAGE_TITLE = 'Sign In From CFR'

/** The organisation choice still to make after the launch: the token the launch issued, the organisations to choose from and the widget values to keep. */
interface PendingChoice {
  token: string
  organizations: DonorOrganization[]
  cfr: CfrSession
}

/**
 * Where CFR sends a person who opened the Donor app from the app hub (`/sso/authorization?code=...`). The API exchanges the one-time code with CFR,
 * which proves the e-mail, and signs in the matching account; an Admin of several organisations then chooses one, as at a password sign-in. The
 * session and the switch-app icon (the CFR values) are kept only once the session is complete.
 */
export default function LaunchPage() {
  //#region Hooks
  const navigate = useNavigate()
  const [params] = useSearchParams()
  const login = useSession((state) => state.login)
  const launch = useLaunchSignIn()
  //#endregion

  //#region States
  const code = params.get('code') ?? ''
  const transfer = params.get('transfer') ?? ''
  /** The code and the hand-over token work once: a second call (React strict mode runs effects twice in development) would be refused. */
  const started = useRef(false)
  const [pending, setPending] = useState<PendingChoice | null>(null)
  //#endregion

  //#region Functions
  /** Keeps the session and the widget values, then opens the dashboard. */
  const complete = (outcome: SignInOutcome, cfr: CfrSession) => {
    const { token, user, roles, menu } = outcome.session
    saveCfrSession(cfr)
    login(token, user, roles, menu)
    void navigate(SIGN_IN_PATHS.home, { replace: true })
  }
  //#endregion

  //#region Effects
  const { mutate } = launch
  useEffect(() => {
    if ((!code && !transfer) || started.current) return
    started.current = true
    mutate(code ? { code } : { transfer }, {
      onSuccess: ({ data }) => {
        if (data.redirectUrl) {
          globalThis.location.replace(data.redirectUrl)
          return
        }
        if (data.outcome.requiresOrganization) {
          setPending({ token: data.outcome.session.token, organizations: data.outcome.organizations, cfr: data.cfr })
          return
        }
        const { token, user, roles, menu } = data.outcome.session
        saveCfrSession(data.cfr)
        login(token, user, roles, menu)
        void navigate(SIGN_IN_PATHS.home, { replace: true })
      },
    })
  }, [code, transfer, mutate, login, navigate])
  //#endregion

  //#region Render
  if (!code && !transfer) return <Navigate to="/login" replace />

  if (pending) {
    return <OrganizationChooser token={pending.token} organizations={pending.organizations} onChosen={(outcome) => { complete(outcome, pending.cfr) }} onCancel={() => { void navigate('/login', { replace: true }) }} />
  }

  return (
    <AuthShell title={PAGE_TITLE} subtitle="Opening Your Account From CFR">
      <Stack gap={5}>
        <Show when={launch.isError} fallback={<Spinner label="Signing In" />}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(launch.error)}</Alert>
          <TextLink id="lnkBackToSignIn" to="/login">Back To Sign In</TextLink>
        </Show>
      </Stack>
    </AuthShell>
  )
  //#endregion
}

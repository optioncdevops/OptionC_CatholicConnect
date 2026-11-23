import { useEffect, useRef } from 'react'
import { Navigate, useNavigate, useSearchParams } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { AuthShell, Show, Stack } from '@app/components/layout'
import { Alert, Spinner, TextLink } from '@app/components/ui'
import { useLaunchSignIn } from '../hooks/useLaunchSignIn'

const PAGE_TITLE = 'Sign In From CFR'

export default function LaunchPage() {
  //#region Hooks
  const navigate = useNavigate()
  const [params] = useSearchParams()
  const launch = useLaunchSignIn()
  //#endregion

  //#region States
  const code = params.get('code') ?? ''
  const transfer = params.get('transfer') ?? ''
  /** The code and the hand-over token work once: a second call (React strict mode runs effects twice in development) would be refused. */
  const started = useRef(false)
  //#endregion

  //#region Effects
  const { mutate } = launch
  useEffect(() => {
    if ((!code && !transfer) || started.current) return
    started.current = true
    mutate(code ? { code } : { transfer }, { onSuccess: (result) => { if (!result.data.redirectUrl) void navigate('/', { replace: true }) } })
  }, [code, transfer, mutate, navigate])
  //#endregion

  //#region Render
  if (!code && !transfer) return <Navigate to="/login" replace />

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

import { useEffect, useRef, useState } from 'react'
import { useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { AuthShell, Show, Stack } from '@app/components/layout'
import { Alert, PageSpinner, TextLink } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { useConsumeLoginTransfer } from '../hooks/useAutoLogin'
import { AUTO_LOGIN_PATHS, transferIdFromSearch } from '../utils/autoLoginUtils'

const PAGE_TITLE = 'Signing In'

/**
 * The landing page of "sign in as" (`/auto-login?transferId=...`): it exchanges the single-use transfer id for a session, stores it like the sign-in
 * page does and opens the dashboard. The transfer id is read once, kept in memory only and removed from the address bar (replace navigation) so it
 * does not stay in the history; the exchange runs once even when React runs the effect twice (the transfer can be used only once).
 */
export default function AutoLoginPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const login = useSession((state) => state.login)
  const consume = useConsumeLoginTransfer()
  //#endregion

  //#region States
  const [transferId] = useState(() => transferIdFromSearch(location.search))
  const started = useRef(false)
  //#endregion

  //#region Effects
  useEffect(() => {
    if (started.current) return
    started.current = true
    void navigate(AUTO_LOGIN_PATHS.autoLogin, { replace: true })
    if (transferId === '') return
    consume.mutate({ transferId }, {
      onSuccess: (result) => {
        login(result.data.token, result.data.user, result.data.roles, result.data.menu)
        void navigate(AUTO_LOGIN_PATHS.dashboard, { replace: true })
      },
    })
  }, [transferId, consume, login, navigate])
  //#endregion

  //#region Render
  const failed = transferId === '' || consume.isError
  if (!failed) return <PageSpinner />
  return (
    <AuthShell title={PAGE_TITLE} subtitle="The sign-in could not be completed">
      <Stack gap={5}>
        <Show when={transferId === ''}>
          <Alert tone="warning" title={PAGE_TITLE}>This sign-in link is not complete. Go back to the Acutis portal and use Sign In again.</Alert>
        </Show>
        <Show when={consume.isError}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(consume.error)}</Alert>
        </Show>
        <TextLink id="lnkBackToSignIn" to={AUTO_LOGIN_PATHS.login}>Go To Sign In</TextLink>
      </Stack>
    </AuthShell>
  )
  //#endregion
}

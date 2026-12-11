import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation } from 'react-router-dom'
import { env } from '@app/config/env'
import { AuthShell, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, TextLink } from '@app/components/ui'
import type { NoAccessState } from '../types/SignIn.types'
import { SIGN_IN_PATHS } from '../utils/signInUtils'

const PAGE_TITLE = 'No Access'

/**
 * Shown after a CFR launch the API refused with a 403: the person signed in to CFR but has no account in Catholic Connect. The API's message is shown
 * unchanged (rule F-11); the launch page hands it over in the route state. Without it (the address typed by hand) the sign-in page opens.
 */
export default function NoAccessPage() {
  //#region Hooks
  const location = useLocation()
  //#endregion

  //#region Functions
  const message = (location.state as NoAccessState | null)?.message
  const cfrLoginUrl = env.cfrLoginUrl
  //#endregion

  //#region Render
  if (!message) return <Navigate to={SIGN_IN_PATHS.login} replace />

  return (
    <AuthShell title={PAGE_TITLE} subtitle="Job Portal">
      <Stack gap={5}>
        <Alert tone="warning" title={PAGE_TITLE}>{message}</Alert>
        <Show when={cfrLoginUrl} fallback={<TextLink id="lnkBackToSignIn" to={SIGN_IN_PATHS.login}>Back To Sign In</TextLink>}>
          <Button id="btnBackToCfr" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { if (cfrLoginUrl) globalThis.location.replace(cfrLoginUrl) }}>Back To CFR</Button>
        </Show>
      </Stack>
    </AuthShell>
  )
  //#endregion
}

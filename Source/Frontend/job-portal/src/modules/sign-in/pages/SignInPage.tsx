import { useState } from 'react'
import { LogIn } from '@app/components/icons/fontAwesome'
import { env } from '@app/config/env'
import { AuthShell, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon } from '@app/components/ui'
import { takeSessionNotice } from '@app/utilities/sessionNotice'

const PAGE_TITLE = 'Sign In'

/**
 * The sign-in page of the Job Portal app. Job Portal has no password of its own: a person opens it from the CFR app hub (`/sso/authorization`). `RequireAuth`
 * sends a visitor without a session here; when the session ended (a 401), the API's message is shown once as "Session Expired".
 */
export default function SignInPage() {
  //#region States
  const [notice] = useState(takeSessionNotice)
  const cfrLoginUrl = env.cfrLoginUrl
  //#endregion

  //#region Render
  return (
    <AuthShell title={PAGE_TITLE} subtitle="Job Portal">
      <Stack gap={5}>
        <Show when={notice}>
          <Alert tone="warning" title="Session Expired">{notice}</Alert>
        </Show>
        <Text tone="muted">Open Job Portal from the CFR app hub to sign in.</Text>
        <Show when={cfrLoginUrl}>
          <Button id="btnGoToCfr" startIcon={<Icon as={LogIn} />} size="lg" fullWidth onClick={() => { if (cfrLoginUrl) globalThis.location.replace(cfrLoginUrl) }}>Go To CFR</Button>
        </Show>
      </Stack>
    </AuthShell>
  )
  //#endregion
}

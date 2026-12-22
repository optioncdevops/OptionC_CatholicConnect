import { useEffect } from 'react'
import { LogIn } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { env } from '@app/config/env'
import { AuthShell, Show, Stack, Text } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { takeSessionNotice } from '@app/utilities/sessionNotice'

const PAGE_TITLE = 'Welcome Back'

/**
 * The sign-in page of the Job Portal app (JP11): the Job Portal is opened from the CFR app hub only, so this page sends the person to CFR. There is no
 * password sign-in. `RequireAuth` sends a visitor without a session here; when the session ended (a 401), the API's message is shown once as "Session Expired".
 */
export default function SignInPage() {
  //#region States
  useEffect(() => { const notice = takeSessionNotice(); if (notice) notify.warning('Session Expired', notice) }, [])
  const cfrLoginUrl = env.cfrLoginUrl
  //#endregion

  //#region Handlers
  const handleGoToCfr = () => {
    if (cfrLoginUrl) globalThis.location.replace(cfrLoginUrl)
  }
  //#endregion

  //#region Render
  return (
    <AuthShell title={PAGE_TITLE} subtitle="Sign in to the Job Portal of Catholic Manager">
      <Stack gap={5}>
        <Text tone="muted">Open Job Portal from the CFR app hub to sign in.</Text>
        <Show when={cfrLoginUrl}>
          <Button id="btnGoToCfr" startIcon={<Icon as={LogIn} />} size="lg" fullWidth autoFocus onClick={handleGoToCfr}>Go To CFR</Button>
        </Show>
      </Stack>
    </AuthShell>
  )
  //#endregion
}

import { AuthShell, Show, Stack, Text } from '@app/components/layout'
import { TextLink } from '@app/components/ui'
import { env } from '@app/config/env'

/** Forgot Password: passwords are kept and changed in CFR (owner decision 2026-12-16), so the page names CFR and links to its sign-in page when the build knows it. */
export default function ForgotPasswordPage() {
  //#region Render
  return (
    <AuthShell title="Forgot Password" subtitle="Change your password in CFR">
      <Stack gap={5}>
        <Text tone="muted" size="md">Your password is changed in CFR, not here. Change it on the CFR sign-in page, then open the Parish portal from CFR.</Text>
        <Show when={env.cfrLoginUrl}>
          <TextLink id="lnkOpenCfr" href={env.cfrLoginUrl ?? ''}>Open CFR</TextLink>
        </Show>
        <TextLink id="lnkBackToSignIn" to="/login">Back To Sign In</TextLink>
      </Stack>
    </AuthShell>
  )
  //#endregion
}

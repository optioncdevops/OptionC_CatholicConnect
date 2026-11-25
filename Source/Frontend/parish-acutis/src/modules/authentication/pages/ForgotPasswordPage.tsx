import { Stack, Text } from '@app/components/layout'
import { InsetPanelAuthShell } from '@app/components/layout/InsetPanelAuthShell'
import { TextLink } from '@app/components/ui'

/** Placeholder until the API offers a password reset: it tells the user whom to ask. Replace with the reset form when the endpoint exists. */
export default function ForgotPasswordPage() {
  return (
    <InsetPanelAuthShell title="Forgot Password" subtitle="Reset your password with help from your administrator">
      <Stack gap={5}>
        <Text tone="muted" size="md">Online password reset is not available yet. Ask your parish or diocese administrator to reset your password.</Text>
        <TextLink id="lnkBackToSignIn" to="/login">Back To Sign In</TextLink>
      </Stack>
    </InsetPanelAuthShell>
  )
}

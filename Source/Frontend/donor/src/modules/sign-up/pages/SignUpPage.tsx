import { useState } from 'react'
import { useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { AuthShell, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, LinkButton } from '@app/components/ui'
import { useSignUpOrganizations } from '../hooks/useSignUp'
import type { CheckedEmail } from '../types/SignUp.types'
import { SIGN_UP_PATHS, organizationNameOf } from '../utils/signUpUtils'
import { CheckEmailStep } from './partials/CheckEmailStep'
import { SignUpDetailsStep } from './partials/SignUpDetailsStep'

const PAGE_TITLE = 'Create An Account'

/**
 * Public sign-up of a Donor (legacy `validate-publicuser-email` and `donor-registration`): the organisation and the e-mail first, checked by the
 * API; then the name and a password for a new e-mail, or only the password of an existing account. The API decides the role (always Donor).
 */
export default function SignUpPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state: routeState } = useLocation()
  const organizations = useSignUpOrganizations()
  //#endregion

  //#region States
  const [checked, setChecked] = useState<CheckedEmail | null>(null)
  const [previous, setPrevious] = useState<CheckedEmail | null>(null)
  //#endregion

  //#region Functions
  const list = organizations.data ?? []
  //#endregion

  //#region Handlers
  const handleChecked = (value: CheckedEmail) => {
    setPrevious(value)
    setChecked(value)
  }

  const handleBack = () => { setChecked(null) }
  //#endregion

  //#region Render
  return (
    <AuthShell title={PAGE_TITLE} subtitle="Join your organization as a donor">
      <Stack gap={5}>
        <Show when={organizations.isError}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(organizations.error)}</Alert>
        </Show>
        {checked
          ? <SignUpDetailsStep pageTitle={PAGE_TITLE} checked={checked} organizationName={organizationNameOf(list, checked.organizationId)} onBack={handleBack} />
          : <CheckEmailStep pageTitle={PAGE_TITLE} organizations={list} loading={organizations.isLoading} previous={previous} onChecked={handleChecked} />}
        <Row gap={2} wrap>
          <Text tone="muted" size="sm">Already have an account?</Text>
          <LinkButton id="lnkSignIn" onClick={() => { void navigate(SIGN_UP_PATHS.login, { state: routeState }) }}>Sign In</LinkButton>
        </Row>
      </Stack>
    </AuthShell>
  )
  //#endregion
}

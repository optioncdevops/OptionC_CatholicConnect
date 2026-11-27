import { useEffect, useRef, useState } from 'react'
import { LogIn, UserPlus } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate, useParams } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { AuthShell, Fact, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { useAcceptShareLink, useShareLink } from '../hooks/useShare'
import { SHARE_PATHS, returnStateOf } from '../utils/shareUtils'
import { hasShareToken } from '../validators/Share.validator'

const PAGE_TITLE = 'Event Invitation'

/**
 * The share link landing (`/share/{token}`, public; legacy `Login/Index?Sharedthrough=...`). Before sign-in it shows only the event and
 * organisation names with Sign In and Sign Up; both keep this page as the way back, so after the sign-in the donor returns here. With a session it
 * accepts the link at once (the referral is recorded and the donor joins the event's organisation as an accepted, subscribed member) and opens the
 * event details. A link that is not valid shows the API's message.
 */
export default function ShareLandingPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { pathname } = useLocation()
  const { token } = useParams()
  const session = useSession((state) => state.token)
  const valid = hasShareToken(token)
  const link = useShareLink(token ?? '', valid && !session)
  const accept = useAcceptShareLink()
  //#endregion

  //#region States
  const [acceptError, setAcceptError] = useState<string>()
  const accepted = useRef(false)
  //#endregion

  //#region Effects
  useEffect(() => {
    if (!session || !valid || accepted.current) return
    accepted.current = true
    accept.mutate(token ?? '', {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        void navigate(SHARE_PATHS.eventDetails, { replace: true, state: { eventId: result.data.eventId } })
      },
      onError: (e) => { setAcceptError(errorMessage(e)) },
    })
  }, [session, valid, token, accept, navigate])
  //#endregion

  //#region Handlers
  const handleSignIn = () => { void navigate(SHARE_PATHS.signIn, { state: returnStateOf(pathname) }) }

  const handleSignUp = () => { void navigate(SHARE_PATHS.signUp, { state: returnStateOf(pathname) }) }
  //#endregion

  //#region Render
  if (!valid) return <Navigate to={SHARE_PATHS.signIn} replace />
  if (session && !acceptError) return <PageSpinner />
  if (link.isLoading) return <PageSpinner />

  return (
    <AuthShell title={PAGE_TITLE} subtitle="You are invited to an event">
      <Stack gap={5}>
        <Show when={acceptError}>
          <Alert tone="danger" title={PAGE_TITLE}>{acceptError}</Alert>
        </Show>
        <Show when={link.error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(link.error)}</Alert>
        </Show>
        <Show when={link.data}>
          <Stack gap={3}>
            <Fact id="txtShareEventName" label="Event" value={link.data?.eventName} />
            <Fact id="txtShareOrganizationName" label="Organization" value={link.data?.organizationName} />
          </Stack>
          <Row gap={3} wrap>
            <Button id="btnShareSignIn" variant="primary" startIcon={<Icon as={LogIn} />} onClick={handleSignIn}>Sign In</Button>
            <Button id="btnShareSignUp" variant="outline" startIcon={<Icon as={UserPlus} />} onClick={handleSignUp}>Sign Up</Button>
          </Row>
        </Show>
      </Stack>
    </AuthShell>
  )
  //#endregion
}

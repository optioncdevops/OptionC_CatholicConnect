import { useEffect, useRef, useState } from 'react'
import { LogIn, UserPlus } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate, useParams } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { AuthShell, Fact, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { useOpenSurveyLink, useSurveyLink } from '../hooks/useSurveys'
import { SURVEY_PATHS, SURVEY_ROLES, linkReturnStateOf } from '../utils/surveyUtils'
import { hasSurveyToken } from '../validators/Survey.validator'

const PAGE_TITLE = 'Survey'

/**
 * The survey link landing (`/survey/{token}`, public; the link of Send Survey, legacy `Login/Index?SurveyId=...`). Before sign-in it shows only
 * the survey title and the organisation name with Sign In and Sign Up; both keep this page as the way back, so after the sign-in the donor
 * returns here. With a Donor session it opens the link at once (the API checks that the caller is the recipient and marks the share read) and
 * goes to the answer page. A link that is not valid shows the API's message. The token is never shown or logged.
 */
export default function SurveyLinkPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { pathname } = useLocation()
  const { token } = useParams()
  const session = useSession((state) => state.token)
  const user = useSession((state) => state.user)
  const isDonor = Boolean(session) && user?.roleId === SURVEY_ROLES.donor
  const valid = hasSurveyToken(token)
  const link = useSurveyLink(token ?? '', valid && !isDonor)
  const open = useOpenSurveyLink()
  //#endregion

  //#region States
  const [openError, setOpenError] = useState<string>()
  const opened = useRef(false)
  //#endregion

  //#region Effects
  useEffect(() => {
    if (!isDonor || !valid || opened.current) return
    opened.current = true
    open.mutate(token ?? '', {
      onSuccess: (result) => {
        void navigate(SURVEY_PATHS.response, { replace: true, state: { surveyId: result.data.surveyId, eventId: result.data.eventId, readOnly: false } })
      },
      onError: (e) => { setOpenError(errorMessage(e)) },
    })
  }, [isDonor, valid, token, open, navigate])
  //#endregion

  //#region Handlers
  const handleSignIn = () => { void navigate(SURVEY_PATHS.signIn, { state: linkReturnStateOf(pathname) }) }

  const handleSignUp = () => { void navigate(SURVEY_PATHS.signUp, { state: linkReturnStateOf(pathname) }) }
  //#endregion

  //#region Render
  if (!valid) return <Navigate to={SURVEY_PATHS.signIn} replace />
  if (isDonor && !openError) return <PageSpinner />
  if (link.isLoading) return <PageSpinner />

  return (
    <AuthShell title={PAGE_TITLE} subtitle="You are invited to answer a survey">
      <Stack gap={5}>
        <Show when={openError}>
          <Alert tone="danger" title={PAGE_TITLE}>{openError}</Alert>
        </Show>
        <Show when={link.error}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(link.error)}</Alert>
        </Show>
        <Show when={link.data}>
          <Stack gap={3}>
            <Fact id="txtSurveyLinkTitle" label="Survey" value={link.data?.surveyTitle} />
            <Fact id="txtSurveyLinkOrganizationName" label="Organization" value={link.data?.organizationName} />
          </Stack>
          <Show when={!session}>
            <Row gap={3} wrap>
              <Button id="btnSurveyLinkSignIn" variant="primary" startIcon={<Icon as={LogIn} />} onClick={handleSignIn}>Sign In</Button>
              <Button id="btnSurveyLinkSignUp" variant="outline" startIcon={<Icon as={UserPlus} />} onClick={handleSignUp}>Sign Up</Button>
            </Row>
          </Show>
        </Show>
      </Stack>
    </AuthShell>
  )
  //#endregion
}

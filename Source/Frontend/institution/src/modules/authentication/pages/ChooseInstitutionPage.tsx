import { useState } from 'react'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { AuthShell, Show, Stack, Text } from '@app/components/layout'
import { Alert, TextLink } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { saveCfrSession } from '@app/utilities/cfrSession'
import { useSelectInstitution } from '../hooks/useAuthentication'
import type { InstitutionOption } from '../types/Authentication.types'
import { AUTHENTICATION_PATHS, chooseStateFromLocation } from '../utils/authenticationUtils'
import { InstitutionChoiceCard } from './partials/InstitutionChoiceCard'

const PAGE_TITLE = 'Choose Your Institution'

/**
 * Choose Your Institution (IN19): an account that works in more than one institution picks the one to open after the sign-in or the CFR launch. The choice
 * token and the list come from the sign-in answer (`location.state`, never the address); `Authentication/SelectInstitution` answers the session of the chosen
 * institution, which the shared session store keeps. Without that state (a bookmark, a new tab) the page goes back to Sign In.
 */
export default function ChooseInstitutionPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const login = useSession((s) => s.login)
  //#endregion

  //#region States
  const [chooseState] = useState(() => chooseStateFromLocation(location.state))
  const [openingId, setOpeningId] = useState<number>()
  const select = useSelectInstitution(chooseState?.choice.token ?? '')
  //#endregion

  //#region Handlers
  const handleOpen = (option: InstitutionOption) => {
    setOpeningId(option.institutionId)
    select.mutate({ institutionId: option.institutionId }, {
      onSuccess: ({ data }) => {
        if (chooseState?.cfr) saveCfrSession(chooseState.cfr)
        login(data.token, data.user, data.roles, data.menu)
        void navigate(chooseState?.from ?? AUTHENTICATION_PATHS.dashboard, { replace: true })
      },
      onError: () => { setOpeningId(undefined) },
    })
  }
  //#endregion

  //#region Render
  if (chooseState === null) return <Navigate to={AUTHENTICATION_PATHS.login} replace />

  return (
    <AuthShell title={PAGE_TITLE} subtitle="Your account opens more than one institution">
      <Stack gap={4}>
        <Show when={select.isError}>
          <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(select.error)}</Alert>
        </Show>
        <Text tone="muted" size="sm">Choose the institution to work in. To change it later, sign out and sign in again.</Text>
        {chooseState.choice.institutions.map((option) => (
          <InstitutionChoiceCard key={option.institutionId} option={option} opening={openingId === option.institutionId} disabled={openingId !== undefined && openingId !== option.institutionId} onOpen={handleOpen} />
        ))}
        <TextLink id="lnkBackToSignIn" to={AUTHENTICATION_PATHS.login}>Back To Sign In</TextLink>
      </Stack>
    </AuthShell>
  )
  //#endregion
}

import { useMemo, useState } from 'react'
import { ArrowLeft, UserPlus } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, PagePanel, Row, Show, Stack, Text } from '@app/components/layout'
import { RowList } from '@app/components/workspace'
import { Alert, Badge, Button, Icon, PageSpinner, SecondaryCard, TertiaryCard } from '@app/components/ui'
import { useTalentProfile } from '../hooks/useTalent'
import {
  TALENT_PATHS, idFromState, invitationItems, profileName, reachText, reachTone, toSnapshotView, toTalentSnapshot, updatedText, wantedFacts, wantedPlaceItems,
} from '../utils/talentUtils'
import { TALENT_HINTS } from '../validators/Talent.validator'
import { InviteToApplyModal } from './partials/InviteToApplyModal'
import { TalentProfileView } from './partials/TalentProfileView'

const PAGE_TITLE = 'Talent Profile'

/**
 * Talent Profile (`/talent-profile`, the person's id in `location.state`, posters only; PHASE.md JP7 T2, T3, D7-5): the live profile of one person in the
 * unit's reach (never the e-mail, résumés or birth date), what they want, the unit's invitations to them, and Invite To Apply. Every opening is recorded by
 * the API; a person out of reach (or too many openings) shows the API's message with Back To Talent Search.
 */
export default function TalentProfilePage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state } = useLocation()
  const id = idFromState(state)
  const profile = useTalentProfile(id)
  //#endregion

  //#region States
  const [inviteFor, setInviteFor] = useState<number | null>(null)
  //#endregion

  //#region Functions
  const detail = profile.data
  const snapshot = useMemo(() => (detail ? toTalentSnapshot(detail) : null), [detail])
  const view = useMemo(() => (snapshot ? toSnapshotView(snapshot) : null), [snapshot])
  const wants = useMemo(() => wantedFacts(detail?.preferences ?? null), [detail])
  const places = useMemo(() => wantedPlaceItems(detail?.preferences ?? null), [detail])
  const invitations = useMemo(() => invitationItems(detail?.invitations ?? []), [detail])
  const name = profileName(snapshot)
  //#endregion

  //#region Handlers
  const back = () => { void navigate(TALENT_PATHS.search) }
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to={TALENT_PATHS.search} replace />
  if (profile.isLoading) return <PageSpinner />
  const backButton = <Button id="btnBackToTalentSearch" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={back}>Back To Talent Search</Button>
  if (profile.error || !detail) {
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={backButton} />
        <Alert tone="warning" title={PAGE_TITLE}>{errorMessage(profile.error)}</Alert>
      </Stack>
    )
  }

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Row gap={2} wrap>
            <Button id="btnInviteToApply" variant="primary" startIcon={<Icon as={UserPlus} />} onClick={() => { setInviteFor(detail.id) }}>Invite To Apply</Button>
            {backButton}
          </Row>
        }
      />
      <Row gap={2} wrap>
        <Badge tone={reachTone(detail.reach)} dot>{reachText(detail.reach)}</Badge>
        <Text tone="muted">{updatedText(detail.profileUpdatedAt)}</Text>
      </Row>
      <PagePanel>
        {view ? <TalentProfileView view={view} /> : null}
        <SecondaryCard id="cardTalentWants" title="What They Want">
          <Stack gap={4}>
            <Grid cols={2}>
              {wants.map((fact) => <Fact key={fact.key} id={`txtTalentWants${fact.key}`} label={fact.label} value={fact.value} />)}
            </Grid>
            <TertiaryCard id="cardTalentWantedPlaces" title="Places They Would Work">
              {places.length > 0 ? <RowList id="rowTalentWantedPlaces" items={places} /> : <Text tone="muted">{TALENT_HINTS.noPlaces}</Text>}
            </TertiaryCard>
          </Stack>
        </SecondaryCard>
        <SecondaryCard id="cardTalentInvitations" title="Invitations From You">
          <Show when={invitations.length > 0} fallback={<Text tone="muted">{TALENT_HINTS.noInvitations}</Text>}>
            <RowList id="rowTalentInvitations" items={invitations} />
          </Show>
        </SecondaryCard>
      </PagePanel>
      <InviteToApplyModal seekerId={inviteFor} seekerName={name} pageTitle={PAGE_TITLE} onClose={() => { setInviteFor(null) }} />
    </Stack>
  )
  //#endregion
}

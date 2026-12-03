import { useState, type ReactNode } from 'react'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { ArrowLeft, Briefcase, Check, Church, ClipboardCheck, FileText, Flag, GraduationCap, Handshake, History, Lock, Repeat, UserRound } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Grid, IdentityCard, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Avatar, Badge, Button, ButtonNavbar, EmptyState, Icon, PageSpinner, PrimaryCard, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useSeminarianProfile, useSimulateLeaveApproved } from '../hooks/useSeminarians'
import type { ProfileTab } from '../types/Seminarians.types'
import { SEMINARIANS_PATHS, STATUS_TONE, tabsOf } from '../utils/seminariansUtils'
import { ChangeStatusModal } from './partials/ChangeStatusModal'
import { DocumentsTab } from './partials/DocumentsTab'
import { AcademicsTab, EvaluationsTab, FormationTab, HistoryTab, InternshipsTab, MilestonesTab, PersonalTab, SponsorTab } from './partials/ProfileTabs'

/** The icon at the end of each profile button. */
const PROFILE_TAB_ICONS: Record<string, ReactNode> = {
  personal: <Icon as={UserRound} />,
  sponsor: <Icon as={Handshake} />,
  formation: <Icon as={Church} />,
  evaluations: <Icon as={ClipboardCheck} />,
  academics: <Icon as={GraduationCap} />,
  internships: <Icon as={Briefcase} />,
  milestones: <Icon as={Flag} />,
  documents: <Icon as={FileText} />,
  history: <Icon as={History} />,
}

const PAGE_TITLE = 'Seminarian Profile'

/**
 * One seminarian: the header (sponsor, stage, year level, Formator, spiritual director, status) and the tabs Personal, Sponsor, Formation, Evaluations,
 * Academics, Internships, Milestones, Documents and History. A religious seminarian shows the congregation's path beside his priestly formation. Faculty
 * get a summary; a Formator opening a seminarian who is not his gets Access Denied. Change Status needs Formation Decisions.
 */
export default function SeminarianProfilePage() {
  //#region Hooks
  const navigate = useNavigate()
  const id = (useLocation().state as { id?: number } | null)?.id
  const { data: profile, isLoading, error } = useSeminarianProfile(id)
  const { mutate: approveLeave, isPending: approving } = useSimulateLeaveApproved()
  //#endregion

  //#region States
  const [tab, setTab] = useState<ProfileTab>('personal')
  const [changing, setChanging] = useState(false)
  //#endregion

  //#region Handlers
  const handleApproveLeave = () => {
    if (!profile) return
    approveLeave(profile.id, { onSuccess: (result) => { notify.result(PAGE_TITLE, result) }, onError: (e) => { notify.failure(PAGE_TITLE, e) } })
  }
  //#endregion

  //#region Render
  if (!id) return <Navigate to={SEMINARIANS_PATHS.list} replace />
  if (isLoading) return <PageSpinner />
  const crumbs = [{ label: 'Seminarians', to: SEMINARIANS_PATHS.list }, { label: PAGE_TITLE }]
  if (error || !profile) {
    return (
      <Stack gap={5}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} breadcrumbs={crumbs} />
        <PrimaryCard>
          <EmptyState
            icon={<Icon as={Lock} size="lg" />}
            title="Access Denied"
            description={error ? errorMessage(error) : 'No record found.'}
            action={<Button id="btnBackToSeminarians" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(SEMINARIANS_PATHS.list) }}>Back To Seminarians</Button>}
          />
        </PrimaryCard>
      </Stack>
    )
  }
  const tabs = tabsOf(profile)
  const shown = tabs.some((item) => item.key === tab) ? tab : 'personal'
  return (
    <Stack gap={5}>
      <PageHeader
        id="txtPageTitle"
        title={`${PAGE_TITLE} · ${profile.name}`}
        breadcrumbs={crumbs}
        actions={profile.canChangeStatus && profile.actions.length > 0 ? <Button id="btnChangeStatus" startIcon={<Icon as={Repeat} />} onClick={() => { setChanging(true) }}>Change Status</Button> : undefined}
      />
      <IdentityCard
        id="cardSeminarian"
        title={profile.name}
        subtitle={`${profile.sponsor.name} · ${profile.path}`}
        icon={<Avatar name={profile.name} size="md" />}
        facts={[
          { label: 'Stage', value: profile.stage }, { label: 'Year Level', value: profile.yearLevel }, { label: 'Formator', value: profile.formator },
          { label: 'Spiritual Director', value: profile.spiritualDirector },
        ]}
        aside={(
          <Stack gap={1}>
            <Badge tone={profile.sponsor.type === 'Religious' ? 'gold' : 'primary'}>{profile.sponsor.type}</Badge>
            <Badge tone={STATUS_TONE[profile.status]} dot>{profile.statusLabel}</Badge>
          </Stack>
        )}
      />
      <Show when={profile.scope === 'summary'}>
        <Alert tone="info" title="Faculty Summary">You see his personal summary, his current stage and his academics.</Alert>
      </Show>
      <Show when={profile.leave}>
        <Alert tone="warning" title={profile.leave?.awaitingSponsor ? 'Leave - Awaiting Sponsor' : 'On Leave Of Absence'}>
          <Stack gap={2}>
            <Text>From {formatDate(profile.leave?.start)}; expected return {formatDate(profile.leave?.expectedReturn)}. Time in stage is paused.</Text>
            <Show when={profile.leave?.awaitingSponsor && profile.canChangeStatus}>
              <Row><Button id="btnSimulateLeaveApproved" size="sm" variant="outline" startIcon={<Icon as={Check} />} loading={approving} onClick={handleApproveLeave}>Simulate: Sponsor Approved Leave</Button></Row>
            </Show>
          </Stack>
        </Alert>
      </Show>
      <Show when={profile.transition}>
        <Alert tone="info" title="Minor Seminary Transition">
          {profile.transition?.newPath === 'Not Continuing'
            ? `Not continuing (${profile.transition.recommendation}); record closed on ${formatDate(profile.transition.date)}.`
            : `From ${profile.transition?.from ?? ''} to ${profile.transition?.to ?? ''} on ${formatDate(profile.transition?.date)}; new path ${profile.transition?.newPath ?? ''}.`}
        </Alert>
      </Show>
      <Show when={profile.religiousPath}>
        <Grid cols={2}>
          <SecondaryCard id="cardReligiousPath" title={`Religious Formation (Managed By ${profile.sponsor.name})`} description="Novitiate details stay with the congregation." actions={<Badge>Read Only</Badge>}>
            <Row gap={2} wrap>
              {(profile.religiousPath ?? []).map((step) => (
                <Badge key={step} tone={(profile.religiousStage ?? '').startsWith(step) ? 'gold' : 'neutral'} dot={(profile.religiousStage ?? '').startsWith(step)}>{step}</Badge>
              ))}
            </Row>
            <Text size="xs" tone="muted">Now: {profile.religiousStage}</Text>
          </SecondaryCard>
          <SecondaryCard id="cardPriestlyPath" title="Priestly Formation (This Seminary)" actions={<Icon as={UserRound} />}>
            <Row gap={2} wrap>
              <Badge tone="primary" dot>{profile.stage}</Badge>
              <Text>{profile.yearLevel}</Text>
            </Row>
          </SecondaryCard>
        </Grid>
      </Show>
      <ButtonNavbar id="navSeminarianProfile" ariaLabel="Choose Section" value={shown} onChange={setTab} items={tabs.map((item) => ({ key: item.key, id: `tab${item.label}`, label: item.label, icon: PROFILE_TAB_ICONS[item.key] }))} />
      <Show when={shown === 'personal'}><PersonalTab profile={profile} /></Show>
      <Show when={shown === 'sponsor'}><SponsorTab profile={profile} /></Show>
      <Show when={shown === 'formation'}><FormationTab profile={profile} /></Show>
      <Show when={shown === 'evaluations'}><EvaluationsTab profile={profile} /></Show>
      <Show when={shown === 'academics'}><AcademicsTab profile={profile} /></Show>
      <Show when={shown === 'internships'}><InternshipsTab profile={profile} /></Show>
      <Show when={shown === 'milestones'}><MilestonesTab profile={profile} /></Show>
      <Show when={shown === 'documents'}><DocumentsTab profile={profile} /></Show>
      <Show when={shown === 'history'}><HistoryTab profile={profile} /></Show>
      <ChangeStatusModal profile={profile} open={changing} onClose={() => { setChanging(false) }} />
    </Stack>
  )
  //#endregion
}

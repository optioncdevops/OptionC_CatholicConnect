import { useState, type ReactNode } from 'react'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { ArrowLeft, Church, FileText, Handshake, History, Lock, Repeat, UserRound } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { IdentityCard, PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, Avatar, Badge, Button, ButtonNavbar, EmptyState, Icon, PageSpinner, PrimaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { useSeminarianProfile } from '../hooks/useSeminarians'
import type { MinorTransition, ProfileTab } from '../types/Seminarians.types'
import { SEMINARIANS_PATHS, USER_DETAILS_TITLE, allowedChanges, fullName, pathLabel, sponsorTypeLabel, sponsorTypeTone, statusLabel, statusTone, tabsOf } from '../utils/seminariansUtils'
import { ChangeStatusModal } from './partials/ChangeStatusModal'
import { DocumentsTab } from './partials/DocumentsTab'
import { FormationTab, HistoryTab, PersonalTab, SponsorTab } from './partials/ProfileTabs'

const PAGE_TITLE = 'Seminarian Profile'

const PROFILE_TAB_ICONS: Record<ProfileTab, ReactNode> = {
  personal: <Icon as={UserRound} />,
  sponsor: <Icon as={Handshake} />,
  formation: <Icon as={Church} />,
  documents: <Icon as={FileText} />,
  history: <Icon as={History} />,
}

/** The text of the Minor Seminary transition alert. */
const transitionText = (transition: MinorTransition): string => (transition.outcome === 2
  ? `Not continuing (${transition.notContinuedReason ?? ''}); record closed on ${formatDate(transition.transitionDate)}.`
  : `From ${transition.fromSeminary ?? ''} to ${transition.toSeminary ?? ''} on ${formatDate(transition.transitionDate)}; new path ${pathLabel(transition.newPath)}.`)

/**
 * One seminarian: the header (sponsor, stage, year level, Formator, spiritual director, status) and the tabs Personal, Sponsor, Formation, Documents and
 * History. Faculty get a summary; a Formator opening a seminarian who is not his gets Access Denied. Change Status needs Formation Decisions.
 */
export default function SeminarianProfilePage() {
  //#region Hooks
  const navigate = useNavigate()
  const id = (useLocation().state as { id?: number } | null)?.id
  const { data: detail, isLoading, error } = useSeminarianProfile(id)
  //#endregion

  //#region States
  const [tab, setTab] = useState<ProfileTab>('personal')
  const [changing, setChanging] = useState(false)
  //#endregion

  //#region Render
  if (!id) return <Navigate to={SEMINARIANS_PATHS.list} replace />
  if (isLoading) return <PageSpinner />
  const crumbs = [{ label: USER_DETAILS_TITLE, to: SEMINARIANS_PATHS.list }, { label: PAGE_TITLE }]
  if (error || !detail) {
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
  const { profile, transition } = detail
  const name = fullName(profile)
  const awaitingSponsor = profile.leaveSponsorApproval === 1
  const tabs = tabsOf(profile)
  const shown = tabs.some((item) => item.key === tab) ? tab : 'personal'
  return (
    <Stack gap={5}>
      <PageHeader
        id="txtPageTitle"
        title={`${PAGE_TITLE} · ${name}`}
        breadcrumbs={crumbs}
        actions={profile.canChangeStatus && allowedChanges(profile).length > 0 ? <Button id="btnChangeStatus" startIcon={<Icon as={Repeat} />} onClick={() => { setChanging(true) }}>Change Status</Button> : undefined}
      />
      <PagePanel>
        <IdentityCard
          id="cardSeminarian"
          title={name}
          subtitle={`${profile.seminarianNumber} · ${profile.sponsorName ?? ''} · ${pathLabel(profile.path)}`}
          icon={<Avatar name={name} size="md" />}
          facts={[
            { label: 'Stage', value: profile.stageName ?? '' }, { label: 'Year Level', value: profile.yearLevel ?? '' }, { label: 'Formator', value: profile.formatorName ?? '' },
            { label: 'Spiritual Director', value: profile.spiritualDirector ?? '' },
          ]}
          aside={(
            <Stack gap={1}>
              <Badge tone={sponsorTypeTone(profile.sponsorType)}>{sponsorTypeLabel(profile.sponsorType)}</Badge>
              <Badge tone={statusTone(profile.status)} dot>{statusLabel(profile.status, awaitingSponsor)}</Badge>
            </Stack>
          )}
        />
        <Show when={profile.access === 2}>
          <Alert tone="info" title="Faculty Summary">You see his personal summary and his current stage.</Alert>
        </Show>
        <Show when={profile.status === 2 && profile.leaveStart}>
          <Alert tone="warning" title={awaitingSponsor ? 'Leave - Awaiting Sponsor' : 'On Leave Of Absence'}>
            From {formatDate(profile.leaveStart)}; expected return {formatDate(profile.leaveExpectedReturn)}. Time in stage is paused.
          </Alert>
        </Show>
        <Show when={transition}>
          <Alert tone="info" title="Minor Seminary Transition">{transition ? transitionText(transition) : ''}</Alert>
        </Show>
        <ButtonNavbar id="navSeminarianProfile" ariaLabel="Choose Section" value={shown} onChange={setTab} items={tabs.map((item) => ({ key: item.key, id: `tab${item.label}`, label: item.label, icon: PROFILE_TAB_ICONS[item.key] }))} />
        <Show when={shown === 'personal'}><PersonalTab detail={detail} /></Show>
        <Show when={shown === 'sponsor'}><SponsorTab detail={detail} /></Show>
        <Show when={shown === 'formation'}><FormationTab detail={detail} /></Show>
        <Show when={shown === 'documents'}><DocumentsTab detail={detail} /></Show>
        <Show when={shown === 'history'}><HistoryTab detail={detail} /></Show>
      </PagePanel>
      <ChangeStatusModal profile={profile} open={changing} onClose={() => { setChanging(false) }} />
    </Stack>
  )
  //#endregion
}

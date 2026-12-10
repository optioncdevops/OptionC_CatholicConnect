import { useState } from 'react'
import { ArrowLeft, CalendarClock, FileText, Music, UsersRound } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, Button, ButtonNavbar, Icon, PageSpinner, type ButtonNavbarItem } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useWorshipDefaults, useWorshipService } from '../hooks/useWorshipPlanner'
import type { WorshipServiceRouteState, WorshipServiceTab } from '../types/WorshipPlanner.types'
import { worshipServiceStateFrom } from '../utils/worshipPlannerUtils'
import { RehearsalsCard } from './partials/RehearsalsCard'
import { ServiceItemsCard } from './partials/ServiceItemsCard'
import { WorshipServiceDetailsForm } from './partials/WorshipServiceDetailsForm'
import { WorshipTeamsTable } from './partials/WorshipTeamsTable'

const PAGE_TITLE = 'Worship Service Details'

const TAB_ITEMS: ButtonNavbarItem<WorshipServiceTab>[] = [
  { key: 'details', id: 'tabServiceDetails', label: 'Service Details', icon: <Icon as={FileText} /> },
  { key: 'teams', id: 'tabServiceTeams', label: 'Teams And Roles', icon: <Icon as={UsersRound} /> },
  { key: 'schedules', id: 'tabServiceSchedules', label: 'Schedules', icon: <Icon as={CalendarClock} /> },
  { key: 'rehearsals', id: 'tabServiceRehearsals', label: 'Rehearsals', icon: <Icon as={Music} /> },
]

/**
 * Add (`/add-worship-service`), edit (`/edit-worship-service`, `{ id, tab }`) and copy (`/clone-worship-service`, `{ sourceId }`) one worship service (legacy
 * `add-service` with the tab strip of `WorshipMenu`). A saved service shows its Teams And Roles, Schedules and Rehearsals tabs.
 */
export default function WorshipServiceFormPage() {
  const { pathname, state } = useLocation()
  const route = worshipServiceStateFrom(state)
  if (pathname === '/edit-worship-service' && route.id === undefined) return <Navigate to="/worship-services" replace />
  if (pathname === '/clone-worship-service' && route.sourceId === undefined) return <Navigate to="/worship-services" replace />
  const mode = pathname === '/edit-worship-service' ? 'edit' : pathname === '/clone-worship-service' ? 'clone' : 'add'
  return <WorshipServicePage key={`${mode}-${String(route.id ?? route.sourceId ?? 0)}`} mode={mode} route={route} />
}

/** The page of one service; keyed by the mode and the service, so another service starts fresh. */
function WorshipServicePage({ mode, route }: { mode: 'add' | 'edit' | 'clone'; route: WorshipServiceRouteState }) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/worship-services')
  const defaults = useWorshipDefaults()
  const existing = useWorshipService(mode === 'edit' ? route.id : mode === 'clone' ? route.sourceId : undefined)
  //#endregion

  //#region States
  const [tab, setTab] = useState<WorshipServiceTab>(mode === 'edit' ? route.tab ?? 'details' : 'details')
  //#endregion

  //#region Render
  if (defaults.isLoading || (mode !== 'add' && existing.isLoading)) return <PageSpinner />
  if (mode !== 'add' && (existing.error || !existing.data)) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>

  const serviceId = mode === 'edit' ? route.id : undefined
  const title = mode === 'clone' ? 'Copy Worship Service' : PAGE_TITLE

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={title}
        description={mode === 'edit' ? existing.data?.title : undefined}
        actions={<Button id="btnBackToWorshipServices" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate('/worship-services') }}>Back</Button>}
      />
      <Show when={defaults.error}>
        <Alert tone="warning" title={title}>{errorMessage(defaults.error)}</Alert>
      </Show>
      <Show when={serviceId !== undefined}>
        <PagePanel>
          <ButtonNavbar id="navWorshipService" ariaLabel="Choose Section" items={TAB_ITEMS} value={tab} onChange={setTab} />
        </PagePanel>
      </Show>
      <Show when={tab === 'details'}>
        <WorshipServiceDetailsForm mode={mode} service={existing.data} sourceId={route.sourceId} defaults={defaults.data} canWrite={access.canWrite} pageTitle={title} />
      </Show>
      <Show when={serviceId !== undefined && tab === 'teams'}>
        <WorshipTeamsTable serviceId={serviceId} canWrite={access.canWrite} pageTitle={title} />
      </Show>
      <Show when={serviceId !== undefined && tab === 'schedules'}>
        <ServiceItemsCard serviceId={serviceId ?? 0} canWrite={access.canWrite} pageTitle={title} />
      </Show>
      <Show when={serviceId !== undefined && tab === 'rehearsals'}>
        <RehearsalsCard serviceId={serviceId ?? 0} defaults={defaults.data} canWrite={access.canWrite} pageTitle={title} />
      </Show>
    </Stack>
  )
  //#endregion
}
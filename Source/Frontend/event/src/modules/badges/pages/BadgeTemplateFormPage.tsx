import { Navigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useBadgeTemplates } from '../hooks/useBadges'
import { badgeTemplatesPath, toBadgeFormState } from '../utils/badgeUtils'
import { BadgeTemplateForm } from './partials/BadgeTemplateForm'
import { EventBand, useRouteIdentity } from '@modules/event-context'

const PAGE_TITLE = 'Add Badge Template'

/**
 * Add Badge Template (`/add-badge-template`): the form of one event; the event travels in the router state (rule F-22), a page opened without it
 * returns to the list. A template is never edited, so there is no edit route. A Read Only role cannot save and is sent back to the list.
 */
export default function BadgeTemplateFormPage() {
  //#region Hooks
  const access = useFeatureAccess('/badges')
  const formState = toBadgeFormState(useRouteIdentity())
  const eventId = formState?.eventId ?? 0
  const templates = useBadgeTemplates(eventId)
  //#endregion

  //#region Render
  if (!formState) return <Navigate to="/badge-templates" replace />
  if (!access.canWrite) return <Navigate to={badgeTemplatesPath(eventId)} replace />
  if (templates.isLoading) return <PageSpinner />
  if (templates.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(templates.error)}</Alert>
  if (!templates.data) return <PageSpinner />
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <EventBand id="txtBadgeTemplateEventName" eventId={eventId} name={templates.data.eventName} />
      <BadgeTemplateForm eventId={eventId} pageTitle={PAGE_TITLE} />
    </Stack>
  )
  //#endregion
}

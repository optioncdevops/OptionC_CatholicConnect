import { Navigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useSurveyEdit } from '../hooks/useSurveys'
import { toSurveyFormState } from '../utils/surveyUtils'
import { SurveyForm } from './partials/SurveyForm'
import { useRouteIdentity } from '@modules/event-context'

const PAGE_TITLE = 'Survey Details'

/**
 * Add (`/add-survey`) and edit (`/edit-survey`) a survey; the survey id travels in the router state (rule F-22), a page opened without it is the
 * add form. The form is read only for a Read Only role (the list opens it as View).
 */
export default function SurveyFormPage() {
  //#region Hooks
  const access = useFeatureAccess('/surveys')
  const formState = toSurveyFormState(useRouteIdentity())
  const edit = useSurveyEdit(formState.id ?? 0)
  //#endregion

  //#region Render
  if (formState.id === undefined && !access.canWrite) return <Navigate to="/surveys" replace />
  if (edit.isLoading) return <PageSpinner />
  if (edit.error) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(edit.error)}</Alert>
  if (!edit.data || (formState.id !== undefined && !edit.data.survey)) return <PageSpinner />
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <SurveyForm key={edit.data.survey?.id ?? 0} survey={edit.data.survey ?? undefined} events={edit.data.events} canChange={access.canWrite} pageTitle={PAGE_TITLE} />
    </Stack>
  )
  //#endregion
}

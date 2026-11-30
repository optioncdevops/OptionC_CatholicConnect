import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useSaveWorshipTeam, useWorshipTeam, useWorshipTeamOptions } from '../hooks/useWorshipPlanner'
import type { WorshipTeamFormValues, WorshipTeamRouteState } from '../types/WorshipPlanner.types'
import { emptyWorshipTeam, teamReturn, toWorshipTeamFormValues, toWorshipTeamInput, worshipTeamStateFrom } from '../utils/worshipPlannerUtils'
import { WORSHIP_FIELD_LIMITS, worshipTeamSchema } from '../validators/WorshipPlanner.validator'
import { TeamMembersCard } from './partials/TeamMembersCard'

const PAGE_TITLE = 'Team Details'

/** Add (`/add-worship-team`) and edit (`/edit-worship-team`) one team of the parish or of a service; `{ serviceId, id }` come in `location.state`. */
export default function WorshipTeamFormPage() {
  const { pathname, state } = useLocation()
  const route = worshipTeamStateFrom(state)
  const isEdit = pathname === '/edit-worship-team'
  return <WorshipTeamForm key={`${pathname}-${String(route.serviceId ?? 0)}-${String(route.id ?? 0)}`} route={isEdit ? route : { ...route, id: undefined }} />
}

/**
 * The team form (legacy `AddTeamandRoles`): the team name (unique among the parish teams or the teams of the service), the description and the members (an
 * active user of the parish with a worship role and a status), saved as one JSON body. The right is the Teams And Roles page's for a parish team and the
 * Worship Services page's for a team of a service.
 */
function WorshipTeamForm({ route }: { route: WorshipTeamRouteState }) {
  //#region Hooks
  const navigate = useNavigate()
  const { serviceId, id } = route
  const access = useFeatureAccess(serviceId === undefined ? '/teams-roles' : '/worship-services')
  const options = useWorshipTeamOptions(serviceId)
  const existing = useWorshipTeam(serviceId, id)
  const save = useSaveWorshipTeam()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const values = useMemo(() => (existing.data ? toWorshipTeamFormValues(existing.data) : undefined), [existing.data])
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<WorshipTeamFormValues>({
    resolver: zodResolver(worshipTeamSchema),
    defaultValues: emptyWorshipTeam(),
    values,
  })
  //#endregion

  //#region Functions
  const goBack = () => { const target = teamReturn(serviceId); void navigate(target.to, { state: target.state }) }
  //#endregion

  //#region Handlers
  const handleValid = async (v: WorshipTeamFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync({ id, body: toWorshipTeamInput(serviceId, v) }))
      goBack()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<WorshipTeamFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (options.isLoading || (id !== undefined && existing.isLoading)) return <PageSpinner />
  if (options.error || !options.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(options.error)}</Alert>
  if (id !== undefined && (existing.error || !existing.data)) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} description={serviceId === undefined ? 'A team of the parish.' : 'A team of this worship service.'} />
      <Form id="formWorshipTeam" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionWorshipTeam" title="Team">
          <FormGrid>
            <FormTextField control={control} id="txtTeamName" name="name" label="Team Name" required autoFocus placeholder="Enter team name" maxLength={WORSHIP_FIELD_LIMITS.teamName} disabled={!access.canWrite} />
            <FormSpan>
              <FormTextarea control={control} id="txtaTeamDescription" name="description" label="Description" placeholder="Enter description" rows={3} maxLength={WORSHIP_FIELD_LIMITS.description} disabled={!access.canWrite} />
            </FormSpan>
          </FormGrid>
        </FormSection>
        <FormSection id="sectionTeamMembers" title="Members">
          <Show when={options.data.roles.length === 0}>
            <Alert tone="info" title={PAGE_TITLE}>Add the worship roles on the Roles tab of Teams And Roles before adding members.</Alert>
          </Show>
          <TeamMembersCard control={control} serviceId={serviceId} options={options.data} canWrite={access.canWrite} pageTitle={PAGE_TITLE} />
        </FormSection>
        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveWorshipTeam" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelWorshipTeam" variant="outline" onClick={goBack} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}
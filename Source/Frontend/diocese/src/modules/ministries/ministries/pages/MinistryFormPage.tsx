import { useCallback, useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { CalendarClock, ListChecks, NotebookPen, Save, Users, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Tabs, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useMinistry, useMinistryOptions, useSaveMinistry } from '../hooks/useMinistries'
import type { MinistryFormValues, MinistryMemberRow } from '../types/Ministry.types'
import { activityOwnerFromKey } from '../utils/activityUtils'
import { MINISTRY_STATUS_OPTIONS, emptyMinistry, ministryIdFromState, ministryKindFromPath, ministryTabFromState, toFormValues, toInput, type MinistryKindConfig, type MinistryTabKey } from '../utils/ministryUtils'
import { MINISTRY_FIELD_LIMITS, ministrySchema } from '../validators/Ministry.validator'
import { ActivitiesTab } from './partials/ActivitiesTab'
import { AssociationProcessTab } from './partials/AssociationProcessTab'
import { MeetingsTab } from './partials/MeetingsTab'
import { MinistryMembersTab } from './partials/MinistryMembersTab'

/**
 * Add and edit one ministry body (legacy `/add-council-members`, `/add-commission`, `/add-group-association`, `/add-communities` with their member modals): the basic information,
 * the vision, mission and description, and the Members tab; an association also has the two member settings and, once saved, the Process tab. The member rows are saved together with
 * the body. A saved body also has the Activities and Minutes Of Meeting tabs, whose rows are saved on their own pages and not with the body; they reopen on the tab the user came from
 * (`location.state.tab`).
 */
function MinistryForm({ kind }: { kind: MinistryKindConfig }) {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const isEdit = location.pathname === kind.paths.edit
  const id = isEdit ? ministryIdFromState(location.state) : undefined
  const access = useFeatureAccess(kind.paths.list)
  const existing = useMinistry(kind, id)
  const options = useMinistryOptions(kind, '')
  const save = useSaveMinistry(kind, id)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [tab, setTab] = useState<MinistryTabKey>(ministryTabFromState(location.state) ?? 'members')
  //#endregion

  //#region Form
  const schema = useMemo(() => ministrySchema(kind.label), [kind])
  const { control, handleSubmit, setValue, formState: { isDirty, isSubmitting } } = useForm<MinistryFormValues>({
    mode: 'onChange',
    resolver: zodResolver(schema),
    defaultValues: emptyMinistry(),
    values: existing.data ? toFormValues(existing.data) : undefined,
  })
  const [members, establishedOn, isActive] = useWatch({ control, name: ['members', 'establishedOn', 'isActive'] })
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  const changeMembers = useCallback((rows: MinistryMemberRow[]) => { setValue('members', rows, { shouldDirty: true }) }, [setValue])
  const owner = activityOwnerFromKey(kind.key)
  const tabs = [
    { key: 'members' as const, id: `tab${kind.label}Members`, label: 'Members', icon: <Icon as={Users} /> },
    ...(kind.isAssociation && isEdit ? [{ key: 'processes' as const, id: 'tabAssociationProcess', label: 'Process', icon: <Icon as={ListChecks} /> }] : []),
    ...(isEdit ? [{ key: 'activities' as const, id: `tab${kind.label}Activities`, label: 'Activities', icon: <Icon as={CalendarClock} /> }, { key: 'meetings' as const, id: `tab${kind.label}Meetings`, label: 'Minutes Of Meeting', icon: <Icon as={NotebookPen} /> }] : []),
  ]
  //#endregion

  //#region Handlers
  const handleValid = async (values: MinistryFormValues) => {
    setFormError(undefined)
    try {
      notify.result(kind.title, await save.mutateAsync(toInput(values, kind.isAssociation)))
      void navigate(kind.paths.list)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<MinistryFormValues>) => {
    notify.error(kind.title, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={kind.paths.list} replace />
  if (isEdit && existing.isLoading) return <PageSpinner />
  if (isEdit && existing.error) return <Alert tone="danger" title={kind.title}>{errorMessage(existing.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={`${isEdit ? 'Edit' : 'Add'} ${kind.label}`} />
      <Form id={`form${kind.label}`} onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={kind.title} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id={`section${kind.label}Information`} title="Basic Information">
          <FormGrid>
            <FormTextField id={`txt${kind.label}Name`} control={control} name="name" label={`${kind.label} Name`} required autoFocus placeholder={`Enter ${kind.noun} name`} maxLength={MINISTRY_FIELD_LIMITS.name} />
            <FormTextField id="dtpEstablishedOn" control={control} name="establishedOn" label="Establishment Date" type="date" wideYearRange required placeholder="Select establishment date" max={today} />
            <FormSelect id="ddlStatus" control={control} name="isActive" label="Status" required placeholder="Select status" options={[...MINISTRY_STATUS_OPTIONS]} />
            <Show when={kind.isAssociation}>
              <FormSpan>
                <FormCheckbox id="chkAllowPriestNun" control={control} name="allowPriestNun" label="Allow Priests And Nuns As Members" />
              </FormSpan>
              <FormSpan>
                <FormCheckbox id="chkAllowStaff" control={control} name="allowStaff" label="Allow Staff As Members" />
              </FormSpan>
            </Show>
          </FormGrid>
        </FormSection>

        <FormSection id={`section${kind.label}Details`} title="Vision, Mission And Description">
          <Grid cols={3} gap={6}>
            <FormTextarea id="txtaVision" control={control} name="vision" label="Vision" placeholder="Enter vision" rows={3} maxLength={MINISTRY_FIELD_LIMITS.text} />
            <FormTextarea id="txtaMission" control={control} name="mission" label="Mission" placeholder="Enter mission" rows={3} maxLength={MINISTRY_FIELD_LIMITS.text} />
            <FormTextarea id="txtaDescription" control={control} name="description" label="Description" placeholder="Enter description" rows={3} maxLength={MINISTRY_FIELD_LIMITS.text} />
          </Grid>
        </FormSection>

        <FormSection id={`section${kind.label}More`} title="More Details">
          <Stack gap={3}>
            <Tabs id={`nav${kind.label}`} items={tabs} value={tab} onChange={setTab} />
            <Show when={tab === 'members'}>
              <MinistryMembersTab kind={kind} rows={members} onChange={changeMembers} roles={options.data?.roles ?? []} establishedOn={establishedOn} canWrite={access.canWrite} bodyIsActive={isActive === '1'} />
            </Show>
            <Show when={tab === 'processes' && id !== undefined}>
              <AssociationProcessTab associationId={id ?? 0} pageTitle={kind.title} canWrite={access.canWrite} />
            </Show>
            <Show when={tab === 'activities' && id !== undefined && owner}>
              {owner ? <ActivitiesTab owner={owner} ownerId={id ?? 0} pageTitle={kind.title} canWrite={access.canWrite} ownerIsActive={existing.data?.isActive ?? false} /> : null}
            </Show>
            <Show when={tab === 'meetings' && id !== undefined && owner}>
              {owner ? <MeetingsTab owner={owner} ownerId={id ?? 0} pageTitle={kind.title} canWrite={access.canWrite} ownerIsActive={existing.data?.isActive ?? false} /> : null}
            </Show>
          </Stack>
        </FormSection>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id={`btnSave${kind.label}`} type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id={`btnCancel${kind.label}`} variant="outline" onClick={() => { void navigate(kind.paths.list) }}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}

/** The add and edit screen of the four bodies (`/add-council` and `/edit-council`, and the same for commissions, associations and communities): the kind is chosen by the route. */
export default function MinistryFormPage() {
  const kind = ministryKindFromPath(useLocation().pathname)
  return kind ? <MinistryForm key={kind.key} kind={kind} /> : <Navigate to="/" replace />
}

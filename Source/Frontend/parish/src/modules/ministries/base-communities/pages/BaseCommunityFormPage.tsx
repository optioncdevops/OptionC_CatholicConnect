import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormSwitch, FormTextField, FormTextarea } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useBaseCommunity, useBaseCommunityPresidents, useCreateBaseCommunity, useUpdateBaseCommunity } from '../hooks/useBaseCommunities'
import type { BaseCommunityFormValues } from '../types/BaseCommunity.types'
import { baseCommunityIdFromState, emptyBaseCommunity, toBaseCommunityFormValues, toBaseCommunityInput, toBaseCommunityUpdateInput } from '../utils/baseCommunityUtils'
import { BASE_COMMUNITY_FIELD_LIMITS, baseCommunitySchema } from '../validators/BaseCommunity.validator'
import { BaseCommunityFamiliesCard } from './partials/BaseCommunityFamiliesCard'
import { BaseCommunityMembersCard } from './partials/BaseCommunityMembersCard'

const PAGE_TITLE = 'Base Community Details'

/**
 * Add (`/add-base-community`) and edit (`/edit-base-community`, the id in `location.state`) a base community of the signed-in user's parish (legacy "Add Base
 * Community"): the name, the area covered, the establishment date, the status and the description, saved as one JSON body. On an edit the President select
 * offers the heads of its families (a new community has none), and the Families and Members cards list them; a family joins the community on the family form
 * (decision P20). The Activities tab of the legacy form comes with the activities (phase 7 step C). Cancel and a saved form return to the list.
 */
export default function BaseCommunityFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const access = useFeatureAccess('/base-communities')
  const isEdit = location.pathname === '/edit-base-community'
  const id = isEdit ? baseCommunityIdFromState(location.state) : undefined
  const existing = useBaseCommunity(id)
  const presidents = useBaseCommunityPresidents(id)
  const create = useCreateBaseCommunity()
  const update = useUpdateBaseCommunity()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const values = useMemo(() => (existing.data ? toBaseCommunityFormValues(existing.data) : undefined), [existing.data])
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<BaseCommunityFormValues>({
    resolver: zodResolver(baseCommunitySchema),
    defaultValues: emptyBaseCommunity(),
    values,
  })
  const presidentOptions = useMemo(
    () => (presidents.data ?? []).map((head) => ({ value: idToText(head.id), label: head.detail ? `${head.name} (${head.detail})` : head.name })),
    [presidents.data],
  )
  //#endregion

  //#region Functions
  const today = todayIsoDate()
  const goToList = () => { void navigate('/base-communities') }
  //#endregion

  //#region Handlers
  const handleValid = async (v: BaseCommunityFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, id === undefined ? await create.mutateAsync(toBaseCommunityInput(v)) : await update.mutateAsync(toBaseCommunityUpdateInput(id, v)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<BaseCommunityFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to="/base-communities" replace />
  if (isEdit && existing.isLoading) return <PageSpinner />
  if (isEdit && (existing.error || !existing.data)) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(existing.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formBaseCommunity" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionBasicInformation" title="Basic Information">
          <FormGrid>
            <FormTextField control={control} id="txtCommunityName" name="name" label="Community Name" required autoFocus placeholder="Enter community name" maxLength={BASE_COMMUNITY_FIELD_LIMITS.name} />
            <FormTextField control={control} id="txtAreaCovered" name="areaCovered" label="Area Covered" required placeholder="Enter area covered" maxLength={BASE_COMMUNITY_FIELD_LIMITS.area} />
            <FormTextField control={control} id="dtpDateEstablished" name="establishedOn" label="Date Established" type="date" required placeholder="Select date established" max={today} />
            <Show when={isEdit}>
              <FormSelect control={control} id="ddlPresident" name="presidentMemberId" label="President Name" placeholder="Select president" options={presidentOptions} loading={presidents.isFetching} hint="The heads of the families of this community." />
            </Show>
            <FormSwitch fieldAligned control={control} id="chkBaseCommunityActive" name="isActive" label="Active" description="An inactive community is not offered on the family form." />
            <FormSpan>
              <FormTextarea control={control} id="txtaDescription" name="description" label="Description" placeholder="Enter description" rows={3} maxLength={BASE_COMMUNITY_FIELD_LIMITS.description} />
            </FormSpan>
          </FormGrid>
        </FormSection>

        <FormActions variant="inline">
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveBaseCommunity" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelBaseCommunity" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
      <Show when={id !== undefined && existing.data}>
        <FormSection id="sectionFamilies" title="Base Community Families">
          <BaseCommunityFamiliesCard baseCommunityId={id ?? 0} pageTitle={PAGE_TITLE} />
        </FormSection>
        <FormSection id="sectionMembers" title="Base Community Members">
          <BaseCommunityMembersCard baseCommunityId={id ?? 0} pageTitle={PAGE_TITLE} />
        </FormSection>
      </Show>
    </Stack>
  )
  //#endregion
}

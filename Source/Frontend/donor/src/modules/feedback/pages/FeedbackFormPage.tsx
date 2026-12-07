import { useEffect, useState } from 'react'
import { List, MessageSquare, Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSpan } from '@app/components/form'
import { FormSelect, FormTextarea } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, EmptyState, Icon, PageSpinner } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useFeedbackEvents, useFeedbackOrganizations, useSaveFeedback } from '../hooks/useFeedback'
import type { FeedbackFormValues } from '../types/Feedback.types'
import { FEEDBACK_PATHS, FEEDBACK_TYPE_OPTIONS, emptyFeedback, eventOptions, organizationOptions, toSaveInput } from '../utils/feedbackUtils'
import { FEEDBACK_FIELD_LIMITS, feedbackSchema } from '../validators/Feedback.validator'
import { MyFeedbackSection } from './partials/MyFeedbackSection'

const PAGE_TITLE = 'Add Feedback'

/**
 * Add Feedback (`/feedback` for a Donor, menu 307; legacy `feedback`): the donor posts a feedback to one of his organisations (the event is
 * optional, the events reload when the organisation changes; Appreciation preselected; the text at most 500 characters with its counter). Below,
 * the Feedback List: one collapsible card per organisation with replied / total, opening it pages his feedback there on the server with the reply.
 */
export default function FeedbackFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const organizations = useFeedbackOrganizations()
  const save = useSaveFeedback()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, setValue, formState: { isSubmitting } } = useForm<FeedbackFormValues>({
    resolver: zodResolver(feedbackSchema),
    defaultValues: emptyFeedback(),
  })
  const organizationId = toPositiveInt(useWatch({ control, name: 'organizationId' }))
  const events = useFeedbackEvents(organizationId, organizationId !== undefined)
  //#endregion

  //#region Effects
  /** A new organisation has other events: the chosen event no longer belongs. */
  useEffect(() => { setValue('eventId', '') }, [organizationId, setValue])
  //#endregion

  //#region Handlers
  const handleValid = async (values: FeedbackFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await save.mutateAsync(toSaveInput(values)))
      reset(emptyFeedback())
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<FeedbackFormValues>) => { notify.error(PAGE_TITLE, collectFieldErrorMessages(errors)) }

  const handleCancel = () => { void navigate(FEEDBACK_PATHS.dashboard) }
  //#endregion

  //#region Render
  if (organizations.isLoading) return <PageSpinner />

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={organizations.error ?? events.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(organizations.error ?? events.error)}</Alert>
      </Show>
      <Form id="formFeedback" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionFeedbackDetails" icon={<Icon as={MessageSquare} />} title="Feedback Details">
          <FormGrid cols={3}>
            <FormSelect
              id="ddlOrganization"
              control={control}
              name="organizationId"
              label="Organization's"
              required
              autoFocus
              clearable={false}
              placeholder="Select organization"
              options={organizationOptions(organizations.data ?? [])}
            />
            <FormSelect
              id="ddlEvent"
              control={control}
              name="eventId"
              label="Events"
              placeholder="Select events"
              disabled={organizationId === undefined || events.isFetching}
              options={eventOptions(events.data ?? [])}
            />
            <FormSelect id="ddlFeedbackType" control={control} name="feedbackTypeId" label="Feedback Type" required clearable={false} searchable={false} placeholder="Select feedback type" options={FEEDBACK_TYPE_OPTIONS} />
            <FormSpan>
              <FormTextarea
                id="txtaFeedbackDescription"
                control={control}
                name="feedback"
                label="Feedback Description"
                required
                placeholder="Enter feedback description"
                maxLength={FEEDBACK_FIELD_LIMITS.feedback}
                showCount
              />
            </FormSpan>
          </FormGrid>
        </FormSection>
        {/* The donor's Feedback List is the second section of the same panel, under the description and above the Save bar (owner request 2026-12-07). It is not part of the save: each organisation opens and pages on its own. */}
        <FormSection id="sectionFeedbackList" icon={<Icon as={List} />} title="Feedback List">
          <Stack gap={3}>
            <Show when={!organizations.error && (organizations.data?.length ?? 0) === 0}>
              <EmptyState icon={<Icon as={MessageSquare} size="lg" />} title="No Organizations Found" description="You do not belong to an organization yet." />
            </Show>
            {organizations.data?.map((organization) => <MyFeedbackSection key={organization.organizationId} organization={organization} pageTitle={PAGE_TITLE} />)}
          </Stack>
        </FormSection>
        <FormActions>
          <Button id="btnSaveFeedback" type="submit" variant="primary" startIcon={<Icon as={Save} />} loading={isSubmitting}>Save</Button>
          <Button id="btnCancelFeedback" variant="outline" startIcon={<Icon as={X} />} onClick={handleCancel}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}

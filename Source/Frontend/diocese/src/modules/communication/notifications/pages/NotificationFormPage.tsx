import { useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { ArrowLeft, Save, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckboxGroup, FormGrid, FormMultiSelect, FormRequiredNote, FormRichTextEditor, FormSection, FormSpan, FormTextField, RadioGroup, toDropdownOptions } from '@app/components/formControls'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, EmptyState, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useNotificationForm, useSaveNotification } from '../hooks/useNotifications'
import type { NotificationFormValues, NotificationRecipientKind } from '../types/Notification.types'
import {
  NOTIFICATION_PATHS,
  NOTIFICATION_TITLE,
  emptyNotification,
  notificationIdFromState,
  notificationTabFromState,
  toNotificationFormValues,
  toNotificationSaveInput,
} from '../utils/notificationUtils'
import { NOTIFICATION_FIELD_LIMITS, NOTIFICATION_RECIPIENT_KINDS, NOTIFICATION_SCHOOL_USER_GROUPS, isNotificationRecipientKind, notificationSchema } from '../validators/Notification.validator'
import { ParishNotificationForm } from './partials/ParishNotificationForm'

/**
 * Add and edit one notification (owner decision O4: one page, two target types). An add starts with the Recipient Type: Schools keeps the
 * legacy form (legacy `/new-notification`: the subject, the rich-text content, the dates, the schools - all Catholic schools, a school group or
 * single schools; Religious Ed was dropped by the owner - and the school users, Administrators and/or Staff), Parishes shows the parish form
 * (`partials/ParishNotificationForm`, Diocese API). An edit is a school notification only (the legacy edit screen was read-only, it now saves
 * through the fixed legacy update); a parish notification is sent at once and cannot be edited.
 */
export default function NotificationFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const isEdit = location.pathname === NOTIFICATION_PATHS.edit
  const id = isEdit ? notificationIdFromState(location.state) : undefined
  const access = useFeatureAccess(NOTIFICATION_PATHS.list)
  const save = useSaveNotification()
  //#endregion

  //#region States
  const [recipientKind, setRecipientKind] = useState<NotificationRecipientKind>(() => (isEdit ? 'schools' : notificationTabFromState(location.state)))
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const showParishes = !isEdit && recipientKind === 'parishes'
  const formData = useNotificationForm(id, !showParishes)
  const existing = formData.data?.notification
  const { control, handleSubmit, formState: { isDirty, isSubmitting } } = useForm<NotificationFormValues>({
    resolver: zodResolver(notificationSchema),
    defaultValues: emptyNotification(),
    values: existing ? toNotificationFormValues(existing) : undefined,
  })
  const startDate = useWatch({ control, name: 'startDate' })
  //#endregion

  //#region Functions
  const kindOptions = useMemo(() => NOTIFICATION_RECIPIENT_KINDS.map((item) => ({ value: item.key, label: item.label })), [])
  const canSave = access.canWrite && !existing?.isCancelled
  //#endregion

  //#region Handlers
  const handleRecipientKind = (value: string) => {
    if (isNotificationRecipientKind(value)) setRecipientKind(value)
  }

  const handleValid = async (values: NotificationFormValues) => {
    setFormError(undefined)
    try {
      notify.result(NOTIFICATION_TITLE, await save.mutateAsync(toNotificationSaveInput(values, id)))
      void navigate(NOTIFICATION_PATHS.list)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<NotificationFormValues>) => {
    notify.error(NOTIFICATION_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={NOTIFICATION_PATHS.list} replace />
  if (isEdit && formData.isLoading) return <PageSpinner />
  if (isEdit && formData.error) return <Alert tone="danger" title={NOTIFICATION_TITLE}>{errorMessage(formData.error)}</Alert>
  if (isEdit && !existing) {
    return (
      <Stack gap={6}>
        <PageHeader
          id="txtPageTitle"
          title={NOTIFICATION_TITLE}
          actions={<Button id="btnBackToNotifications" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(NOTIFICATION_PATHS.list) }}>Back</Button>}
        />
        <EmptyState title="Notification Not Found" description="This notification is not one of the diocese's notifications in the school system." />
      </Stack>
    )
  }

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={isEdit ? 'Edit Notification' : 'Add Notification'} />
      <Show when={!isEdit}>
        <FormSection id="sectionRecipientType" title="Recipient Type">
          <RadioGroup name="rdoRecipientType" label="Recipient Type" hideLabel direction="horizontal" options={toDropdownOptions(kindOptions)} value={recipientKind} onValueChange={handleRecipientKind} />
        </FormSection>
      </Show>

      <Show when={showParishes}>
        <ParishNotificationForm canWrite={access.canWrite} />
      </Show>

      <Show when={!showParishes && formData.isLoading}>
        <PageSpinner />
      </Show>

      <Show when={!showParishes && formData.error}>
        <Alert tone="danger" title={NOTIFICATION_TITLE}>{errorMessage(formData.error)}</Alert>
      </Show>

      <Show when={!showParishes && !formData.isLoading && !formData.error}>
        <Form id="formNotification" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={NOTIFICATION_TITLE} dirty={isDirty} submitting={isSubmitting}>
          <FormRequiredNote id="txtRequiredNote" />
          <FormSection id="sectionNotificationDetails" title="Notification Details">
            <FormGrid cols={3}>
              <FormTextField id="txtNotificationSubject" control={control} name="subject" label="Subject" required autoFocus placeholder="Enter subject" maxLength={NOTIFICATION_FIELD_LIMITS.subject} />
              <FormTextField id="dtpNotificationStartDate" control={control} name="startDate" label="Start Date" type="date" clearable={false} required placeholder="Select start date" />
              <FormTextField id="dtpNotificationEndDate" control={control} name="endDate" label="End Date" type="date" clearable={false} required placeholder="Select end date" min={startDate || undefined} />
              <FormSpan>
                <FormRichTextEditor id="txtaNotificationContent" control={control} name="content" label="Content" required placeholder="Enter content" minHeight={220} maxLength={NOTIFICATION_FIELD_LIMITS.contentText} />
              </FormSpan>
            </FormGrid>
          </FormSection>

          <FormSection id="sectionNotificationRecipients" title="Send To">
            <FormGrid cols={2}>
              <FormMultiSelect
                id="ddlNotificationRecipients"
                control={control}
                name="recipientIds"
                label="Schools"
                required
                placeholder="Select schools"
                options={formData.data?.options.schools ?? []}
              />
              <FormCheckboxGroup
                id="chkNotificationAudience"
                control={control}
                name="audienceIds"
                legend="School Users"
                inline
                options={formData.data?.options.schoolUserGroups ?? [...NOTIFICATION_SCHOOL_USER_GROUPS]}
              />
            </FormGrid>
          </FormSection>

          <FormActions>
            <Show when={canSave}>
              <Button startIcon={<Icon as={Save} />} id="btnSaveNotification" type="submit" variant="primary" loading={save.isPending}>Save</Button>
            </Show>
            <Button startIcon={<Icon as={X} />} id="btnCancelNotification" variant="outline" onClick={() => { void navigate(NOTIFICATION_PATHS.list) }}>Cancel</Button>
          </FormActions>
        </Form>
      </Show>
    </Stack>
  )
  //#endregion
}

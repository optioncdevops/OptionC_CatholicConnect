import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Save, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckboxGroup, FormGrid, FormMultiSelect, FormRadioGroup, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useParishNotificationOptions, useSendParishNotification } from '../../hooks/useNotifications'
import type { ParishNotificationFormValues } from '../../types/Notification.types'
import { NOTIFICATION_PATHS, NOTIFICATION_TITLE, emptyParishNotification, toParishNotificationInput, toParishNotificationPickerOptions } from '../../utils/notificationUtils'
import {
  PARISH_NOTIFICATION_FIELD_LIMITS,
  PARISH_NOTIFICATION_SCOPES,
  PARISH_NOTIFICATION_SCOPE_OPTIONS,
  PARISH_NOTIFICATION_USER_GROUPS,
  isParishNotificationScope,
  parishNotificationSchema,
} from '../../validators/Notification.validator'

interface ParishNotificationFormProps {
  /** Whether the user may send notifications (Read/Write on the menu feature); a read-only user sees no Save button. */
  canWrite: boolean
}

/**
 * The parish part of the add page (owner decision O4): the title, the start and end dates, the plain-text content, the parish user groups (Administrators and/or Staff)
 * and who it goes to: every parish, the parishes of one vicariate or chosen parishes. Save sends the notification at once (it cannot be edited
 * afterwards) and returns to the list on the Parishes tab.
 */
export function ParishNotificationForm({ canWrite }: ParishNotificationFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const options = useParishNotificationOptions()
  const send = useSendParishNotification()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit } = useForm<ParishNotificationFormValues>({
    resolver: zodResolver(parishNotificationSchema),
    defaultValues: emptyParishNotification(),
  })
  const scope = useWatch({ control, name: 'scope' })
  const startDate = useWatch({ control, name: 'startDate' })
  //#endregion

  //#region Functions
  const vicariateOptions = toParishNotificationPickerOptions(options.data?.vicariates)
  const parishOptions = toParishNotificationPickerOptions(options.data?.parishes)
  const backToList = () => { void navigate(NOTIFICATION_PATHS.list, { state: { tab: 'parishes' } }) }
  //#endregion

  //#region Handlers
  const handleValid = async (values: ParishNotificationFormValues) => {
    setFormError(undefined)
    try {
      notify.result(NOTIFICATION_TITLE, await send.mutateAsync(toParishNotificationInput(values)))
      backToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<ParishNotificationFormValues>) => {
    notify.error(NOTIFICATION_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (options.isLoading) return <PageSpinner />
  if (options.error) return <Alert tone="danger" title={NOTIFICATION_TITLE}>{errorMessage(options.error)}</Alert>

  return (
    <Form id="formParishNotification" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={NOTIFICATION_TITLE}>
      <FormRequiredNote id="txtParishRequiredNote" />
      <FormSection id="sectionParishNotificationDetails" title="Notification Details">
        <FormGrid cols={3}>
          <FormTextField id="txtParishNotificationTitle" control={control} name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={PARISH_NOTIFICATION_FIELD_LIMITS.title} />
          <FormTextField id="dtpParishNotificationStartDate" control={control} name="startDate" label="Start Date" type="date" clearable={false} required placeholder="Select start date" />
          <FormTextField id="dtpParishNotificationEndDate" control={control} name="endDate" label="End Date" type="date" clearable={false} required placeholder="Select end date" min={startDate || undefined} />
          <FormSpan>
            <FormTextarea id="txtaParishNotificationContent" control={control} name="content" label="Content" required placeholder="Enter content" rows={8} maxLength={PARISH_NOTIFICATION_FIELD_LIMITS.content} showCount />
          </FormSpan>
        </FormGrid>
      </FormSection>

      <FormSection id="sectionParishNotificationRecipients" title="Send To">
        <FormGrid cols={2}>
          <FormRadioGroup id="rdoParishNotificationScope" control={control} name="scope" legend="Send To" required inline options={[...PARISH_NOTIFICATION_SCOPE_OPTIONS]} />
          <FormCheckboxGroup id="chkParishNotificationUsers" control={control} name="audienceIds" legend="Parish Users" inline options={[...PARISH_NOTIFICATION_USER_GROUPS]} />
          <Show when={isParishNotificationScope(scope, PARISH_NOTIFICATION_SCOPES.vicariate)}>
            <FormSelect id="ddlParishNotificationVicariate" control={control} name="vicariateId" label="Deanery" required placeholder="Select deanery" options={vicariateOptions} />
          </Show>
          <Show when={isParishNotificationScope(scope, PARISH_NOTIFICATION_SCOPES.chosenParishes)}>
            <FormSpan>
              <FormMultiSelect id="ddlParishNotificationParishes" control={control} name="parishIds" label="Parishes" required placeholder="Select parishes" options={parishOptions} />
            </FormSpan>
          </Show>
        </FormGrid>
      </FormSection>

      <FormActions>
        <Show when={canWrite}>
          <Button startIcon={<Icon as={Save} />} id="btnSaveParishNotification" type="submit" variant="primary" loading={send.isPending}>Save</Button>
        </Show>
        <Button startIcon={<Icon as={X} />} id="btnCancelParishNotification" variant="outline" onClick={backToList}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

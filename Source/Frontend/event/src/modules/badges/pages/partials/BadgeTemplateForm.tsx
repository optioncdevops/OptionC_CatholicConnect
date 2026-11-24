import { useState } from 'react'
import { Eye, Save, X } from 'lucide-react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormFileUpload, FormGrid, FormRadioGroup, FormRequiredNote, FormSection, FormSpan, FormTextField, FormTextarea } from '@app/components/form'
import { Row, Show } from '@app/components/layout'
import { Alert, Avatar, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useUnsavedChangesGuard } from '@modules/event-context'
import { usePreviewBadge, useSaveBadgeTemplate } from '../../hooks/useBadges'
import type { BadgeTemplateFormValues } from '../../types/Badge.types'
import { BADGE_ALIGNMENT_CHOICES, appendPlaceholder, badgeTemplatesPath, emptyBadgeTemplate, lacksPlaceholder, openBadgeDocument, placeholderButtonId, toTemplateInput } from '../../utils/badgeUtils'
import { BADGE_FIELD_LIMITS, BADGE_FILE_LIMITS, BADGE_NO_PLACEHOLDER_WARNING, BADGE_PLACEHOLDERS, badgeTemplateSchema } from '../../validators/Badge.validator'

export interface BadgeTemplateFormProps {
  eventId: number
  /** The title of the page: the title of every toast and of the error alert (rule F-11). */
  pageTitle: string
}

/**
 * The badge template form (an add only: a template is never edited): the title, the plain text with the placeholders the API replaces when it prints,
 * the text colour, the font size, the alignment and an optional background image (JPG, JPEG or PNG, at most 1 MB). The API has no preview for an
 * unsaved template, so Save And Preview saves first and then opens the sample badge of the new template in a new tab; both buttons return to the
 * list. The API checks every rule again (a title already used by the event or a system template is refused).
 */
export function BadgeTemplateForm({ eventId, pageTitle }: BadgeTemplateFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const save = useSaveBadgeTemplate()
  const preview = usePreviewBadge()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, getValues, setValue, formState: { isSubmitting, isDirty } } = useForm<BadgeTemplateFormValues>({
    resolver: zodResolver(badgeTemplateSchema),
    defaultValues: emptyBadgeTemplate(),
  })
  const files = useWatch({ control, name: 'image' })
  const bodyText = useWatch({ control, name: 'bodyText' })
  //#endregion

  //#region Functions
  const chosenImageUrl = useObjectUrl(files[0])
  const goToList = () => { void navigate(badgeTemplatesPath(eventId)) }
  const guard = useUnsavedChangesGuard(isDirty, goToList)

  const saveTemplate = async (values: BadgeTemplateFormValues, showPreview: boolean) => {
    setFormError(undefined)
    let id: number
    try {
      const result = await save.mutateAsync({ eventId, input: toTemplateInput(values) })
      notify.result(pageTitle, result)
      id = result.data
    } catch (e) {
      setFormError(errorMessage(e))
      return
    }
    if (showPreview) {
      try {
        openBadgeDocument(await preview.mutateAsync({ eventId, templateId: id }))
      } catch (e) {
        notify.failure(pageTitle, e)
      }
    }
    goToList()
  }
  //#endregion

  //#region Handlers
  const onValid = (values: BadgeTemplateFormValues) => saveTemplate(values, false)

  const onValidPreview = (values: BadgeTemplateFormValues) => saveTemplate(values, true)

  const onInvalid = (errors: FieldErrors<BadgeTemplateFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const insertPlaceholder = (placeholder: string) => {
    setValue('bodyText', appendPlaceholder(getValues('bodyText'), placeholder), { shouldDirty: true })
  }
  //#endregion

  //#region Render
  return (
    <Form id="formBadgeTemplate" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtBadgeTemplateRequiredNote" />
      <FormSection id="sectionBadgeTemplate" title="Badge Template">
        <FormGrid cols={2}>
          <FormSpan>
            <FormTextField control={control} id="txtBadgeTemplateTitle" name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={BADGE_FIELD_LIMITS.title} autoComplete="off" />
          </FormSpan>
          <FormSpan>
            <FormTextarea
              control={control}
              id="txtaBadgeTemplateText"
              name="bodyText"
              label="Badge Text"
              required
              placeholder="Enter badge text"
              hint={`Plain text only. ${BADGE_PLACEHOLDERS.join(', ')} are replaced when the badge is printed.`}
              rows={4}
              maxLength={BADGE_FIELD_LIMITS.bodyText}
              showCount
            />
          </FormSpan>
          <FormSpan>
            <Show when={lacksPlaceholder(bodyText)}>
              <Alert tone="warning" title="No Placeholder">{BADGE_NO_PLACEHOLDER_WARNING}</Alert>
            </Show>
          </FormSpan>
          <FormSpan>
            <Row gap={2} wrap>
              {BADGE_PLACEHOLDERS.map((placeholder) => (
                <Button key={placeholder} id={placeholderButtonId(placeholder)} variant="outline" size="sm" onClick={() => { insertPlaceholder(placeholder) }}>{placeholder}</Button>
              ))}
            </Row>
          </FormSpan>
          <FormTextField control={control} id="txtBadgeTemplateColor" name="textColor" label="Text Color" type="color" required placeholder="Select text color" />
          <FormTextField
            control={control}
            id="txtBadgeTemplateFontSize"
            name="fontSize"
            label="Font Size"
            type="number"
            required
            placeholder="Enter font size"
            min={BADGE_FIELD_LIMITS.fontSizeMin}
            max={BADGE_FIELD_LIMITS.fontSizeMax}
            step={BADGE_FIELD_LIMITS.fontSizeStep}
          />
          <FormSpan>
            <FormRadioGroup control={control} id="rdoBadgeTemplateAlignment" name="alignment" legend="Alignment" required inline options={BADGE_ALIGNMENT_CHOICES.map((choice) => ({ ...choice }))} />
          </FormSpan>
        </FormGrid>
      </FormSection>

      <FormSection id="sectionBadgeTemplateImage" title="Background Image">
        <FormFileUpload
          control={control}
          id="fileBadgeTemplateImage"
          name="image"
          label="Upload Background Image"
          extensions={BADGE_FILE_LIMITS.extensions}
          maxSizeMb={BADGE_FILE_LIMITS.imageMaxSizeMb}
          preview={chosenImageUrl ? <Avatar name="Chosen Background" src={chosenImageUrl} size="lg" /> : undefined}
          onReject={(message) => { notify.warning(pageTitle, message) }}
        />
      </FormSection>

      <FormActions>
        <Button startIcon={<Icon as={Save} />} id="btnSaveBadgeTemplate" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
        <Button startIcon={<Icon as={Eye} />} id="btnSaveAndPreviewBadgeTemplate" variant="outline" disabled={isSubmitting} onClick={() => { void handleSubmit(onValidPreview, onInvalid)() }}>Save And Preview In New Tab</Button>
        <Button startIcon={<Icon as={X} />} id="btnCancelBadgeTemplate" variant="outline" onClick={guard.requestLeave} disabled={isSubmitting}>Cancel</Button>
      </FormActions>
      <ConfirmDialog id="dlgDiscardBadgeTemplate" {...guard.dialogProps} />
    </Form>
  )
  //#endregion
}

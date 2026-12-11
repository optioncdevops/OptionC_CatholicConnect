import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRadioGroup, FormRequiredNote, FormSection, FormSpan, FormTextField } from '@app/components/formControls'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreateFormTemplate, useFormTemplate, useUpdateFormTemplate } from '../hooks/useFormTemplates'
import type { FormTemplateDetail, FormTemplateFormValues } from '../types/FormTemplate.types'
import { FORM_TEMPLATE_PATHS, emptyFormTemplate, formTemplateIdFromState, toFormTemplateFormValues, toFormTemplateInput, toFormTemplateUpdateInput } from '../utils/formTemplateUtils'
import { FORM_FIELD_MODE_OPTIONS, QUESTION_HINTS, QUESTION_LIMITS, formTemplateSchema } from '../validators/FormTemplate.validator'
import { QuestionBuilder } from './partials/QuestionBuilder'

/**
 * Add Form Template (`/add-form-template`) and Edit Form Template (`/edit-form-template`, the id in `location.state`): the name, the résumé and cover-letter
 * modes and the questions of an application form the poster's unit can load into its jobs. Save sends the whole template and returns to the list.
 */
export default function FormTemplateFormPage() {
  const { pathname, state } = useLocation()
  const isEdit = pathname === FORM_TEMPLATE_PATHS.edit
  const id = isEdit ? formTemplateIdFromState(state) : undefined
  if (isEdit && id === undefined) return <Navigate to={FORM_TEMPLATE_PATHS.list} replace />
  return <FormTemplateLoader key={`${pathname}-${String(id ?? 0)}`} id={id} />
}

/** Loads the template (edit), then shows the form with it. */
function FormTemplateLoader({ id }: { id: number | undefined }) {
  //#region Hooks
  const existing = useFormTemplate(id)
  //#endregion

  //#region Render
  const pageTitle = id === undefined ? 'Add Form Template' : 'Edit Form Template'
  if (id !== undefined && existing.isLoading) return <PageSpinner />
  if (id !== undefined && (existing.error || !existing.data)) return <Alert tone="danger" title={pageTitle}>{errorMessage(existing.error)}</Alert>
  return <FormTemplateForm template={existing.data} pageTitle={pageTitle} />
}

interface FormTemplateFormProps {
  /** The saved template, or `undefined` on the add page. */
  template: FormTemplateDetail | undefined
  pageTitle: string
}

/** The template form: details and the question builder in one card; Save, then back to the list. */
function FormTemplateForm({ template, pageTitle }: FormTemplateFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const create = useCreateFormTemplate()
  const update = useUpdateFormTemplate()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const values = useMemo(() => (template ? toFormTemplateFormValues(template) : undefined), [template])
  const { control, handleSubmit, reset, formState: { isSubmitting, isDirty } } = useForm<FormTemplateFormValues>({
    resolver: zodResolver(formTemplateSchema), defaultValues: emptyFormTemplate(), values,
  })
  //#endregion

  //#region Handlers
  const goToList = () => { void navigate(FORM_TEMPLATE_PATHS.list) }

  const handleValid = async (v: FormTemplateFormValues) => {
    setFormError(undefined)
    try {
      const result = template === undefined ? await create.mutateAsync(toFormTemplateInput(v)) : await update.mutateAsync(toFormTemplateUpdateInput(template.id, v))
      notify.result(pageTitle, result)
      reset(v)
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<FormTemplateFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Form id="formFormTemplate" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionFormTemplate" title="Template Details">
          <FormGrid cols={3}>
            <FormSpan span={2}>
              <FormTextField control={control} id="txtFormTemplateName" name="name" label="Template Name" hint={QUESTION_HINTS.templateName} required autoFocus placeholder="Enter template name" maxLength={QUESTION_LIMITS.templateName} />
            </FormSpan>
            <FormRadioGroup control={control} id="rdoFormTemplateResumeMode" name="resumeMode" legend="Résumé" required inline options={FORM_FIELD_MODE_OPTIONS} />
            <FormRadioGroup control={control} id="rdoFormTemplateCoverLetterMode" name="coverLetterMode" legend="Cover Letter" required inline options={FORM_FIELD_MODE_OPTIONS} />
          </FormGrid>
          <QuestionBuilder control={control} locked={false} disabled={isSubmitting} />
        </FormSection>
        <FormActions>
          <Button startIcon={<Icon as={Save} />} id="btnSaveFormTemplate" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelFormTemplate" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}

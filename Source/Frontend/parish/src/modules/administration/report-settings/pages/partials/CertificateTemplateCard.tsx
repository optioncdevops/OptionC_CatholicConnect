import { useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormImageChoiceGroup, FormSection } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useSaveCertificateTemplate } from '../../hooks/useReportSettings'
import type { CertificateTemplate, CertificateTemplateFormValues, SacramentSection } from '../../types/ReportSetting.types'
import { selectedTemplateId, toTemplateOptions } from '../../utils/reportSettingUtils'
import { certificateTemplateSchema } from '../../validators/ReportSetting.validator'

/** The props of one sacrament card: the page title for the toast, the sacrament, its templates and whether the role may only read. */
export interface CertificateTemplateCardProps {
  pageTitle: string
  section: SacramentSection
  templates: CertificateTemplate[]
  readOnly: boolean
}

/**
 * One sacrament on Report Settings: its templates as picture cards (the one the parish prints is marked; a click on a card chooses it) and Save / Cancel. Each card saves on its
 * own, so a change to one sacrament never posts the others. A Read Only role sees the choice and no buttons.
 */
export function CertificateTemplateCard({ pageTitle, section, templates, readOnly }: CertificateTemplateCardProps) {
  //#region Hooks
  const save = useSaveCertificateTemplate()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const current = selectedTemplateId(templates)
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting, isDirty } } = useForm<CertificateTemplateFormValues>({
    resolver: zodResolver(certificateTemplateSchema),
    defaultValues: { templateId: current },
    values: { templateId: current },
  })
  //#endregion

  //#region Handlers
  const handleValid = async (values: CertificateTemplateFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await save.mutateAsync({ sacramentType: section.sacramentType, templateId: toPositiveInt(values.templateId) ?? 0 }))
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<CertificateTemplateFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const handleCancel = () => {
    setFormError(undefined)
    reset({ templateId: current })
  }
  //#endregion

  //#region Render
  return (
    <Form id={`form${section.key}Template`} onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting} readOnly={readOnly}>
      <FormSection id={`section${section.key}Template`} title={section.title}>
        <FormImageChoiceGroup id={`rdo${section.key}Template`} control={control} name="templateId" legend={`${section.title} Template`} options={toTemplateOptions(section, templates)} />
        <Show when={!readOnly}>
          <FormActions variant="inline">
            <Button startIcon={<Icon as={Save} />} id={`btnSave${section.key}Template`} type="submit" variant="primary" loading={isSubmitting} disabled={!isDirty}>Save</Button>
            <Button startIcon={<Icon as={X} />} id={`btnCancel${section.key}Template`} variant="outline" onClick={handleCancel} disabled={isSubmitting || !isDirty}>Cancel</Button>
          </FormActions>
        </Show>
      </FormSection>
    </Form>
  )
  //#endregion
}

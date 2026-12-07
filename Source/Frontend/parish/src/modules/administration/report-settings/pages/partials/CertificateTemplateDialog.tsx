import { useEffect, useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormSelect, FormTextarea, FormTextField } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreateCertificateTemplate, useUpdateCertificateTemplate } from '../../hooks/useReportSettings'
import type { CertificateTemplate, CertificateTemplateCreated, CertificateTemplateDetailsFormValues, CertificateTemplateDialogMode } from '../../types/ReportSetting.types'
import { SACRAMENT_OPTIONS, sourceTemplateOptions, toTemplateCreateInput, toTemplateDetailsFormValues, toTemplateUpdateInput } from '../../utils/reportSettingUtils'
import { CERTIFICATE_TEMPLATE_FIELD_LIMITS, certificateTemplateDetailsSchema } from '../../validators/ReportSetting.validator'

/** The props of the template dialog: what it does, every template the parish can use (the "Template To Copy" choices), the page title and what follows a save. */
export interface CertificateTemplateDialogProps {
  mode: CertificateTemplateDialogMode
  templates: readonly CertificateTemplate[]
  pageTitle: string
  onClose: () => void
  /** Called with the new template after a create (blank or copy), so the page can open it in the designer. */
  onCreated: (created: CertificateTemplateCreated) => void
}

/** The dialog titles of the three modes. */
const DIALOG_TITLES = Object.freeze({ create: 'New Template', copy: 'Copy Template', edit: 'Edit Template' } as const)

/**
 * The New Template, Copy Template and Edit Template dialog of Report Settings. A new template takes a sacrament and starts from a blank certificate or from any template
 * of that sacrament (a built-in layout or one of the parish's own), and is an independent copy: designing it never changes its source. Copy Template starts from the row's
 * template. Edit changes only the name and description of a parish template (its layout is changed in the designer). A refused save stays in the dialog.
 */
export function CertificateTemplateDialog({ mode, templates, pageTitle, onClose, onCreated }: CertificateTemplateDialogProps) {
  //#region Hooks
  const create = useCreateCertificateTemplate()
  const update = useUpdateCertificateTemplate()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const isEdit = mode.kind === 'edit'
  //#endregion

  //#region Form
  const { control, handleSubmit, setValue, formState: { isSubmitting } } = useForm<CertificateTemplateDetailsFormValues>({
    resolver: zodResolver(certificateTemplateDetailsSchema),
    defaultValues: toTemplateDetailsFormValues(mode),
  })
  const sacramentType = useWatch({ control, name: 'sacramentType' })
  const sources = useMemo(() => sourceTemplateOptions(templates, sacramentType), [templates, sacramentType])
  //#endregion

  //#region Effects
  // A new template starts blank again when its sacrament changes: a template of another sacrament cannot be copied.
  useEffect(() => {
    if (mode.kind === 'create') setValue('sourceTemplateId', '')
  }, [sacramentType, mode.kind, setValue])
  //#endregion

  //#region Handlers
  const handleValid = async (values: CertificateTemplateDetailsFormValues) => {
    setFormError(undefined)
    try {
      if (mode.kind === 'edit') {
        notify.result(pageTitle, await update.mutateAsync(toTemplateUpdateInput(mode.template.id, values)))
        onClose()
        return
      }
      const result = await create.mutateAsync(toTemplateCreateInput(values))
      notify.result(pageTitle, result)
      onCreated(result.data)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<CertificateTemplateDetailsFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgCertificateTemplate" open onClose={onClose} title={DIALOG_TITLES[mode.kind]}>
      <Form id="formCertificateTemplate" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
        <FormTextField control={control} id="txtTemplateName" name="name" label="Template Name" placeholder="Enter template name" required autoFocus maxLength={CERTIFICATE_TEMPLATE_FIELD_LIMITS.name} />
        <Show when={!isEdit}>
          <FormSelect control={control} id="ddlTemplateSacrament" name="sacramentType" label="Sacrament" placeholder="Select sacrament" options={SACRAMENT_OPTIONS} required clearable={false} searchable={false} disabled={mode.kind === 'copy'} />
          <FormSelect control={control} id="ddlTemplateSource" name="sourceTemplateId" label="Template To Copy" placeholder="Select template to copy" options={sources} clearable={false} disabled={sacramentType === '' || mode.kind === 'copy'}
            hint="A copy belongs to the parish: designing it never changes the template it was copied from." />
        </Show>
        <FormTextarea control={control} id="txtaTemplateDescription" name="description" label="Description" placeholder="Enter description" rows={3} maxLength={CERTIFICATE_TEMPLATE_FIELD_LIMITS.description} />
        <FormRequiredNote id="txtTemplateRequiredNote" placement="inline" />
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Save} />} id="btnSaveCertificateTemplate" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelCertificateTemplate" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}

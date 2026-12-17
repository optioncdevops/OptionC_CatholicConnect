import { useEffect, useMemo, useState } from 'react'
import { Save, Trash2, Undo2, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormFileDropzone, FormGrid, FormRequiredNote, FormSpan, FormSelect, FormTextarea, FormTextField } from '@app/components/formControls'
import { Show, Stack } from '@app/components/layout'
import { Button, Icon, ImagePreview, Modal } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCertificateTemplateBanner, useCreateCertificateTemplate, useUpdateCertificateTemplate } from '../../hooks/useReportSettings'
import type { CertificateTemplate, CertificateTemplateCreated, CertificateTemplateDetailsFormValues, CertificateTemplateDialogMode } from '../../types/ReportSetting.types'
import { CUSTOM_DESIGN_CAPTION, dialogPictureTemplate, SACRAMENT_OPTIONS, showsBanner, sourceTemplateOptions, templatePreview, toTemplateCreateInput, toTemplateDetailsFormValues, toTemplateUpdateInput } from '../../utils/reportSettingUtils'
import { CERTIFICATE_BANNER_FILE_LIMITS, CERTIFICATE_TEMPLATE_FIELD_LIMITS, certificateTemplateDetailsSchema } from '../../validators/ReportSetting.validator'

/** The props of the template dialog: what it does, every template the diocese can use (the "Template To Copy" choices), the page title and what follows a save. */
export interface CertificateTemplateDialogProps {
  mode: CertificateTemplateDialogMode
  templates: readonly CertificateTemplate[]
  pageTitle: string
  onClose: () => void
  /** Called with the new template after a create (blank or copy), so the page can open it in the designer. */
  onCreated: (created: CertificateTemplateCreated) => void
}

/** The size advice under the banner drop area: the tile frames the picture at 4:3 and shows it whole. */
const BANNER_GUIDANCE = 'Recommended: a picture of the certificate of about 800 x 600 pixels (4:3, landscape); the whole image is shown in the tile.'

/** The dialog titles of the three modes. */
const DIALOG_TITLES = Object.freeze({ create: 'New Template', copy: 'Copy Template', edit: 'Edit Template' } as const)

/**
 * The New Template, Copy Template and Edit Template dialog of Report Settings. A new template takes a sacrament and starts from a blank certificate or from any template
 * of that sacrament (a built-in layout or one of the diocese's own), and is an independent copy: designing it never changes its source. Copy Template
 * starts from the row's template. A copy keeps the source's picture (its banner is copied on the server) unless another banner image is chosen here. Edit changes the
 * name, the description and the banner (a new image, or Remove Banner) of a diocese template; its layout is changed in the designer. A refused save stays in the dialog.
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
  const { control, handleSubmit, setValue, formState: { isSubmitting, isDirty } } = useForm<CertificateTemplateDetailsFormValues>({
    resolver: zodResolver(certificateTemplateDetailsSchema),
    defaultValues: toTemplateDetailsFormValues(mode),
  })
  const [sacramentType, sourceTemplateId, banner, removeBanner] = useWatch({ control, name: ['sacramentType', 'sourceTemplateId', 'banner', 'removeBanner'] })
  const sources = useMemo(() => sourceTemplateOptions(templates, sacramentType), [templates, sacramentType])
  const pictureTemplate = dialogPictureTemplate(mode, templates, sourceTemplateId)
  const savedBanner = useCertificateTemplateBanner(pictureTemplate)
  const savedBannerUrl = useObjectUrl(savedBanner.data)
  const newBannerUrl = useObjectUrl(banner[0])
  const currentPicture = pictureTemplate && showsBanner(pictureTemplate) ? savedBannerUrl : pictureTemplate && templatePreview(pictureTemplate)
  const shownPicture = newBannerUrl ?? (removeBanner ? undefined : currentPicture)
  const canRemoveBanner = mode.kind === 'edit' && mode.template.hasBanner && banner.length === 0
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
    <Modal id="dlgCertificateTemplate" open onClose={onClose} size="xl" title={DIALOG_TITLES[mode.kind]}>
      <Form id="formCertificateTemplate" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
        <FormGrid cols={3}>
          <FormTextField control={control} id="txtTemplateName" name="name" label="Template Name" placeholder="Enter template name" required autoFocus maxLength={CERTIFICATE_TEMPLATE_FIELD_LIMITS.name} />
          <Show when={!isEdit}>
            <FormSelect control={control} id="ddlTemplateSacrament" name="sacramentType" label="Sacrament" placeholder="Select sacrament" options={SACRAMENT_OPTIONS} required clearable={false} searchable={false} disabled={mode.kind === 'copy'} />
            <FormSelect control={control} id="ddlTemplateSource" name="sourceTemplateId" label="Template To Copy" placeholder="Select template to copy" options={sources} clearable={false} disabled={sacramentType === '' || mode.kind === 'copy'}
              hint="A copy belongs to the diocese: designing it never changes the template it was copied from." />
          </Show>
          <FormSpan>
            <FormTextarea control={control} id="txtaTemplateDescription" name="description" label="Description" placeholder="Enter description" rows={3} maxLength={CERTIFICATE_TEMPLATE_FIELD_LIMITS.description} />
          </FormSpan>
          <ImagePreview id="imgTemplatePicture" src={shownPicture} alt={pictureTemplate?.name ?? 'Template'} caption={banner[0]?.name ?? (shownPicture ? 'Current Picture' : pictureTemplate?.isCustom ? CUSTOM_DESIGN_CAPTION : 'No Picture')} fit="contain" loading={savedBanner.isLoading} />
          <FormSpan span={2}>
            <Stack gap={3}>
              <FormFileDropzone control={control} id="fileTemplateBanner" name="banner" label="Banner Image" extensions={CERTIFICATE_BANNER_FILE_LIMITS.extensions} maxSizeMb={CERTIFICATE_BANNER_FILE_LIMITS.maxSizeMb}
                hint={`${mode.kind === 'edit' ? 'A PNG or JPEG image of at most 1 MB replaces the current picture of the template.' : 'A PNG or JPEG image of at most 1 MB; without one, a copy keeps the picture of the template it is copied from.'} ${BANNER_GUIDANCE}`} />
              <Show when={canRemoveBanner}>
                <Button startIcon={<Icon as={removeBanner ? Undo2 : Trash2} />} id="btnRemoveTemplateBanner" variant="outline" onClick={() => { setValue('removeBanner', !removeBanner, { shouldDirty: true }) }}>{removeBanner ? 'Keep Banner' : 'Remove Banner'}</Button>
              </Show>
            </Stack>
          </FormSpan>
        </FormGrid>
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

import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormFileDropzone, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, Button, Icon, ImagePreview } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useAddCustomTemplate } from '../hooks/useReportSettings'
import type { CustomCertificateTemplateFormValues } from '../types/ReportSetting.types'
import { SACRAMENT_OPTIONS, emptyCustomTemplate, routeSacramentOf, toCustomTemplateInput } from '../utils/reportSettingUtils'
import { CERTIFICATE_TEMPLATE_FIELD_LIMITS, CERTIFICATE_TEMPLATE_FILE_LIMITS, customCertificateTemplateSchema } from '../validators/ReportSetting.validator'

const PAGE_TITLE = 'Certificate Template Details'

/**
 * Add Template (`/add-certificate-template`, from Report Settings): a custom certificate template of the parish for one sacrament (the tab it was opened
 * from, in `location.state`): its name, description and preview image. The image is required: it is the picture of the template's tile on Report Settings,
 * and the chosen file is previewed beside the upload. Cancel and a saved form return to Report Settings.
 */
export default function CertificateTemplateFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state } = useLocation()
  const access = useFeatureAccess('/report-settings')
  const add = useAddCustomTemplate()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const defaults = useMemo(() => emptyCustomTemplate(routeSacramentOf(state)), [state])
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<CustomCertificateTemplateFormValues>({ resolver: zodResolver(customCertificateTemplateSchema), defaultValues: defaults })
  const image = useWatch({ control, name: 'image' })
  const previewUrl = useObjectUrl(image[0])
  //#endregion

  //#region Functions
  const goToList = () => { void navigate('/report-settings') }
  //#endregion

  //#region Handlers
  const handleValid = async (values: CustomCertificateTemplateFormValues) => {
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await add.mutateAsync(toCustomTemplateInput(values)))
      goToList()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<CustomCertificateTemplateFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  if (!access.canWrite) return <Alert tone="warning" title={PAGE_TITLE}>Your Role Can Only View Report Settings.</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form id="formCertificateTemplate" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={PAGE_TITLE} dirty={isDirty} submitting={isSubmitting}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionCertificateTemplate" title="Template">
          <FormGrid>
            <FormSelect control={control} id="ddlTemplateSacrament" name="sacramentType" label="Certificate" required placeholder="Select certificate" options={[...SACRAMENT_OPTIONS]} clearable={false} />
            <FormTextField control={control} id="txtTemplateName" name="name" label="Template Name" required autoFocus placeholder="Enter template name" maxLength={CERTIFICATE_TEMPLATE_FIELD_LIMITS.name} />
            <FormSpan>
              <FormTextarea control={control} id="txtaTemplateDescription" name="description" label="Description" placeholder="Enter description" rows={3} maxLength={CERTIFICATE_TEMPLATE_FIELD_LIMITS.description} showCount />
            </FormSpan>
            <FormSpan>
              <FormFileDropzone
                control={control}
                id="fileTemplateImage"
                name="image"
                label="Template Image"
                required
                hint="A PNG or JPEG picture of the certificate, shown on the template tile."
                extensions={CERTIFICATE_TEMPLATE_FILE_LIMITS.extensions}
                maxSizeMb={CERTIFICATE_TEMPLATE_FILE_LIMITS.maxSizeMb}
                onReject={(message) => { notify.warning(PAGE_TITLE, message) }}
                preview={<ImagePreview id="imgTemplatePreview" src={previewUrl} alt="Template Image" caption={image[0]?.name ?? 'No Image Chosen'} aspect="thumb" fit="contain" />}
              />
            </FormSpan>
          </FormGrid>
        </FormSection>
        <FormActions>
          <Button startIcon={<Icon as={Save} />} id="btnSaveTemplate" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelTemplate" variant="outline" onClick={goToList} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}

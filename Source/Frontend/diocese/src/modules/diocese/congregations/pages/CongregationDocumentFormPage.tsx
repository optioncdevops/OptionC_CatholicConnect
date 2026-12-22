import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Upload, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { FileDropzone, Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormTextField, QuickAddButton } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useRecordWriteAccess } from '../hooks/useCongregationApprovals'
import { useCongregationDocumentTypes, useCongregationHouseOptions, useUploadCongregationDocument } from '../hooks/useCongregationDetails'
import type { CongregationDocumentFormValues } from '../types/Congregation.types'
import {
  EMPTY_DOCUMENT,
  congregationRecordRoute,
  isPortalManagedForm,
  recordReturnTarget,
  recordStateFromLocation,
  toDocumentInput,
  toLookupOptions,
  type CongregationKindConfig,
  type CongregationRecordState,
} from '../utils/congregationUtils'
import { CONGREGATION_DETAIL_LIMITS, CONGREGATION_DOCUMENT_FILE_LIMITS, congregationDocumentSchema, validateCongregationDocument } from '../validators/Congregation.validator'
import { HouseQuickAddModal } from './partials/HouseQuickAddModal'

const PAGE_TITLE = 'Upload Document'

/**
 * Upload Document: type, title, the house it is about (a bishop's consent), the document date, the valid-to date and one PDF, JPEG or PNG file of at most 5 MB, checked in the
 * browser before it is sent and again by the server (extension and first bytes). Save and Cancel return to the Documents tab of Congregation Details.
 */
function DocumentUploadForm({ kind, target }: { kind: CongregationKindConfig; target: CongregationRecordState }) {
  //#region Hooks
  const navigate = useNavigate()
  const canWrite = useRecordWriteAccess(kind, target.presenceId, isPortalManagedForm('document'))
  const canWriteHouses = useRecordWriteAccess(kind, target.presenceId, isPortalManagedForm('house'))
  const upload = useUploadCongregationDocument(kind)
  const types = useCongregationDocumentTypes(kind)
  const houses = useCongregationHouseOptions(kind, target.presenceId)
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [file, setFile] = useState<File>()
  const [houseAddOpen, setHouseAddOpen] = useState(false)
  //#endregion

  //#region Form
  const { control, handleSubmit, setValue, formState: { isDirty, isSubmitting } } = useForm<CongregationDocumentFormValues>({ mode: 'onChange', resolver: zodResolver(congregationDocumentSchema), defaultValues: EMPTY_DOCUMENT })
  //#endregion

  //#region Functions
  const goBack = () => {
    const back = recordReturnTarget(kind, 'document', target)
    void navigate(back.path, { state: back.state })
  }
  //#endregion

  //#region Handlers
  const handleValid = async (values: CongregationDocumentFormValues) => {
    const problem = validateCongregationDocument(file)
    if (problem || !file) { notify.error(PAGE_TITLE, problem ?? ''); return }
    setFormError(undefined)
    try {
      notify.result(PAGE_TITLE, await upload.mutateAsync(toDocumentInput(target.presenceId, values, file)))
      goBack()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<CongregationDocumentFormValues>) => {
    notify.error(PAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const handleFiles = (files: File[]) => {
    const chosen = files[0]
    const problem = chosen ? validateCongregationDocument(chosen) : undefined
    if (problem) { notify.error(PAGE_TITLE, problem); return }
    setFile(chosen)
  }

  // The quick-added house is in the refreshed options already: select it and close the dialog.
  const houseAdded = (houseId: number) => {
    setValue('houseId', idToText(houseId), { shouldValidate: true, shouldDirty: true })
    setHouseAddOpen(false)
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Form
        id={`formUpload${kind.label}Document`}
        onSubmit={(e) => { void submit(e) }}
        error={formError}
        errorTitle={PAGE_TITLE}
        dirty={isDirty || file !== undefined}
        submitting={isSubmitting}
        readOnly={!canWrite}
      >
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionDocument" title="Document">
          <FormGrid cols={3}>
            <FormSelect id="ddlDocumentType" control={control} name="documentTypeId" label="Document Type" required placeholder="Select document type" options={toLookupOptions(types.data ?? [])} loading={types.isFetching} />
            <FormTextField id="txtDocumentTitle" control={control} name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={CONGREGATION_DETAIL_LIMITS.documentTitle} />
            <FormSelect id="ddlDocumentHouse" control={control} name="houseId" label="House" placeholder="Select house" clearable options={toLookupOptions(houses.data?.houses ?? [])} loading={houses.isFetching}
              actionButton={canWrite && canWriteHouses ? <QuickAddButton id="ibtnAddDocumentHouse" label="Add House" onClick={() => { setHouseAddOpen(true) }} disabled={isSubmitting} /> : undefined} />
            <FormTextField id="dtpDocumentDate" control={control} name="documentDate" label="Document Date" type="date" explainYearRange placeholder="Select document date" />
            <FormTextField id="dtpDocumentValidTo" control={control} name="validTo" label="Valid To" type="date" explainYearRange placeholder="Select valid to" />
          </FormGrid>
          <FileDropzone
            id="fileCongregationDocument"
            label="File"
            required
            value={file ? [file] : []}
            onChange={handleFiles}
            extensions={CONGREGATION_DOCUMENT_FILE_LIMITS.extensions}
            maxSizeMb={CONGREGATION_DOCUMENT_FILE_LIMITS.maxSizeMb}
            onReject={(message) => { notify.error(PAGE_TITLE, message) }}
          />
        </FormSection>

        <FormActions>
          <Show when={canWrite}>
            <Button id={`btnSave${kind.label}Document`} type="submit" variant="primary" startIcon={<Icon as={Upload} />} loading={isSubmitting}>Save</Button>
          </Show>
          <Button id={`btnCancel${kind.label}Document`} variant="outline" startIcon={<Icon as={X} />} onClick={goBack}>Cancel</Button>
        </FormActions>
      </Form>
      <Show when={houseAddOpen}>
        <HouseQuickAddModal kind={kind} presenceId={target.presenceId} pageTitle={PAGE_TITLE} onSaved={houseAdded} onClose={() => { setHouseAddOpen(false) }} />
      </Show>
    </Stack>
  )
  //#endregion
}

/** The page of `/add-religious-men-congregation-document` and `/add-religious-women-congregation-document`: the type from the route, the presence id from `location.state`. */
export default function CongregationDocumentFormPage() {
  const location = useLocation()
  const route = congregationRecordRoute(location.pathname, 'document')
  const target = recordStateFromLocation(location.state)
  if (!route) return <Navigate to="/" replace />
  if (!target) return <Navigate to={route.kind.path} replace />
  return <DocumentUploadForm key={`${route.kind.key}-${String(target.presenceId)}`} kind={route.kind} target={{ presenceId: target.presenceId }} />
}

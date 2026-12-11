import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { FileDropzone, Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea, InputField } from '@app/components/formControls'
import { PORTAL_PATHS } from '@app/components/layout/nav'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useDocumentRow, useDocumentTypes, useUpdateDocument, useUploadDocument } from '../hooks/useDocuments'
import type { InstitutionDocumentDetail, InstitutionDocumentFormValues } from '../types/Document.types'
import { DOCUMENT_PATHS, documentStateFromLocation, emptyDocument, toDocumentFieldsInput, toDocumentFormValues, toTypeOptions } from '../utils/documentUtils'
import { DOCUMENT_FIELD_LIMITS, DOCUMENT_FILE_LIMITS, documentSchema, validateDocumentFile } from '../validators/Document.validator'

interface DocumentFormProps {
  /** The document to edit; undefined for an upload. */
  row?: InstitutionDocumentDetail
}

/**
 * The fields of Upload Document / Edit Document: type, title, issue and expiry dates, notes, and for an upload one PDF, JPEG or PNG file of at most 5 MB (checked in the
 * browser and again by the server, extension and first bytes). An edit does not replace the file: delete the document and upload it again. Save and Cancel return to the list.
 */
function DocumentForm({ row }: DocumentFormProps) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(PORTAL_PATHS.documents)
  const types = useDocumentTypes()
  const upload = useUploadDocument()
  const update = useUpdateDocument()
  //#endregion

  //#region States
  const pageTitle = row ? 'Edit Document' : 'Upload Document'
  const [formError, setFormError] = useState<string>()
  const [file, setFile] = useState<File>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isDirty, isSubmitting } } = useForm<InstitutionDocumentFormValues>({ resolver: zodResolver(documentSchema), defaultValues: row ? toDocumentFormValues(row) : emptyDocument() })
  const typeOptions = useMemo(() => toTypeOptions(types.data ?? []), [types.data])
  //#endregion

  //#region Functions
  const goBack = () => { void navigate(DOCUMENT_PATHS.list) }
  //#endregion

  //#region Handlers
  const handleValid = async (values: InstitutionDocumentFormValues) => {
    const fields = toDocumentFieldsInput(values)
    const problem = row ? undefined : validateDocumentFile(file)
    if (problem) { notify.error(pageTitle, problem); return }
    setFormError(undefined)
    try {
      if (row) notify.result(pageTitle, await update.mutateAsync({ ...fields, id: row.id }))
      else if (file) notify.result(pageTitle, await upload.mutateAsync({ ...fields, file }))
      goBack()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<InstitutionDocumentFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }

  const handleFiles = (files: File[]) => {
    const chosen = files[0]
    const problem = chosen ? validateDocumentFile(chosen) : undefined
    if (problem) { notify.error(pageTitle, problem); return }
    setFile(chosen)
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={pageTitle} />
      <Form id="formDocument" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty || file !== undefined} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <FormSection id="sectionDocument" title="Document">
          <FormGrid cols={3}>
            <FormSelect id="ddlDocumentType" control={control} name="documentTypeId" label="Document Type" required placeholder="Select document type" searchable={false} options={typeOptions} loading={types.isFetching} />
            <FormTextField id="txtDocumentTitle" control={control} name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={DOCUMENT_FIELD_LIMITS.title} />
            <FormTextField id="dtpIssuedOn" control={control} name="documentDate" label="Issued On" type="date" placeholder="Select issued on" />
            <FormTextField id="dtpExpiresOn" control={control} name="validTo" label="Expires On" type="date" placeholder="Select expires on" />
            <FormSpan>
              <FormTextarea id="txtaDocumentNotes" control={control} name="notes" label="Notes" placeholder="Enter notes" rows={3} maxLength={DOCUMENT_FIELD_LIMITS.notes} />
            </FormSpan>
          </FormGrid>
          <Show when={row}>
            <InputField id="txtDocumentFile" label="File" value={row?.originalFileName ?? ''} readOnly disabled placeholder="Enter file" helperText="The file cannot be replaced: delete the document and upload it again." />
          </Show>
          <Show when={!row}>
            <FileDropzone
              id="fileDocument"
              label="File"
              required
              value={file ? [file] : []}
              onChange={handleFiles}
              extensions={DOCUMENT_FILE_LIMITS.extensions}
              maxSizeMb={DOCUMENT_FILE_LIMITS.maxSizeMb}
              onReject={(message) => { notify.error(pageTitle, message) }}
            />
          </Show>
        </FormSection>
        <FormActions>
          <Show when={access.canWrite}>
            <Button id="btnSaveDocument" type="submit" variant="primary" startIcon={<Icon as={Save} />} loading={isSubmitting}>Save</Button>
          </Show>
          <Button id="btnCancelDocument" variant="outline" startIcon={<Icon as={X} />} onClick={goBack} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Stack>
  )
  //#endregion
}

/** `/add-document` (no state) and `/edit-document` (the id in `location.state`); an edit reads the document from the API first. */
export default function DocumentFormPage() {
  //#region Hooks
  const location = useLocation()
  const target = location.pathname === DOCUMENT_PATHS.edit ? documentStateFromLocation(location.state) : undefined
  const existing = useDocumentRow(target?.id)
  //#endregion

  //#region Render
  if (location.pathname === DOCUMENT_PATHS.edit && !target) return <Alert tone="danger" title="Edit Document">Open a document from the Documents list.</Alert>
  if (target && existing.isLoading) return <PageSpinner />
  if (target && (existing.error || !existing.data)) return <Alert tone="danger" title="Edit Document">{errorMessage(existing.error)}</Alert>
  return <DocumentForm key={String(target?.id ?? 0)} row={existing.data} />
  //#endregion
}

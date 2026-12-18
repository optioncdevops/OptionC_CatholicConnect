import { useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Download, Eye, Save, X } from '@app/components/icons/fontAwesome'
import { useForm, useWatch, type FieldErrors } from 'react-hook-form'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormFileDropzone, FormGrid, FormRequiredNote, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { Fact, PageHeader, PagePanel, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { todayIsoDate } from '@app/utilities/dateFormat'
import { downloadBlob } from '@app/utilities/downloadFile'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { FilePreviewModal } from '../components/FilePreviewModal'
import { useDownloadLibraryFile, useFileLibraryDetails, useSaveLibraryFile } from '../hooks/useFileLibrary'
import type { FileLibraryFormValues } from '../types/FileLibrary.types'
import { FILE_LIBRARY_PATHS, FILE_LIBRARY_TITLE, emptyFileLibraryForm, fileIdFromState, toFileSaveInput } from '../utils/fileLibraryUtils'
import { FILE_LIBRARY_FIELD_LIMITS, FILE_LIBRARY_FILE_LIMITS, fileLibrarySchema, isPreviewableImage } from '../validators/FileLibrary.validator'

/**
 * Add (`/add-file`) and edit (`/edit-file`, the id in `location.state`) a file of the library (legacy "New File Upload" / "File Details"):
 * the file (an add only: the legacy save cannot replace a stored file, so an edit shows it with a preview), the title, the description,
 * the dates it is offered, the target schools and audience and whether it is available. The file travels as multipart/form-data.
 */
export default function FileLibraryFormPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const isEdit = location.pathname === FILE_LIBRARY_PATHS.edit
  const id = isEdit ? fileIdFromState(location.state) : undefined
  const access = useFeatureAccess(FILE_LIBRARY_PATHS.list)
  const details = useFileLibraryDetails(id)
  const save = useSaveLibraryFile()
  const download = useDownloadLibraryFile()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [previewOpen, setPreviewOpen] = useState(false)
  //#endregion

  //#region Form
  const today = todayIsoDate()
  const savedStartDate = isEdit ? details.data?.values.startDate ?? '' : ''
  const schema = useMemo(() => fileLibrarySchema(!isEdit, today, savedStartDate), [isEdit, today, savedStartDate])
  const { control, handleSubmit, formState: { isSubmitting, isDirty } } = useForm<FileLibraryFormValues>({
    resolver: zodResolver(schema),
    defaultValues: emptyFileLibraryForm(),
    values: details.data ? details.data.values : undefined,
  })
  const startDate = useWatch({ control, name: 'startDate' })
  //#endregion

  //#region Handlers
  const handleValid = async (values: FileLibraryFormValues) => {
    setFormError(undefined)
    try {
      notify.result(FILE_LIBRARY_TITLE, await save.mutateAsync(toFileSaveInput(values, id)))
      void navigate(FILE_LIBRARY_PATHS.list)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<FileLibraryFormValues>) => {
    notify.error(FILE_LIBRARY_TITLE, collectFieldErrorMessages(errors))
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (isEdit && id === undefined) return <Navigate to={FILE_LIBRARY_PATHS.list} replace />
  if (details.isLoading) return <PageSpinner />
  if (details.error) return <Alert tone="danger" title={FILE_LIBRARY_TITLE}>{errorMessage(details.error)}</Alert>
  if (isEdit && details.data && !details.data.file) return <Navigate to={FILE_LIBRARY_PATHS.list} replace />
  const file = details.data?.file

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={FILE_LIBRARY_TITLE} />
      <Form id="formLibraryFile" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={FILE_LIBRARY_TITLE} dirty={isDirty} submitting={isSubmitting} readOnly={!access.canWrite}>
        <FormRequiredNote id="txtRequiredNote" />
        <PagePanel>
          <FormGrid cols={3}>
            <FormTextField id="txtFileTitle" control={control} name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={FILE_LIBRARY_FIELD_LIMITS.title} />
            <FormTextField id="dtpFileStartDate" control={control} name="startDate" label="Start Date" type="date" required placeholder="Select start date" min={savedStartDate !== '' && savedStartDate < today ? savedStartDate : today} />
            <FormTextField id="dtpFileEndDate" control={control} name="endDate" label="End Date" type="date" required placeholder="Select end date" min={startDate || today} />
            <FormSelect id="ddlTargetSchools" control={control} name="targetSchools" label="Target Schools" required searchable={false} clearable={false} placeholder="Select target schools" options={details.data?.schoolOptions ?? []} />
            <FormSelect id="ddlTargetAudience" control={control} name="targetAudience" label="Target Audience" required searchable={false} clearable={false} placeholder="Select target audience" options={details.data?.audienceOptions ?? []} />
            <FormCheckbox fieldAligned id="chkFileIsAvailable" control={control} name="isAvailable" label="Is Available" />
            <FormSpan>
              {file ? (
                <Stack gap={2}>
                  <Row gap={4} align="end" wrap>
                    <Fact id="factStoredFile" label="File" value={file.fileName} />
                    {/* An image opens in the preview dialog; any other file (PDF, Word, Excel) is saved at once, since the app cannot show it. */}
                    {isPreviewableImage(file.fileName)
                      ? <Button id="btnPreviewFile" variant="outline" size="sm" startIcon={<Icon as={Eye} />} onClick={() => { setPreviewOpen(true) }}>Preview</Button>
                      : <Button id="btnDownloadFile" variant="outline" size="sm" startIcon={<Icon as={Download} />} loading={download.isPending} onClick={() => { download.mutate(file.fileName, { onSuccess: (blob) => { downloadBlob(blob, file.fileName) }, onError: (e) => { notify.failure(FILE_LIBRARY_TITLE, e) } }) }}>Download</Button>}
                  </Row>
                  <Text id="txtStoredFileHint" tone="muted">The stored file cannot be replaced. To change it, delete this file and add it again.</Text>
                </Stack>
              ) : (
                <FormFileDropzone
                  id="fileLibraryFile"
                  control={control}
                  name="files"
                  label="File"
                  required
                  extensions={FILE_LIBRARY_FILE_LIMITS.extensions}
                  maxSizeMb={FILE_LIBRARY_FILE_LIMITS.maxSizeMb}
                  onReject={(message) => { notify.error(FILE_LIBRARY_TITLE, message) }}
                />
              )}
            </FormSpan>
            <FormSpan>
              <FormTextarea id="txtaFileDescription" control={control} name="description" label="Description" placeholder="Enter description" rows={3} maxLength={FILE_LIBRARY_FIELD_LIMITS.description} showCount />
            </FormSpan>
          </FormGrid>
        </PagePanel>

        <FormActions>
          <Show when={access.canWrite}>
            <Button startIcon={<Icon as={Save} />} id="btnSaveFile" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          </Show>
          <Button startIcon={<Icon as={X} />} id="btnCancelFile" variant="outline" onClick={() => { void navigate(FILE_LIBRARY_PATHS.list) }}>Cancel</Button>
        </FormActions>
      </Form>
      <FilePreviewModal file={previewOpen && file ? { title: file.title, fileName: file.fileName } : null} pageTitle={FILE_LIBRARY_TITLE} onClose={() => { setPreviewOpen(false) }} />
    </Stack>
  )
  //#endregion
}

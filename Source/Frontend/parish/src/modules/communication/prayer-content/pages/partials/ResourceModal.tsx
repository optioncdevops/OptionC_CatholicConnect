import { useState } from 'react'
import { Save, Trash2, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { FileDropzone, Form, FormActions, FormGrid, FormRequiredNote, FormSelect, FormTextField, FormSpan } from '@app/components/formControls'
import { Row, Show, Text } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useRemoveResourceFile, useSaveResource, useUploadResourceFile } from '../../hooks/usePrayerContent'
import type { ResourceFormValues, ResourceRow } from '../../types/PrayerContent.types'
import { RESOURCE_KIND_OPTIONS, emptyResource, toResourceFormValues, toResourceInput } from '../../utils/prayerContentUtils'
import { PRAYER_CONTENT_FIELD_LIMITS, resourceSchema } from '../../validators/PrayerContent.validator'

/** The file types of a resource file, as the API accepts them. */
const RESOURCE_FILE_EXTENSIONS: readonly string[] = ['pdf', 'png', 'jpg', 'jpeg']

interface ResourceModalProps {
  pageTitle: string
  /** The resource to edit; none adds a new one. */
  row: ResourceRow | null
  onClose: () => void
}

/** The Add and Edit dialog of a resource. A refused save stays in the dialog. */
export function ResourceModal({ pageTitle, row, onClose }: ResourceModalProps) {
  //#region Hooks
  const save = useSaveResource()
  const upload = useUploadResourceFile()
  const removeFile = useRemoveResourceFile()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [queued, setQueued] = useState<File[]>([])
  const [fileName, setFileName] = useState(row?.hasFile ? row.fileName : '')
  const [savedId, setSavedId] = useState<number>()
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<ResourceFormValues>({
    resolver: zodResolver(resourceSchema),
    defaultValues: row ? toResourceFormValues(row) : emptyResource(),
  })
  //#endregion

  //#region Handlers
  const handleValid = async (v: ResourceFormValues) => {
    setFormError(undefined)
    try {
      let id = row?.id ?? savedId
      if (id === undefined) {
        const saved = await save.mutateAsync(toResourceInput(0, v))
        id = saved.data ?? 0
        setSavedId(id)
        notify.result(pageTitle, saved)
      } else {
        notify.result(pageTitle, await save.mutateAsync(toResourceInput(id, v)))
      }
      const file = queued[0]
      if (file && id > 0) await upload.mutateAsync({ id, file })
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleRemoveFile = () => {
    if (!row) return
    removeFile.mutate(row.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setFileName('') },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const handleInvalid = (errors: FieldErrors<ResourceFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Modal id="dlgResource" open onClose={onClose} title={row ? 'Edit Resource' : 'Add Resource'} size="lg">
      <Form id="formResource" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} submitting={isSubmitting}>
        <FormRequiredNote id="txtResourceRequiredNote" placement="inline" />
        <FormGrid cols={2}>
          <FormSelect control={control} id="ddlResourceKind" name="kind" label="Kind" required placeholder="Select kind" options={RESOURCE_KIND_OPTIONS} searchable={false} clearable={false} />
          <FormTextField control={control} id="txtResourceSortOrder" name="sortOrder" label="Sort Order" placeholder="Enter sort order" />
          <FormSpan span="full">
            <FormTextField control={control} id="txtResourceTitle" name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={PRAYER_CONTENT_FIELD_LIMITS.resourceTitle} />
          </FormSpan>
          <FormSpan span="full">
            <FormTextField control={control} id="txtResourceDescription" name="description" label="Description" placeholder="Enter description" maxLength={PRAYER_CONTENT_FIELD_LIMITS.resourceDescription} />
          </FormSpan>
          <FormSpan span="full">
            <FormTextField control={control} id="txtResourceUrl" name="url" label="Link" placeholder="Enter link" maxLength={PRAYER_CONTENT_FIELD_LIMITS.resourceUrl} />
          </FormSpan>
          <FormSpan span="full">
            <Show when={fileName !== ''}>
              <Row gap={3} wrap align="center">
                <Text id="txtResourceFileName" as="span">{`Current file: ${fileName}`}</Text>
                <Button id="btnRemoveResourceFile" size="sm" variant="outline" startIcon={<Icon as={Trash2} />} loading={removeFile.isPending} onClick={handleRemoveFile}>Remove File</Button>
              </Row>
            </Show>
            <FileDropzone
              id="fileResource"
              label={fileName === '' ? 'File' : 'Replace File'}
              hint="A PDF or a picture (PNG or JPG) of at most 10 MB. Members open it in a window; without a file the link opens in a new tab."
              value={queued}
              onChange={setQueued}
              extensions={RESOURCE_FILE_EXTENSIONS}
              maxSizeMb={10}
              onReject={(message) => { notify.warning(pageTitle, message) }}
            />
          </FormSpan>
        </FormGrid>
        <FormActions variant="inline">
          <Button startIcon={<Icon as={Save} />} id="btnSaveResource" type="submit" variant="primary" loading={isSubmitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id="btnCancelResource" variant="outline" onClick={onClose} disabled={isSubmitting}>Cancel</Button>
        </FormActions>
      </Form>
    </Modal>
  )
  //#endregion
}

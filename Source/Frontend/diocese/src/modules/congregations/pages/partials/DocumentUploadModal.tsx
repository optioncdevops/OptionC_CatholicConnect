import { useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { Upload, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { FileDropzone, FormSelect, FormTextField } from '@app/components/formControls'
import { notify } from '@app/components/feedback'
import { Stack } from '@app/components/layout'
import { Button, Icon, Modal } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCongregationHouseOptions, useUploadCongregationDocument } from '../../hooks/useCongregationDetails'
import type { CongregationDocumentFormValues, CongregationLookupOption } from '../../types/Congregation.types'
import { EMPTY_DOCUMENT, toDocumentInput, toLookupOptions, type CongregationKindConfig } from '../../utils/congregationUtils'
import { CONGREGATION_DETAIL_LIMITS, CONGREGATION_DOCUMENT_FILE_LIMITS, congregationDocumentSchema, validateCongregationDocument } from '../../validators/Congregation.validator'

export interface DocumentUploadModalProps {
  kind: CongregationKindConfig
  presenceId: number
  documentTypes: readonly CongregationLookupOption[]
  onClose: () => void
}

/**
 * The Upload Document dialog: type, title, the house it is about (a bishop's consent), the document date, the valid-to date and one PDF, JPEG or PNG file of at most 5 MB, checked
 * in the browser before it is sent and again by the server (extension and first bytes). It closes after a successful upload and stays open on a refusal.
 */
export function DocumentUploadModal({ kind, presenceId, documentTypes, onClose }: DocumentUploadModalProps) {
  //#region Hooks
  const upload = useUploadCongregationDocument(kind)
  const houses = useCongregationHouseOptions(kind, presenceId)
  //#endregion

  //#region States
  const [file, setFile] = useState<File>()
  //#endregion

  //#region Form
  const { control, handleSubmit } = useForm<CongregationDocumentFormValues>({ resolver: zodResolver(congregationDocumentSchema), defaultValues: EMPTY_DOCUMENT })
  //#endregion

  //#region Handlers
  const onValid = (values: CongregationDocumentFormValues) => {
    const problem = validateCongregationDocument(file)
    if (problem || !file) { notify.error(kind.title, problem ?? ''); return }
    upload.mutate(toDocumentInput(presenceId, values, file), {
      onSuccess: (result) => { notify.result(kind.title, result); onClose() },
      onError: (e) => { notify.failure(kind.title, e) },
    })
  }

  const onInvalid = (errors: FieldErrors<CongregationDocumentFormValues>) => {
    notify.error(kind.title, collectFieldErrorMessages(errors))
  }

  const handleFiles = (files: File[]) => {
    const chosen = files[0]
    const problem = chosen ? validateCongregationDocument(chosen) : undefined
    if (problem) { notify.error(kind.title, problem); return }
    setFile(chosen)
  }

  const submit = handleSubmit(onValid, onInvalid)
  //#endregion

  //#region Render
  return (
    <Modal
      id={`dlgUpload${kind.label}Document`}
      open
      onClose={onClose}
      title="Upload Document"
      footer={(
        <>
          <Button id={`btnSave${kind.label}Document`} variant="primary" startIcon={<Icon as={Upload} />} loading={upload.isPending} onClick={() => { void submit() }}>Save</Button>
          <Button id={`btnCancel${kind.label}Document`} variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={3}>
        <FormSelect id="ddlDocumentType" control={control} name="documentTypeId" label="Document Type" required placeholder="Select document type" searchable={false} options={toLookupOptions(documentTypes)} />
        <FormTextField id="txtDocumentTitle" control={control} name="title" label="Title" required autoFocus placeholder="Enter title" maxLength={CONGREGATION_DETAIL_LIMITS.documentTitle} />
        <FormSelect id="ddlDocumentHouse" control={control} name="houseId" label="House" placeholder="Select house" clearable options={toLookupOptions(houses.data?.houses ?? [])} loading={houses.isFetching} />
        <FormTextField id="dtpDocumentDate" control={control} name="documentDate" label="Document Date" type="date" placeholder="Select document date" />
        <FormTextField id="dtpDocumentValidTo" control={control} name="validTo" label="Valid To" type="date" placeholder="Select valid to" />
        <FileDropzone
          id="fileCongregationDocument"
          label="File"
          required
          value={file ? [file] : []}
          onChange={handleFiles}
          extensions={CONGREGATION_DOCUMENT_FILE_LIMITS.extensions}
          maxSizeMb={CONGREGATION_DOCUMENT_FILE_LIMITS.maxSizeMb}
          onReject={(message) => { notify.error(kind.title, message) }}
        />
      </Stack>
    </Modal>
  )
  //#endregion
}

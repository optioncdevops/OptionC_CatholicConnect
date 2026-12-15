import { useEffect, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { Ban, CheckCircle2, Eye, MessageSquarePlus, Save, Upload, X } from '@app/components/icons/fontAwesome'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormFileDropzone, FormTextarea } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, Button, Icon, Modal, SecondaryCard } from '@app/components/ui'
import { openDocumentInNewTab } from '@app/utilities/documentFile'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useApplicationDocumentLink, useUpdateChecklist, useUploadDocument } from '../../hooks/useAdmissions'
import type { ApplicationDetail, ChecklistItem, FileValues, ReasonValues } from '../../types/Admissions.types'
import { checklistLabel, checklistTone } from '../../utils/admissionsUtils'
import { ADMISSIONS_FIELD_LIMITS, ADMISSIONS_FILE_LIMITS, APPLICATION_STATUS, ITEM_STATUS, fileSchema, noteSchema } from '../../validators/Admissions.validator'

const TITLE = 'Review Application'

/** The reason an action of a restricted item is refused (no Confidential Documents right). */
const RESTRICTED = 'Requires The Confidential Documents Right.'

/** The note dialog: a note on the row (its status kept), or a waiver (a note is required). */
type NoteMode = { item: ChecklistItem; waive: boolean }

/**
 * The checklist of the application: every paper with its status (Received, Missing, Waived), the file and a note. Mark Received, Upload, Waive (with a
 * note) and Add Note change it; the status of the application follows. A confidential paper is locked without the Confidential Documents right, and every
 * view of it is written to the Audit Log.
 */
export function ChecklistCard({ detail }: { detail: ApplicationDetail }) {
  const { application, items } = detail

  //#region Hooks
  const { mutate: update, isPending: updating } = useUpdateChecklist()
  const { mutate: upload, isPending: uploading } = useUploadDocument()
  const { mutateAsync: loadLink } = useApplicationDocumentLink()
  //#endregion

  //#region States
  const [toUpload, setToUpload] = useState<ChecklistItem | null>(null)
  const [noting, setNoting] = useState<NoteMode | null>(null)
  //#endregion

  //#region Form
  const fileForm = useForm<FileValues>({ resolver: zodResolver(fileSchema), mode: 'onBlur', defaultValues: { files: [] } })
  const noteForm = useForm<ReasonValues>({ resolver: zodResolver(noteSchema), mode: 'onBlur', defaultValues: { reason: '' } })
  const { reset: resetFile } = fileForm
  const { reset: resetNote } = noteForm
  //#endregion

  //#region Effects
  useEffect(() => { if (toUpload) resetFile({ files: [] }) }, [toUpload, resetFile])
  useEffect(() => { if (noting) resetNote({ reason: noting.item.note ?? '' }) }, [noting, resetNote])
  //#endregion

  //#region Handlers
  const closed = application.status === APPLICATION_STATUS.accepted || application.status === APPLICATION_STATUS.returned
  const report = { onSuccess: (result: { statusCode: number; statusMessage: string }) => { notify.result(TITLE, result) }, onError: (e: unknown) => { notify.failure(TITLE, e) } }

  const submitFile = fileForm.handleSubmit((values) => {
    const file = values.files[0]
    if (!toUpload || !file) return
    upload({ itemId: toUpload.id, file }, { ...report, onSuccess: (result) => { report.onSuccess(result); setToUpload(null) } })
  }, (errors) => { notify.error('Upload Document', collectFieldErrorMessages(errors)) })

  const submitNote = noteForm.handleSubmit((values) => {
    if (!noting) return
    const status = noting.waive ? ITEM_STATUS.waived : noting.item.status
    update({ itemId: noting.item.id, status, note: values.reason.trim() }, { ...report, onSuccess: (result) => { report.onSuccess(result); setNoting(null) } })
  }, (errors) => { notify.error(noting?.waive ? 'Waive' : 'Add Note', collectFieldErrorMessages(errors)) })

  const open = (item: ChecklistItem) => {
    const documentId = item.documentId
    if (!documentId) return
    openDocumentInNewTab(async () => (await loadLink(documentId)).data).catch((error: unknown) => { notify.failure(TITLE, error) })
  }
  //#endregion

  //#region Columns
  const locked = (item: ChecklistItem) => item.isConfidential && !application.canSeeRestricted
  // Built on every render (a few rows): each action reads the application of this render.
  const columns: ColumnDef<ChecklistItem>[] = [
    {
      id: 'label',
      header: 'Item',
      accessorKey: 'label',
      cell: ({ row: { original: item } }) => (
        <Stack gap={0}>
          <Row gap={2}>
            <Text weight="semibold">{item.label}</Text>
          </Row>
          <Show when={item.isConfidential}><Text size="xs" tone="muted">{locked(item) ? 'Requires the Confidential Documents right.' : 'Only staff with the Confidential Documents right can see or change this paper.'}</Text></Show>
          <Show when={item.note}><Text size="xs" tone="muted">Note: {item.note}</Text></Show>
        </Stack>
      ),
    },
    { id: 'required', header: 'Required', accessorFn: (item) => (item.isRequired ? 'Yes' : 'No') },
    { id: 'status', header: 'Status', accessorFn: (item) => checklistLabel(item.status), cell: ({ row }) => <Badge tone={checklistTone(row.original.status)} dot>{checklistLabel(row.original.status)}</Badge> },
    { id: 'file', header: 'File', accessorFn: (item) => item.fileName ?? '-', cell: ({ row: { original: item } }) => (locked(item) && item.fileName ? <Text tone="muted">Locked</Text> : <Text mono size="xs">{item.fileName ?? '-'}</Text>) },
    actionsColumn<ChecklistItem>((item) => {
      const refused = locked(item) ? RESTRICTED : closed ? 'This Application Is Closed.' : undefined
      return [
        { key: 'open', id: 'menuItemOpenDocument', label: 'Open', icon: <Icon as={Eye} />, disabled: !item.documentId || locked(item), disabledReason: locked(item) ? RESTRICTED : 'No File Yet.', onSelect: () => { open(item) } },
        { key: 'received', id: 'menuItemMarkReceived', label: 'Mark Received', icon: <Icon as={CheckCircle2} />, disabled: Boolean(refused) || item.status === ITEM_STATUS.received, disabledReason: refused ?? 'Already Received.', onSelect: () => { update({ itemId: item.id, status: ITEM_STATUS.received, note: item.note ?? undefined }, report) } },
        { key: 'upload', id: 'menuItemUploadDocument', label: 'Upload', icon: <Icon as={Upload} />, disabled: Boolean(refused), disabledReason: refused, onSelect: () => { setToUpload(item) } },
        { key: 'waive', id: 'menuItemWaiveDocument', label: 'Waive', icon: <Icon as={Ban} />, disabled: Boolean(refused) || item.status === ITEM_STATUS.waived, disabledReason: refused ?? 'Already Waived.', onSelect: () => { setNoting({ item, waive: true }) } },
        { key: 'note', id: 'menuItemAddNote', label: 'Add Note', icon: <Icon as={MessageSquarePlus} />, disabled: Boolean(refused), disabledReason: refused, onSelect: () => { setNoting({ item, waive: false }) } },
      ]
    }, (item) => item.label, 5),
  ]
  //#endregion

  //#region Render
  return (
    <SecondaryCard id="cardChecklist" title="Checklist" description="Any required item missing: Missing Items. Every required item received or waived: Ready." flush>
      <DataTable id="tblChecklist" columns={columns} data={items} getRowId={(item) => String(item.id)} loading={updating || uploading} searchable={false} columnMenu={false} hidePrint embedded emptyTitle="No Items" />
      <Modal
        id="dlgUploadDocument"
        open={toUpload !== null}
        onClose={() => { setToUpload(null) }}
        title="Upload Document"
        description={toUpload ? `Checklist item: ${toUpload.label}. Once the file is saved, the item is marked Received.` : undefined}
        footer={(
          <>
            <Button id="btnSaveUpload" type="submit" form="formUpload" startIcon={<Icon as={Save} />} loading={uploading}>Save</Button>
            <Button id="btnCancelUpload" variant="outline" startIcon={<Icon as={X} />} disabled={uploading} onClick={() => { setToUpload(null) }}>Cancel</Button>
          </>
        )}
      >
        <Form id="formUpload" onSubmit={(e) => { void submitFile(e) }}>
          <FormFileDropzone control={fileForm.control} id="fileChecklistDocument" name="files" label="File" extensions={ADMISSIONS_FILE_LIMITS.extensions} maxSizeMb={ADMISSIONS_FILE_LIMITS.maxSizeMb} required />
        </Form>
      </Modal>
      <Modal
        id="dlgAddNote"
        open={noting !== null}
        onClose={() => { setNoting(null) }}
        title={`${noting?.waive ? 'Waive' : 'Add Note'} · ${noting?.item.label ?? ''}`}
        description={noting?.waive ? 'A waiver needs a note.' : undefined}
        footer={(
          <>
            <Button id="btnSaveNote" type="submit" form="formNote" startIcon={<Icon as={Save} />} loading={updating}>Save</Button>
            <Button id="btnCancelNote" variant="outline" startIcon={<Icon as={X} />} disabled={updating} onClick={() => { setNoting(null) }}>Cancel</Button>
          </>
        )}
      >
        <Form id="formNote" onSubmit={(e) => { void submitNote(e) }}>
          <FormTextarea control={noteForm.control} id="txtaNote" name="reason" label="Note" placeholder="Enter note" rows={4} maxLength={ADMISSIONS_FIELD_LIMITS.note} showCount required />
        </Form>
      </Modal>
    </SecondaryCard>
  )
  //#endregion
}

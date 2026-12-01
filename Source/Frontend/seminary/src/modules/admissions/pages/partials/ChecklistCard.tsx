import { useEffect, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import type { ColumnDef } from '@tanstack/react-table'
import { Ban, CheckCircle2, Eye, Lock, MessageSquarePlus, Save, Upload, X } from '@app/components/icons/fontAwesome'
import { DataTable, actionsColumn } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { Form, FormTextField, FormTextarea } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, Button, Icon, Modal, PrimaryCard } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useOpenDocument, useUpdateChecklist } from '../../hooks/useAdmissions'
import type { ApplicationDetail, ChecklistItem, FileValues, ReasonValues } from '../../types/Admissions.types'
import { CHECKLIST_TONE } from '../../utils/admissionsUtils'
import { ADMISSIONS_FIELD_LIMITS, fileSchema, noteSchema } from '../../validators/Admissions.validator'

const TITLE = 'Review Application'

/** The reason an action of a restricted item is refused (no Confidential Documents right). */
const RESTRICTED = 'Requires The Confidential Documents Right.'

/**
 * The checklist of the application: every paper with its status (Received, Missing, Waived), the file and a note. Mark Received, Upload (a file name
 * in the prototype), Waive and Add Note change it; the status of the application follows. The psychological report is locked without the Confidential
 * Documents right, and every view of it is written to the Audit Log.
 */
export function ChecklistCard({ application }: { application: ApplicationDetail }) {
  //#region Hooks
  const { mutate: update, isPending: updating } = useUpdateChecklist()
  const { mutate: open } = useOpenDocument()
  //#endregion

  //#region States
  const [uploading, setUploading] = useState<ChecklistItem | null>(null)
  const [noting, setNoting] = useState<ChecklistItem | null>(null)
  //#endregion

  //#region Form
  const fileForm = useForm<FileValues>({ resolver: zodResolver(fileSchema), mode: 'onBlur', defaultValues: { fileName: '' } })
  const noteForm = useForm<ReasonValues>({ resolver: zodResolver(noteSchema), mode: 'onBlur', defaultValues: { reason: '' } })
  const { reset: resetFile } = fileForm
  const { reset: resetNote } = noteForm
  //#endregion

  //#region Effects
  useEffect(() => { if (uploading) resetFile({ fileName: `${uploading.key}.pdf` }) }, [uploading, resetFile])
  useEffect(() => { if (noting) resetNote({ reason: noting.note ?? '' }) }, [noting, resetNote])
  //#endregion

  //#region Handlers
  const closed = application.status === 'Accepted' || application.status === 'Returned'
  const report = { onSuccess: (result: { statusCode: number; statusMessage: string }) => { notify.result(TITLE, result) }, onError: (e: unknown) => { notify.failure(TITLE, e) } }

  const submitFile = fileForm.handleSubmit((values) => {
    if (!uploading) return
    update({ id: application.id, key: uploading.key, change: { fileName: values.fileName.trim() } }, { ...report, onSuccess: (result) => { report.onSuccess(result); setUploading(null) } })
  }, (errors) => { notify.error('Upload Document', collectFieldErrorMessages(errors)) })

  const submitNote = noteForm.handleSubmit((values) => {
    if (!noting) return
    update({ id: application.id, key: noting.key, change: { note: values.reason.trim() } }, { ...report, onSuccess: (result) => { report.onSuccess(result); setNoting(null) } })
  }, (errors) => { notify.error('Add Note', collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Columns
  const locked = (item: ChecklistItem) => item.restricted && !application.canSeeRestricted
  // Built on every render (nine rows): each action reads the application of this render.
  const columns: ColumnDef<ChecklistItem>[] = [
    {
      id: 'label',
      header: 'Item',
      accessorKey: 'label',
      cell: ({ row: { original: item } }) => (
        <Stack gap={0}>
          <Row gap={2}>
            <Text weight="semibold">{item.label}</Text>
            <Show when={item.restricted}><Badge tone="gold"><Icon as={Lock} size="xs" /> Restricted</Badge></Show>
          </Row>
          <Show when={item.restricted && !application.canSeeRestricted}><Text size="xs" tone="muted">Requires the Confidential Documents right.</Text></Show>
          <Show when={item.note}><Text size="xs" tone="muted">Note: {item.note}</Text></Show>
        </Stack>
      ),
    },
    { id: 'required', header: 'Required', accessorFn: (item) => (item.required ? 'Yes' : 'No') },
    { id: 'status', header: 'Status', accessorKey: 'status', cell: ({ row }) => <Badge tone={CHECKLIST_TONE[row.original.status]} dot>{row.original.status}</Badge> },
    { id: 'file', header: 'File', accessorFn: (item) => item.fileName ?? '-', cell: ({ row: { original: item } }) => (locked(item) && item.fileName ? <Text tone="muted">Locked</Text> : <Text mono size="xs">{item.fileName ?? '-'}</Text>) },
    actionsColumn<ChecklistItem>((item) => {
      const refused = locked(item) ? RESTRICTED : closed ? 'This Application Is Closed.' : undefined
      return [
        { key: 'open', id: 'menuItemOpenDocument', label: 'Open', icon: <Icon as={Eye} />, disabled: !item.fileName || locked(item), disabledReason: locked(item) ? RESTRICTED : 'No File Yet.', onSelect: () => { open({ id: application.id, key: item.key }, report) } },
        { key: 'received', id: 'menuItemMarkReceived', label: 'Mark Received', icon: <Icon as={CheckCircle2} />, disabled: Boolean(refused) || item.status === 'Received', disabledReason: refused ?? 'Already Received.', onSelect: () => { update({ id: application.id, key: item.key, change: { status: 'Received' } }, report) } },
        { key: 'upload', id: 'menuItemUploadDocument', label: 'Upload', icon: <Icon as={Upload} />, disabled: Boolean(refused), disabledReason: refused, onSelect: () => { setUploading(item) } },
        { key: 'waive', id: 'menuItemWaiveDocument', label: 'Waive', icon: <Icon as={Ban} />, disabled: Boolean(refused) || item.status === 'Waived', disabledReason: refused ?? 'Already Waived.', onSelect: () => { update({ id: application.id, key: item.key, change: { status: 'Waived' } }, report) } },
        { key: 'note', id: 'menuItemAddNote', label: 'Add Note', icon: <Icon as={MessageSquarePlus} />, disabled: Boolean(refused), disabledReason: refused, onSelect: () => { setNoting(item) } },
      ]
    }, (item) => item.label, 5),
  ]
  //#endregion

  //#region Render
  return (
    <PrimaryCard id="cardChecklist" title="Checklist" description="Any required item missing: Missing Items. Every required item received or waived: Ready." flush>
      <DataTable id="tblChecklist" columns={columns} data={application.checklist} getRowId={(item) => item.key} loading={updating} searchable={false} columnMenu={false} hidePrint embedded emptyTitle="No Items" />
      <Modal
        id="dlgUploadDocument"
        open={uploading !== null}
        onClose={() => { setUploading(null) }}
        title={`Upload · ${uploading?.label ?? ''}`}
        description="Prototype: only the file name is kept."
        footer={(
          <>
            <Button id="btnSaveUpload" type="submit" form="formUpload" startIcon={<Icon as={Save} />} loading={updating}>Save</Button>
            <Button id="btnCancelUpload" variant="outline" startIcon={<Icon as={X} />} onClick={() => { setUploading(null) }}>Cancel</Button>
          </>
        )}
      >
        <Form id="formUpload" onSubmit={(e) => { void submitFile(e) }}>
          <FormTextField control={fileForm.control} id="txtFileName" name="fileName" label="File Name" placeholder="Enter file name" maxLength={ADMISSIONS_FIELD_LIMITS.fileName} autoFocus required />
        </Form>
      </Modal>
      <Modal
        id="dlgAddNote"
        open={noting !== null}
        onClose={() => { setNoting(null) }}
        title={`Add Note · ${noting?.label ?? ''}`}
        footer={(
          <>
            <Button id="btnSaveNote" type="submit" form="formNote" startIcon={<Icon as={Save} />} loading={updating}>Save</Button>
            <Button id="btnCancelNote" variant="outline" startIcon={<Icon as={X} />} onClick={() => { setNoting(null) }}>Cancel</Button>
          </>
        )}
      >
        <Form id="formNote" onSubmit={(e) => { void submitNote(e) }}>
          <FormTextarea control={noteForm.control} id="txtaNote" name="reason" label="Note" placeholder="Enter note" rows={4} maxLength={ADMISSIONS_FIELD_LIMITS.note} showCount required />
        </Form>
      </Modal>
    </PrimaryCard>
  )
  //#endregion
}

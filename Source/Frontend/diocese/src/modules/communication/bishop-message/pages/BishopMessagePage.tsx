import { useState, type ReactNode } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { History, Mic, RotateCcw, Save, X } from '@app/components/icons/fontAwesome'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { ApiError } from '@app/config/httpClient'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote, FormRichTextEditor } from '@app/components/formControls'
import { PageHeader, PagePanel, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Tabs, ConfirmDialog, Icon, PageSpinner, RichTextView } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { formatUtcInstantInZone } from '@app/utilities/timeZone'
import { useBishopMessage, useSaveBishopMessage } from '../hooks/useBishopMessage'
import type { BishopMessageFormValues } from '../types/BishopMessage.types'
import { BISHOP_MESSAGE_PATH, BISHOP_MESSAGE_TITLE, toBishopMessageFormValues, toBishopMessageInput } from '../utils/bishopMessageUtils'
import { BISHOP_MESSAGE_FIELD_LIMITS, bishopMessageSchema } from '../validators/BishopMessage.validator'
import { BishopMessageHistoryCard } from './partials/BishopMessageHistoryCard'

/** The two tabs of the page. */
type BishopMessageTab = 'message' | 'history'

const TABS: { key: BishopMessageTab; id: string; label: string; icon: ReactNode }[] = [
  { key: 'message', id: 'tabBishopMessage', label: "Bishop's Message", icon: <Icon as={Mic} /> },
  { key: 'history', id: 'tabBishopMessageHistory', label: 'Message History', icon: <Icon as={History} /> },
]

/**
 * The Bishop's Message (legacy `bishop-message`): the one current message of the diocese as formatted text (the shared rich-text editor; the API keeps only its allow-listed tags)
 * with who saved it last and when, and under it the Message History of every saved version (view, compare, restore). A Read/Write user edits and saves; a Read Only user reads the
 * message and its history. Cancel puts back the saved text.
 */
export default function BishopMessagePage() {
  //#region Hooks
  const access = useFeatureAccess(BISHOP_MESSAGE_PATH)
  const current = useBishopMessage()
  const save = useSaveBishopMessage()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const [conflict, setConflict] = useState(false)
  const [draft, setDraft] = useState<string>()
  const [tab, setTab] = useState<BishopMessageTab>('message')
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, getValues, setValue, formState: { isDirty, isSubmitting } } = useForm<BishopMessageFormValues>({
    resolver: zodResolver(bishopMessageSchema),
    defaultValues: { message: '' },
    values: current.data ? toBishopMessageFormValues(current.data) : undefined,
  })
  //#endregion

  //#region Handlers
  const handleValid = async (values: BishopMessageFormValues) => {
    setFormError(undefined)
    try {
      notify.result(BISHOP_MESSAGE_TITLE, await save.mutateAsync(toBishopMessageInput(values, current.data?.versionNo)))
    } catch (e) {
      // 409: another administrator saved a newer version. The unsaved text stays in the form; nothing is retried, so nothing is overwritten.
      if (e instanceof ApiError && e.status === 409) setConflict(true)
      else setFormError(errorMessage(e))
    }
  }

  const handleReload = async () => {
    setDraft(getValues('message'))
    setConflict(false)
    setFormError(undefined)
    await current.refetch()
  }

  const handleContinueEditing = () => {
    setConflict(false)
  }

  const handleUseMyText = () => {
    if (draft !== undefined) setValue('message', draft, { shouldDirty: true })
    setDraft(undefined)
  }

  const handleInvalid = (errors: FieldErrors<BishopMessageFormValues>) => {
    notify.error(BISHOP_MESSAGE_TITLE, collectFieldErrorMessages(errors))
  }

  const handleCancel = () => {
    setFormError(undefined)
    setDraft(undefined)
    reset(current.data ? toBishopMessageFormValues(current.data) : { message: '' })
  }

  const submit = handleSubmit(handleValid, handleInvalid)
  //#endregion

  //#region Render
  if (current.isLoading) return <PageSpinner />
  if (current.error) return <Alert tone="danger" title={BISHOP_MESSAGE_TITLE}>{errorMessage(current.error)}</Alert>

  const lastUpdated = current.data?.updatedOn ? `Last Updated: ${formatUtcInstantInZone(current.data.updatedOn, current.data.timeZoneId)} By ${current.data.updatedByName ?? '-'}` : undefined

  if (!access.canWrite) {
    return (
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={BISHOP_MESSAGE_TITLE} />
        <Tabs id="tabsBishopMessage" items={TABS} value={tab} onChange={setTab} />
        <Show when={tab === 'message'}>
        <PagePanel>
          <Stack gap={4}>
            <Show when={lastUpdated}><Text id="txtBishopMessageUpdated" tone="muted">{lastUpdated}</Text></Show>
            <RichTextView id="txtBishopMessage" value={current.data?.message} emptyText="No message has been posted yet." />
          </Stack>
        </PagePanel>
        </Show>
        <Show when={tab === 'history'}>
          <BishopMessageHistoryCard canRestore={false} currentVersionNo={current.data?.versionNo} timeZoneId={current.data?.timeZoneId} />
        </Show>
      </Stack>
    )
  }

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={BISHOP_MESSAGE_TITLE} />
      <Tabs id="tabsBishopMessage" items={TABS} value={tab} onChange={setTab} />
      {/* The Bishop's Message tab is one panel (the title band at its top) with the message form and its Save bar; the Message History tab is its card alone, with no outer panel. */}
      <Show when={tab === 'message'}>
      <PagePanel>
        <Form id="formBishopMessage" onSubmit={(e) => { void submit(e) }} error={formError} errorTitle={BISHOP_MESSAGE_TITLE} dirty={isDirty} submitting={isSubmitting}>
          <FormRequiredNote id="txtRequiredNote" />
          <Stack gap={4}>
            <Show when={draft !== undefined}>
              <Alert tone="info" title="Your Unsaved Changes">
                The latest version has been loaded. Your unsaved text was kept. Choose Use My Text to put it back in the editor, then review it before saving.
              </Alert>
              <Button startIcon={<Icon as={RotateCcw} />} id="btnUseMyBishopMessageText" variant="outline" onClick={handleUseMyText}>Use My Text</Button>
            </Show>
            <Show when={lastUpdated}><Text id="txtBishopMessageUpdated" tone="muted">{lastUpdated}</Text></Show>
            <FormRichTextEditor id="txtaBishopMessage" control={control} name="message" label="Message" required autoFocus placeholder="Enter message" minHeight={300} maxLength={BISHOP_MESSAGE_FIELD_LIMITS.messageText} />
          </Stack>

          <FormActions variant="footer">
            <Button startIcon={<Icon as={Save} />} id="btnSaveBishopMessage" type="submit" variant="primary" loading={save.isPending} disabled={!isDirty}>Save</Button>
            <Button startIcon={<Icon as={X} />} id="btnCancelBishopMessage" variant="outline" onClick={handleCancel}>Cancel</Button>
          </FormActions>
        </Form>
      </PagePanel>
      </Show>
      <Show when={tab === 'history'}>
        <BishopMessageHistoryCard canRestore currentVersionNo={current.data?.versionNo} timeZoneId={current.data?.timeZoneId} />
      </Show>
      <ConfirmDialog
        id="dlgBishopMessageConflict"
        open={conflict}
        tone="warning"
        title="Message Updated By Another Administrator"
        message="This Bishop's Message has been updated by another administrator since you opened it. Please reload the latest version before saving your changes."
        confirmLabel="Reload Latest Version"
        cancelLabel="Continue Editing"
        confirmIcon={<Icon as={RotateCcw} size="sm" />}
        loading={current.isFetching}
        onConfirm={() => { void handleReload() }}
        onCancel={handleContinueEditing}
      />
    </Stack>
  )
  //#endregion
}

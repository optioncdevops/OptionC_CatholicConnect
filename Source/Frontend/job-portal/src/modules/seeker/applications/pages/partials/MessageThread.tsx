import { useMemo, useState } from 'react'
import { ArrowUp, Send, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormTextarea } from '@app/components/formControls'
import { Fact, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, Icon, SecondaryCard, Skeleton, TertiaryCard } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { idToText } from '@app/utilities/valueConvert'
import { useMessages, useSendMessage } from '../../hooks/useApplications'
import type { MessageFormValues } from '../../types/Application.types'
import { EMPTY_MESSAGE, messageHeading, threadMessages, toMessageInput } from '../../utils/applicationUtils'
import { HIRING_HINTS, HIRING_LIMITS, MESSAGE_SIDE, messageSchema } from '../../validators/Application.validator'

export interface MessageThreadProps {
  applicationId: number
  /** Writing is allowed (the application is not withdrawn); otherwise the thread is read only. */
  canSend: boolean
  pageTitle: string
}

/**
 * The messages of one application (PHASE.md JP5 D5-8), oldest at the top: the newest page first, Show Older for the earlier ones, each message as plain
 * text (never HTML, links are not turned into anchors) with the writer and the time; the composer with the character count and Send. Opening the thread
 * marks the other side's messages read (on the server): a message the API sends with `isNew` (incoming, unread before this open) shows New, and an own
 * message the other side has opened (`isRead`) shows Read.
 *
 * A copy of this component lives in `hiring/applicants` (a module never imports another): **a change to the thread is made in both copies.**
 */
export function MessageThread({ applicationId, canSend, pageTitle }: MessageThreadProps) {
  //#region Hooks
  const thread = useMessages(applicationId)
  const send = useSendMessage()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const messages = useMemo(() => threadMessages(thread.data), [thread.data])
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting, isDirty } } = useForm<MessageFormValues>({ resolver: zodResolver(messageSchema), defaultValues: EMPTY_MESSAGE })
  //#endregion

  //#region Handlers
  const onValid = async (values: MessageFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await send.mutateAsync(toMessageInput(applicationId, values)))
      reset(EMPTY_MESSAGE)
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const onInvalid = (errors: FieldErrors<MessageFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <SecondaryCard id="cardMessages" title="Messages" description={HIRING_HINTS.messagesPlain}>
      <Stack gap={3}>
        {thread.isLoading ? <Skeleton height="lg" /> : null}
        {thread.error ? <Alert tone="danger" title={pageTitle}>{errorMessage(thread.error)}</Alert> : null}
        <Show when={thread.hasNextPage}>
          <Button id="btnShowOlderMessages" variant="outline" startIcon={<Icon as={ArrowUp} />} loading={thread.isFetchingNextPage} onClick={() => { void thread.fetchNextPage() }}>Show Older</Button>
        </Show>
        <Show when={!thread.isLoading && messages.length === 0 && !thread.error}>
          <Text tone="muted">{HIRING_HINTS.noMessages}</Text>
        </Show>
        {messages.map((message) => (
          <TertiaryCard key={message.id} id={`cardMessage${idToText(message.id)}`}>
            <Fact id={`txtMessage${idToText(message.id)}`} label={messageHeading(message)} value={message.body} multiline />
            <Show when={message.isNew}>
              <Text tone="muted" size="xs">New</Text>
            </Show>
            <Show when={message.side === MESSAGE_SIDE.applicant && message.isRead}>
              <Text tone="muted" size="xs">Read</Text>
            </Show>
          </TertiaryCard>
        ))}
        <Show when={canSend} fallback={<Text tone="muted">{HIRING_HINTS.messagesClosed}</Text>}>
          <Form id="formSendMessage" onSubmit={(e) => { void handleSubmit(onValid, onInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
            <FormTextarea control={control} id="txtaMessageBody" name="body" label="Message" rows={3} maxLength={HIRING_LIMITS.message} showCount required placeholder="Enter message" />
            <FormActions variant="inline">
              <Button startIcon={<Icon as={Send} />} id="btnSendMessage" type="submit" variant="primary" loading={isSubmitting}>Send</Button>
              <Button startIcon={<Icon as={X} />} id="btnCancelMessage" variant="outline" onClick={() => { reset(EMPTY_MESSAGE) }} disabled={isSubmitting || !isDirty}>Cancel</Button>
            </FormActions>
          </Form>
        </Show>
      </Stack>
    </SecondaryCard>
  )
  //#endregion
}

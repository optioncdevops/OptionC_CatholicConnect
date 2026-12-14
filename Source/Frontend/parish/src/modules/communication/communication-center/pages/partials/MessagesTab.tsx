import { useEffect, useRef, useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { useLocation, useNavigate } from 'react-router-dom'
import { MessageSquareText, Paperclip, Plus, Search, Send, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { FormTextField } from '@app/components/formControls'
import { Grid, Grow, Row, Stack, Text } from '@app/components/layout'
import { Alert, Avatar, Button, ChatBubble, ChatThread, EmptyState, FilePickerButton, Icon, PrimaryCard, Skeleton } from '@app/components/ui'
import { RowList } from '@app/components/workspace'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { formatDateMedium, formatDateTime } from '@app/utilities/dateFormat'
import { useCommunicationAction, useConversationMessages, useConversations } from '../../hooks/useCommunicationCenter'
import { communicationCenterService } from '../../services/communicationCenterService'
import type { ConversationRow, MessageRecipientPreset } from '../../types/CommunicationCenter.types'
import { COMMUNICATION_PAGE_SIZE } from '../../utils/communicationCenterUtils'
import { ATTACHMENT_ACCEPT, ATTACHMENT_MAX_BYTES, ATTACHMENT_MAX_COUNT, COMMUNICATION_FIELD_LIMITS, isSendableReply } from '../../validators/CommunicationCenter.validator'
import NewMessagePanel from './NewMessagePanel'

/** The other side of a conversation: the priest or the parish office for the member who started it, the member for the office or priest. */
const partnerName = (c: ConversationRow) => (c.isMine ? (c.recipientName ?? 'Parish Office') : c.memberName)

/** How long the address of an opened attachment stays valid: long enough for the new tab to load it. */
const ATTACHMENT_URL_LIFETIME_MS = 60_000

/** The navigation state of the Communication Center page: the open conversation (kept out of the URL). */
interface MessagesLocationState {
  conversationId?: number
}

/**
 * The inbox: on the left the search with the New Message (+) button and the conversations (click one to open it); on the right the open conversation with
 * the reply box, the New Message form (addressed to `preset` when the page was opened from the Community Directory), or "Select a conversation" with a
 * New Message button.
 */
export default function MessagesTab({ pageTitle, composeOpen, preset, onComposeChange }: { pageTitle: string; composeOpen: boolean; preset: MessageRecipientPreset | null; onComposeChange: (open: boolean) => void }) {
  //#region Form
  const { control, reset } = useForm({ defaultValues: { search: '', reply: '' } })
  const [search, replyText] = useWatch({ control, name: ['search', 'reply'] })
  const term = useDebounce(search.trim(), appConfig.searchDebounceMs)
  //#endregion

  //#region Hooks
  const conversations = useConversations({ pageNumber: 1, pageSize: COMMUNICATION_PAGE_SIZE, search: term })
  // The open conversation travels in `location.state`, not in the URL: the browser keeps the history state over a reload, so the same conversation opens
  // at once, and the address shows no id (the API still checks the access). Until one is chosen, the newest conversation (the list is newest first) is open.
  const location = useLocation()
  const navigate = useNavigate()
  const navState = location.state as MessagesLocationState | null
  const chosenId = navState?.conversationId ?? null
  const setOpenId = (id: number) => { void navigate(location.pathname, { replace: true, state: { ...navState, conversationId: id } satisfies MessagesLocationState }) }
  const [files, setFiles] = useState<File[]>([])
  const openId = chosenId ?? conversations.data?.items[0]?.id ?? null
  const messages = useConversationMessages(composeOpen ? null : openId, { pageNumber: 1, pageSize: COMMUNICATION_PAGE_SIZE })
  const markRead = useCommunicationAction(communicationCenterService.markConversationRead)
  const reply = useCommunicationAction(communicationCenterService.reply)
  const attach = useCommunicationAction(({ messageId, file }: { messageId: number; file: File }) => communicationCenterService.attach(messageId, file))
  const [sending, setSending] = useState(false)  //#endregion

  //#region States
  const rows = conversations.data?.items ?? []
  const current = rows.find((c) => c.id === openId)
  //#endregion

  //#region Effects
  // The conversation on screen (chosen, or the newest one opened by default) is marked read, with its "New message" notifications: once when it opens, and
  // again whenever a new message from the other side arrives while it is open.
  const markConversationRead = markRead.mutate
  const markedKey = useRef<string | null>(null)
  const unreadNow = current?.unreadCount ?? 0
  const shown = !composeOpen && current !== undefined ? current.id : null
  useEffect(() => {
    if (shown === null) return
    const opened = markedKey.current?.startsWith(`${String(shown)}:`) ?? false
    const key = `${String(shown)}:${String(unreadNow)}`
    if (markedKey.current === key || (opened && unreadNow === 0)) return
    markedKey.current = key
    markConversationRead(shown, { onError: (e) => { notify.failure(pageTitle, e) } })
  }, [shown, unreadNow, markConversationRead, pageTitle])
  //#endregion

  //#region Handlers
  const open = (conversation: ConversationRow) => {
    onComposeChange(false)
    setOpenId(conversation.id)  }

  const started = (id: number) => { onComposeChange(false); setOpenId(id) }

  /** Sends the text, then each chosen file to the new message; a file the server refuses is reported and the rest still go. */
  const send = async () => {
    if (openId === null || !isSendableReply(replyText) || sending) return
    setSending(true)
    try {
      const result = await reply.mutateAsync({ id: openId, body: replyText.trim() })
      for (const file of files) {
        try {
          await attach.mutateAsync({ messageId: result.data, file })
        } catch (e) {
          notify.failure(`${pageTitle}: ${file.name}`, e)
        }
      }
      notify.result(pageTitle, result)
      reset({ search, reply: '' })
      setFiles([])
    } catch (e) {
      notify.failure(pageTitle, e)
    } finally {
      setSending(false)
    }
  }

  /** Keeps the chosen files of an accepted size, up to the limit per message; the server checks the type from the content again. */
  const pick = (picked: File[]) => {
    const tooLarge = picked.filter((f) => f.size > ATTACHMENT_MAX_BYTES)
    if (tooLarge.length > 0) notify.failure(pageTitle, new Error(`Each file must be at most 10 MB: ${tooLarge.map((f) => f.name).join(', ')}`))
    setFiles((prev) => [...prev, ...picked.filter((f) => f.size <= ATTACHMENT_MAX_BYTES)].slice(0, ATTACHMENT_MAX_COUNT))
  }

  /**
   * Shows the file in a new browser tab (the browser's own PDF or image viewer). The tab is opened at the click, before the file is read, so the browser does
   * not block it as a popup; the file is put into it once the API answers. The file is read with the token, so it cannot be a plain link.
   */
  const openAttachment = async (id: number, contentType: string) => {
    const tab = window.open('', '_blank')
    try {
      const blob = await communicationCenterService.attachment(id)
      const url = URL.createObjectURL(new Blob([blob], { type: contentType || blob.type }))
      if (tab) tab.location.href = url
      else window.location.assign(url)
      window.setTimeout(() => { URL.revokeObjectURL(url) }, ATTACHMENT_URL_LIFETIME_MS)
    } catch (e) {
      tab?.close()
      notify.failure(pageTitle, e)
    }
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Grid cols="1-2">
        <PrimaryCard id="cardConversations" title="Messages" actions={<Button id="btnComposeMessage" aria-label="New Message" title="New Message" startIcon={<Icon as={Plus} />} onClick={() => { onComposeChange(true) }} />}>
          <Stack gap={3}>
            <FormTextField control={control} id="txtSearchMessages" name="search" label="Search Messages" hideLabel placeholder="Search messages" startIcon={<Icon as={Search} />} maxLength={COMMUNICATION_FIELD_LIMITS.search} />
            {conversations.isLoading && <Skeleton height="lg" />}
            {conversations.error && <Alert tone="danger" title={pageTitle}>{errorMessage(conversations.error)}</Alert>}
            {conversations.data && rows.length === 0 && <EmptyState compact title="No Messages Found" description="Start a conversation with the + button." icon={<Icon as={MessageSquareText} />} />}
            {rows.length > 0 && (
              <RowList
                id="rowConversation"
                items={rows.map((c) => {
                  const name = partnerName(c)
                  const unread = c.unreadCount > 0
                  return {
                    id: String(c.id),
                    primary: name,
                    secondary: `${c.subject}: ${c.lastMessage ?? ''}`,
                    leading: <Avatar name={name} />,
                    meta: formatDateMedium(c.lastMessageAt),
                    emphasis: unread,
                    selected: !composeOpen && c.id === openId,
                    onSelect: () => { open(c) },
                  }
                })}
              />
            )}
          </Stack>
        </PrimaryCard>
        <PrimaryCard id="cardConversation" title={!composeOpen && current ? partnerName(current) : undefined} description={!composeOpen && current ? current.subject : undefined}>
          {composeOpen && <NewMessagePanel key={preset?.userId ?? 'office'} pageTitle={pageTitle} preset={preset} onCancel={() => { onComposeChange(false) }} onStarted={started} />}
          {!composeOpen && openId === null && conversations.isLoading && <Skeleton height="lg" />}
          {!composeOpen && openId === null && !conversations.isLoading && (
            <EmptyState
              title="Select A Conversation"
              description="Or start a new message to the parish office or one of the parish priests."
              icon={<Icon as={MessageSquareText} />}
              action={<Button id="btnNewMessageEmpty" startIcon={<Icon as={Plus} />} onClick={() => { onComposeChange(true) }}>New Message</Button>}
            />
          )}
          {!composeOpen && openId !== null && (
            <Stack gap={4}>
              {messages.isLoading && <Skeleton height="lg" />}
              {messages.error && <Alert tone="danger" title={pageTitle}>{errorMessage(messages.error)}</Alert>}
              <ChatThread id="listConversationMessages" scrollKey={`${String(openId)}:${String(messages.data?.items[0]?.id ?? 0)}`}>
                {(messages.data?.items ?? []).toReversed().map((m) => (
                  <ChatBubble
                    key={m.id}
                    id={`cardMessage${String(m.id)}`}
                    mine={m.isMine}
                    name={m.fromName}
                    meta={m.isMine ? `${formatDateTime(m.createdAt)}${m.readAt ? ' · Read' : ''}` : `${m.fromName} · ${formatDateTime(m.createdAt)}`}
                    footer={m.attachments.length > 0 ? m.attachments.map((a) => (
                      <Button key={a.id} id={`btnOpenAttachment${String(a.id)}`} size="sm" variant="secondary" title="View" startIcon={<Icon as={Paperclip} />} onClick={() => { void openAttachment(a.id, a.contentType) }}>{a.originalFileName}</Button>
                    )) : undefined}
                  >
                    {m.body}
                  </ChatBubble>
                ))}
              </ChatThread>
              <Row gap={2} align="start">
                <Grow>
                  <FormTextField control={control} id="txtReply" name="reply" label="Reply" hideLabel placeholder="Write a reply" maxLength={COMMUNICATION_FIELD_LIMITS.reply} onKeyDown={(e) => { if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); void send() } }} />
                </Grow>
                <FilePickerButton id="btnAttachReply" accept={ATTACHMENT_ACCEPT} disabled={sending || files.length >= ATTACHMENT_MAX_COUNT} onPick={pick} />
                <Button id="btnSendReply" startIcon={<Icon as={Send} />} loading={sending} disabled={!isSendableReply(replyText)} onClick={() => { void send() }}>Send</Button>
              </Row>
              {files.length > 0 && (
                <Row gap={2} wrap>
                  {files.map((f, i) => (
                    <Button key={`${f.name}${String(i)}`} id={`btnRemoveAttachment${String(i)}`} size="sm" variant="ghost" title="Remove" startIcon={<Icon as={X} />} onClick={() => { setFiles((prev) => prev.filter((_, j) => j !== i)) }}>{f.name}</Button>
                  ))}
                </Row>
              )}
            </Stack>
          )}
        </PrimaryCard>
      </Grid>
      <Text size="sm" tone="muted">Messages go to the parish office and are answered during office hours. For urgent pastoral care, call the parish office.</Text>
    </Stack>
  )
  //#endregion
}

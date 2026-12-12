import { useState } from 'react'
import { useForm, useWatch } from 'react-hook-form'
import { MessageSquareText, Plus, Search, Send } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { FormTextField } from '@app/components/formControls'
import { Grid, Grow, Row, Stack, Text } from '@app/components/layout'
import { Alert, Avatar, Button, EmptyState, Icon, PrimaryCard, Skeleton, TertiaryCard } from '@app/components/ui'
import { RowList } from '@app/components/workspace'
import { appConfig } from '@app/config/app.config'
import { useDebounce } from '@app/hooks/useDebounce'
import { formatDateMedium, formatDateTime } from '@app/utilities/dateFormat'
import { useCommunicationAction, useConversationMessages, useConversations } from '../../hooks/useCommunicationCenter'
import { communicationCenterService } from '../../services/communicationCenterService'
import type { ConversationRow, MessageRecipientPreset } from '../../types/CommunicationCenter.types'
import { COMMUNICATION_PAGE_SIZE } from '../../utils/communicationCenterUtils'
import { COMMUNICATION_FIELD_LIMITS, isSendableReply } from '../../validators/CommunicationCenter.validator'
import NewMessagePanel from './NewMessagePanel'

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
  const [openId, setOpenId] = useState<number | null>(null)
  const messages = useConversationMessages(composeOpen ? null : openId, { pageNumber: 1, pageSize: COMMUNICATION_PAGE_SIZE })
  const markRead = useCommunicationAction(communicationCenterService.markConversationRead)
  const reply = useCommunicationAction(communicationCenterService.reply)
  //#endregion

  //#region States
  const rows = conversations.data?.items ?? []
  const current = rows.find((c) => c.id === openId)
  //#endregion

  //#region Handlers
  const open = (conversation: ConversationRow) => {
    onComposeChange(false)
    setOpenId(conversation.id)
    if (conversation.unreadCount > 0) markRead.mutate(conversation.id, { onError: (e) => { notify.failure(pageTitle, e) } })
  }

  const started = (id: number) => { onComposeChange(false); setOpenId(id) }

  const send = () => {
    if (openId === null || !isSendableReply(replyText)) return
    reply.mutate({ id: openId, body: replyText.trim() }, {
      onSuccess: (result) => { notify.result(pageTitle, result); reset({ search, reply: '' }) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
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
                  const name = c.isMine ? (c.recipientName ?? 'Parish Office') : c.memberName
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
        <PrimaryCard id="cardConversation" title={!composeOpen && current ? current.subject : undefined} description={!composeOpen && current ? (current.isMine ? `With ${current.recipientName ?? 'the parish office'}` : `With ${current.memberName}`) : undefined}>
          {composeOpen && <NewMessagePanel key={preset?.userId ?? 'office'} pageTitle={pageTitle} preset={preset} onCancel={() => { onComposeChange(false) }} onStarted={started} />}
          {!composeOpen && openId === null && (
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
              <Stack gap={3}>
                {(messages.data?.items ?? []).toReversed().map((m) => (
                  <Row key={m.id} justify={m.isMine ? 'end' : 'start'}>
                    <TertiaryCard id={`cardMessage${String(m.id)}`}>
                      <Stack gap={1}>
                        <Text>{m.body}</Text>
                        <Text size="xs" tone="muted">{`${m.fromName}, ${formatDateTime(m.createdAt)}${m.isMine && m.readAt ? ', Read' : ''}`}</Text>
                      </Stack>
                    </TertiaryCard>
                  </Row>
                ))}
              </Stack>
              <Row gap={2} align="start">
                <Grow>
                  <FormTextField control={control} id="txtReply" name="reply" label="Reply" hideLabel placeholder="Write a reply" maxLength={COMMUNICATION_FIELD_LIMITS.reply} onKeyDown={(e) => { if (e.key === 'Enter' && !e.shiftKey) { e.preventDefault(); send() } }} />
                </Grow>
                <Button id="btnSendReply" startIcon={<Icon as={Send} />} loading={reply.isPending} disabled={!isSendableReply(replyText)} onClick={send}>Send</Button>
              </Row>
            </Stack>
          )}
        </PrimaryCard>
      </Grid>
      <Text size="sm" tone="muted">Messages go to the parish office and are answered during office hours. For urgent pastoral care, call the parish office.</Text>
    </Stack>
  )
  //#endregion
}

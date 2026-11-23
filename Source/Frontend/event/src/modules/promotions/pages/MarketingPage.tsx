import { useEffect, useState } from 'react'
import { ArrowLeftRight, Copy, Mail, Share2 } from 'lucide-react'
import { useNavigate, useSearchParams } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { TextField } from '@app/components/form'
import { PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, PrimaryCard, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { openInNewTab } from '@app/utilities/openInNewTab'
import { EventBand, useEventBand, EventMoreMenu } from '@modules/event-context'
import { PromotionEventPicker } from '../components/PromotionEventPicker'
import { useShareLinks } from '../hooks/usePromotions'
import { COPIED_RESET_MS, copyText, eventIdFromQuery, promotionPath } from '../utils/promotionUtils'

const PAGE_TITLE = 'Promotion Links'

/** Which link was copied last: its Copy button shows Copied. */
type CopiedLink = 'registration' | 'invitation' | null

/**
 * Marketing (the Events right; no menu entry, opened from the event page): the registration and invitation links of one event with Copy buttons,
 * and the Facebook and Twitter share buttons, which open the share page of the network in a new tab. The links point to the public pages of the
 * participant portal. The event comes from the address (`/marketing?eventId=12`); without it the page shows the event picker.
 */
export default function MarketingPage() {
  //#region Hooks
  const navigate = useNavigate()
  const [params, setParams] = useSearchParams()
  const access = useFeatureAccess('/events')
  //#endregion

  //#region States
  const eventId = eventIdFromQuery(params.get('eventId'))
  const [copied, setCopied] = useState<CopiedLink>(null)
  const links = useShareLinks(eventId)
  const band = useEventBand(eventId ?? 0)
  //#endregion

  //#region Effects
  // The Copied label goes back to Copy after a short while.
  useEffect(() => {
    if (copied === null) return undefined
    const timer = window.setTimeout(() => { setCopied(null) }, COPIED_RESET_MS)
    return () => { window.clearTimeout(timer) }
  }, [copied])
  //#endregion

  //#region Handlers
  const copy = (which: Exclude<CopiedLink, null>, text: string) => {
    copyText(text).then(() => { setCopied(which) }, (e: unknown) => { notify.failure(PAGE_TITLE, e) })
  }

  const pickEvent = (id: number) => {
    setCopied(null)
    setParams({ eventId: String(id) })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={eventId !== undefined}>
            <EventMoreMenu id="menuMarketingMore" items={[{ key: 'chooseEvent', id: 'menuItemChooseAnotherEvent', label: 'Choose Another Event', icon: <Icon as={ArrowLeftRight} />, onSelect: () => { setParams({}) } }]} />
            <Show when={access.canWrite}>
              <Button id="btnGoToSendInvitations" startIcon={<Icon as={Mail} />} onClick={() => { void navigate(promotionPath('send-invitations', eventId ?? 0)) }}>Send Invitations</Button>
            </Show>
          </Show>
        }
      />
      <Show when={eventId === undefined}>
        <PromotionEventPicker id="ddlMarketingEvent" pageTitle={PAGE_TITLE} description="Choose the event whose links you want to share." onPick={pickEvent} />
      </Show>
      <Show when={eventId !== undefined && links.isLoading}>
        <PageSpinner />
      </Show>
      <Show when={eventId !== undefined && links.error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(links.error)}</Alert>
      </Show>
      {eventId !== undefined && links.data && (
        <Stack gap={6}>
          <EventBand id="txtMarketingEventName" eventId={eventId} name={links.data.eventName} />
          <Show when={links.data.isCompleted}>
            <Alert tone="warning" title={PAGE_TITLE}>This event is completed: its links are shown for reference.</Alert>
          </Show>
          <Show when={band.data}>
            <PrimaryCard title="Share Preview" description="What the people you share with will read about the event.">
              <Stack gap={2}>
                <Text id="txtMarketingPreviewName" weight="semibold">{links.data.eventName}</Text>
                <Text id="txtMarketingPreviewDescription">{band.data?.description}</Text>
              </Stack>
            </PrimaryCard>
          </Show>
          <PrimaryCard title="Links" description="These links open the public pages of the event in the participant portal.">
            <Stack gap={4}>
              <TextField
                id="txtRegistrationLink"
                label="Registration Link"
                value={links.data.registrationUrl}
                readOnly
                endAdornment={<Button id="btnCopyRegistrationLink" variant="ghost" size="sm" startIcon={<Icon as={Copy} />} onClick={() => { copy('registration', links.data?.registrationUrl ?? '') }}>{copied === 'registration' ? 'Copied' : 'Copy'}</Button>}
              />
              <TextField
                id="txtInvitationLink"
                label="Invitation Link"
                value={links.data.invitationUrl}
                readOnly
                endAdornment={<Button id="btnCopyInvitationLink" variant="ghost" size="sm" startIcon={<Icon as={Copy} />} onClick={() => { copy('invitation', links.data?.invitationUrl ?? '') }}>{copied === 'invitation' ? 'Copied' : 'Copy'}</Button>}
              />
            </Stack>
          </PrimaryCard>
          <PrimaryCard title="Share" description="Opens the share page of the network in a new tab with the registration link.">
            <Row wrap>
              <Button id="btnShareFacebook" variant="outline" startIcon={<Icon as={Share2} />} onClick={() => { openInNewTab(links.data?.facebookUrl ?? '') }}>Share On Facebook</Button>
              <Button id="btnShareTwitter" variant="outline" startIcon={<Icon as={Share2} />} onClick={() => { openInNewTab(links.data?.twitterUrl ?? '') }}>Share On X</Button>
            </Row>
          </PrimaryCard>
        </Stack>
      )}
    </Stack>
  )
  //#endregion
}

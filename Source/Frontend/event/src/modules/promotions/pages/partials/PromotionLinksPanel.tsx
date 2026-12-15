import { useEffect, useState } from 'react'
import { Copy, Share2 } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { TextField, FormPanelSection } from '@app/components/form'
import { Grid, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, SecondaryCard, Icon, PageSpinner } from '@app/components/ui'
import { openInNewTab } from '@app/utilities/openInNewTab'
import { useShareLinks } from '../../hooks/usePromotions'
import { COPIED_RESET_MS, copyText } from '../../utils/promotionUtils'

/** Which link was copied last: its Copy button shows Copied. */
type CopiedLink = 'registration' | 'invitation' | null

export interface PromotionLinksPanelProps {
  /** The event whose links are shown. */
  eventId: number
  /** The title of the page the panel sits on: the title of every toast and alert (rule F-11). */
  pageTitle: string
}

/**
 * The Promotion Links section of the Promotions page: the registration and invitation links of one event with Copy buttons, and the Facebook and X share buttons, which open
 * the share page of the network in a new tab. The links point to the public pages of the participant portal.
 */
export function PromotionLinksPanel({ eventId, pageTitle }: PromotionLinksPanelProps) {
  //#region States
  const [copied, setCopied] = useState<CopiedLink>(null)
  const links = useShareLinks(eventId)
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
    copyText(text).then(() => { setCopied(which) }, (e: unknown) => { notify.failure(pageTitle, e) })
  }
  //#endregion

  //#region Render
  return (
    <FormPanelSection id="sectionPromotionLinks" title="Promotion Links">
      <Show when={links.isLoading}>
        <PageSpinner />
      </Show>
      <Show when={links.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(links.error)}</Alert>
      </Show>
      {links.data && (
        <Stack gap={4}>
          <Show when={links.data.isCompleted}>
            <Alert tone="warning" title={pageTitle}>This event is completed: its links are shown for reference.</Alert>
          </Show>
          <SecondaryCard title="Links">
            <Grid cols={2}>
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
            </Grid>
          </SecondaryCard>
          <SecondaryCard title="Share">
            <Row wrap>
              <Button id="btnShareFacebook" variant="outline" startIcon={<Icon as={Share2} />} onClick={() => { openInNewTab(links.data?.facebookUrl ?? '') }}>Share On Facebook</Button>
              <Button id="btnShareTwitter" variant="outline" startIcon={<Icon as={Share2} />} onClick={() => { openInNewTab(links.data?.twitterUrl ?? '') }}>Share On X</Button>
            </Row>
          </SecondaryCard>
        </Stack>
      )}
    </FormPanelSection>
  )
  //#endregion
}

import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { CommonSwitch, FieldActionButton, InputField } from '@app/components/formControls'
import { Check, Copy, Link } from '@app/components/icons/fontAwesome'
import { Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { PortalCard } from '@app/components/portal'
import { Alert, Badge, Icon, Skeleton } from '@app/components/ui'
import { useCopyRegistrationLink } from '../../hooks/useCopyRegistrationLink'
import { useRegistrationLink, useSetRegistrationLink } from '../../hooks/useRegistrations'
import { registrationLinkUrl } from '../../utils/registrationUtils'

export interface RegistrationLinkCardProps {
  /** Read/Write on New Registrations: the switch can be changed. */
  canWrite: boolean
  pageTitle: string
}

/**
 * The public registration link of the parish (legacy General Settings link with the encrypted parish id; now the parish's random key, P36): the Enable
 * Registration Link switch, moved here from General Settings on 2026-12-11 and saved on every toggle (no Save or Cancel), and the address to share with the
 * families. While a toggle is being saved the switch shows the new value and waits; a refused save shows the stored value again. Copy Link (2026-12-14) puts the
 * address on the clipboard; it is a button joined to the text box (an input group) and its icon turns into a check for a moment.
 */
export function RegistrationLinkCard({ canWrite, pageTitle }: RegistrationLinkCardProps) {
  //#region Hooks
  const link = useRegistrationLink()
  const setLink = useSetRegistrationLink()
  const clipboard = useCopyRegistrationLink((e) => { notify.failure(pageTitle, e) })
  //#endregion

  //#region Functions
  const checked = (setLink.isPending ? setLink.variables?.isOpen : undefined) ?? link.data?.isOpen ?? false
  const linkUrl = link.data ? registrationLinkUrl(window.location.origin, link.data.registrationKey) : ''
  //#endregion

  //#region Handlers
  const handleToggle = async (isOpen: boolean) => {
    try {
      notify.result(pageTitle, await setLink.mutateAsync({ isOpen }))
    } catch (e) {
      notify.failure(pageTitle, e)
    }
  }
  //#endregion

  //#region Render
  return (
    <PortalCard
      id="cardRegistrationLink"
      title="Registration Link"
      icon={<Icon as={Link} size="md" />}
      tone="soft"
      actions={link.data ? (
        <Row gap={3} align="center">
          <Badge tone={checked ? 'success' : 'neutral'}>{checked ? 'Open' : 'Closed'}</Badge>
          <CommonSwitch
            name="chkRegistrationLink"
            label="Enable Registration Link"
            checked={checked}
            onCheckedChange={(isOpen) => { void handleToggle(isOpen) }}
            disabled={!canWrite || setLink.isPending}
          />
        </Row>
      ) : undefined}
    >
      <Stack gap={3}>
        <Show when={link.isLoading}>
          <Skeleton />
        </Show>
        <Show when={link.error}>
          <Alert tone="danger" title={pageTitle}>{errorMessage(link.error)}</Alert>
        </Show>
        <Show when={link.data}>
          <Grid cols="1-2" gap={4} align="center">
          <Text tone="muted" size="sm">Share this address with the families who want to register with the parish. When the link is off, the address shows that registration is closed.</Text>
          <InputField
            id="txtRegistrationLink"
            label="Registration Link"
            value={linkUrl}
            readOnly
            onChange={() => undefined}
            actionButton={<FieldActionButton id="btnCopyRegistrationLink" label="Copy Link" icon={<Icon as={clipboard.copied ? Check : Copy} />} disabled={linkUrl === ''} onClick={() => { void clipboard.copy(linkUrl) }}>{clipboard.copied ? 'Copied' : 'Copy'}</FieldActionButton>}
          />
          </Grid>
        </Show>
      </Stack>
    </PortalCard>
  )
  //#endregion
}

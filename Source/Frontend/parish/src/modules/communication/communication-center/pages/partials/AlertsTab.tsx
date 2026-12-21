import { useState, type ReactNode } from 'react'
import { Bell, Mail, MessageSquareText, Pencil } from '@app/components/icons/fontAwesome'
import { ChangeEmailModal, ChangeMobileModal, useProfile } from '@modules/profile'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { CommonSwitch } from '@app/components/formControls'
import { Divider, Grid, Row, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, Icon, PageSpinner, SecondaryCard } from '@app/components/ui'
import { IconTile } from '@app/components/portal'
import { useCommunicationAction, usePreferences } from '../../hooks/useCommunicationCenter'
import { communicationCenterService } from '../../services/communicationCenterService'
import type { CommunicationPreferences } from '../../types/CommunicationCenter.types'

type ChannelSwitch = 'smsOn' | 'emailOn' | 'notificationOn'

/** The three channels with their master switch. */
const CHANNELS: readonly { key: ChannelSwitch; id: string; title: string; icon: ReactNode; detail: string }[] = [
  { key: 'smsOn', id: 'Sms', title: 'Text Messages (SMS)', icon: <Icon as={MessageSquareText} />, detail: 'Sent to your mobile number on file (SMS sending is not set up yet; your choice is kept).' },
  { key: 'emailOn', id: 'Email', title: 'Email', icon: <Icon as={Mail} />, detail: 'Sent to your email address on file.' },
  { key: 'notificationOn', id: 'Notification', title: 'Notifications', icon: <Icon as={Bell} />, detail: 'Shown in this web application, under the bell at the top.' },
]

/** The loaded preferences: the tab body waits until they are there. */
export default function AlertsTab({ pageTitle }: { pageTitle: string }) {
  //#region Hooks
  const preferences = usePreferences()
  //#endregion

  //#region Render
  if (preferences.isLoading) return <PageSpinner />
  if (preferences.error || !preferences.data) return <Alert tone="danger" title={pageTitle}>{errorMessage(preferences.error)}</Alert>
  return <AlertsForm pageTitle={pageTitle} stored={preferences.data} />
  //#endregion
}

/** SMS, email and notifications: a switch per channel, saved as soon as it is changed (the stored news categories and quiet hours are kept as they are). */
function AlertsForm({ pageTitle, stored }: { pageTitle: string; stored: CommunicationPreferences }) {
  //#region Hooks
  const save = useCommunicationAction(communicationCenterService.savePreferences)
  const profile = useProfile()
  //#endregion

  //#region States
  const [preferences, setPreferences] = useState<CommunicationPreferences>(stored)
  const [editing, setEditing] = useState<'mobile' | 'email' | null>(null)
  /** The channel switch waiting for the person to confirm the change. */
  const [pendingChannel, setPendingChannel] = useState<{ key: ChannelSwitch; value: boolean } | null>(null)
  const pendingChannelInfo = CHANNELS.find((c) => c.key === pendingChannel?.key)
  const pendingTitle = pendingChannelInfo?.title ?? ''
  const pendingNoun = pendingChannel?.key === 'smsOn' ? 'text messages' : pendingChannel?.key === 'emailOn' ? 'emails' : 'notifications'
  //#endregion

  //#region Handlers
  /** Every channel switch asks first. */
  const changeChannel = (key: ChannelSwitch, value: boolean) => { setPendingChannel({ key, value }) }

  /** A confirmed switch is saved at once (the stored quiet hours and news categories are sent back unchanged); a failure puts the switch back. */
  const confirmChannel = () => {
    if (pendingChannel === null) return
    const previous = preferences
    const next = { ...preferences, [pendingChannel.key]: pendingChannel.value }
    setPreferences(next)
    setPendingChannel(null)
    save.mutate(next, {
      onSuccess: (result) => { notify.result(pageTitle, result) },
      onError: (e) => { setPreferences(previous); notify.failure(pageTitle, e) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Grid cols={3}>
        {CHANNELS.map((channel) => (
          <SecondaryCard key={channel.key} id={`card${channel.id}Channel`} title={channel.title}>
            <Stack gap={3}>
              <Row justify="between">
                <Row gap={3}>
                  <IconTile>{channel.icon}</IconTile>
                  <Stack gap={0}>
                    <Text weight="semibold">{preferences[channel.key] ? 'On' : 'Off'}</Text>
                    <Text size="sm" tone="muted">{preferences[channel.key] ? "Parish messages will be sent on this channel" : 'Nothing will be sent on this channel'}</Text>
                  </Stack>
                </Row>
                <CommonSwitch name={`chk${channel.id}On`} label={channel.title} hideLabel checked={preferences[channel.key]} onCheckedChange={(value) => { changeChannel(channel.key, value) }} />
              </Row>
              <Divider />
              {channel.key === 'smsOn' && (
                <ChannelDetail id="Mobile" label="Mobile" value={profile.data ? (profile.data.mobile ?? 'Not set') : undefined} note="SMS sending is not set up yet; your choice is kept." actionLabel="Change number" onAction={profile.data ? () => { setEditing('mobile') } : undefined} />
              )}
              {channel.key === 'emailOn' && (
                <ChannelDetail id="Email" label="Email" value={profile.data?.email} note="This is also your sign-in email." actionLabel="Change email" onAction={profile.data ? () => { setEditing('email') } : undefined} />
              )}
              {channel.key === 'notificationOn' && <ChannelDetail id="Where" label="Shown" value="In this web app" note={channel.detail} />}
              {channel.key !== 'notificationOn' && stored.arcAlertsEnabled && (
                <Badge tone="info">{`Also applied to Arc Alerts ${channel.key === 'smsOn' ? 'text' : 'email'} alerts too`}</Badge>
              )}
            </Stack>
          </SecondaryCard>
        ))}
      </Grid>
      <ConfirmDialog
        id="dlgChannelSwitch"
        open={pendingChannel !== null}
        title={`${pendingChannel?.value ? 'Turn On' : 'Turn Off'} ${pendingTitle}`}
        message={pendingChannel?.value
          ? `Do you want to receive ${pendingNoun}?`
          : `Do you want to stop all ${pendingNoun}? Nothing will be sent on this channel.`}
        confirmLabel={pendingChannel?.value ? 'Turn On' : 'Turn Off'}
        tone={pendingChannel?.value ? 'primary' : 'warning'}
        onConfirm={confirmChannel}
        onCancel={() => { setPendingChannel(null) }}
      />
      {profile.error && <Alert tone="danger" title={pageTitle}>{errorMessage(profile.error)}</Alert>}
      {profile.data && <ChangeMobileModal currentMobile={profile.data.mobile} open={editing === 'mobile'} pageTitle={pageTitle} onClose={() => { setEditing(null) }} />}
      {profile.data && <ChangeEmailModal open={editing === 'email'} pageTitle={pageTitle} onClose={() => { setEditing(null) }} />}

    </Stack>
  )
  //#endregion
}


interface ChannelDetailProps {
  id: string
  label: string
  /** The value on file; `undefined` while the profile loads. */
  value?: string
  note?: string
  actionLabel?: string
  onAction?: () => void
}

/** The detail block of a channel card: the label and the value on file on one line, a muted note, and the change link (as in the reference design). */
function ChannelDetail({ id, label, value, note, actionLabel, onAction }: ChannelDetailProps) {
  //#region Render
  return (
    <Stack gap={2}>
      <Row justify="between">
        <Text tone="muted">{label}</Text>
        <Text id={`lbl${id}OnFile`} weight="semibold">{value ?? '…'}</Text>
      </Row>
      {note && <Text size="sm" tone="muted">{note}</Text>}
      {actionLabel && onAction && (
        <Row>
          <Button id={`btnChange${id}`} variant="ghost" startIcon={<Icon as={Pencil} />} onClick={onAction}>{actionLabel}</Button>
        </Row>
      )}
    </Stack>
  )
  //#endregion
}
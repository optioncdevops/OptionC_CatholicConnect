import { useState, type ReactNode } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { Bell, BookOpenText, Mail, MessageSquareText, Pencil, Save } from '@app/components/icons/fontAwesome'
import { ChangeEmailModal, ChangeMobileModal, useProfile } from '@modules/profile'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { CommonSwitch, FormGrid, FormTextField } from '@app/components/formControls'
import { Divider, Grid, Row, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, ConfirmDialog, EmptyState, Icon, PageSpinner, PrimaryCard } from '@app/components/ui'
import { RowList } from '@app/components/workspace'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCommunicationAction, usePreferences } from '../../hooks/useCommunicationCenter'
import { communicationCenterService } from '../../services/communicationCenterService'
import type { CommunicationPreferences, NewsCategoryAlert, QuietHoursFormValues } from '../../types/CommunicationCenter.types'
import { toPreferencesInput, toQuietHoursFormValues } from '../../utils/communicationCenterUtils'
import { quietHoursSchema } from '../../validators/CommunicationCenter.validator'

type ChannelSwitch = 'smsOn' | 'emailOn' | 'notificationOn'
type CategorySwitch = 'sms' | 'email' | 'notification'

/** The three channels with their master switch. */
const CHANNELS: readonly { key: ChannelSwitch; id: string; title: string; icon: ReactNode; detail: string }[] = [
  { key: 'smsOn', id: 'Sms', title: 'Text Messages (SMS)', icon: <Icon as={MessageSquareText} />, detail: 'Sent to your mobile number on file (SMS sending is not set up yet; your choice is kept).' },
  { key: 'emailOn', id: 'Email', title: 'Email', icon: <Icon as={Mail} />, detail: 'Sent to your email address on file.' },
  { key: 'notificationOn', id: 'Notification', title: 'Notifications', icon: <Icon as={Bell} />, detail: 'Shown in this web application, under the bell at the top.' },
]

/** The switches of one news category. */
const CATEGORY_SWITCHES: readonly { key: CategorySwitch; id: string; label: string }[] = [
  { key: 'sms', id: 'Sms', label: 'SMS' },
  { key: 'email', id: 'Email', label: 'Email' },
  { key: 'notification', id: 'Notification', label: 'Notification' },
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

/** SMS, email and notifications: a switch per channel, a switch per channel for every news category of the diocese, and the quiet hours, saved together. */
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

  //#region Form
  const { control, handleSubmit } = useForm<QuietHoursFormValues>({ resolver: zodResolver(quietHoursSchema), defaultValues: toQuietHoursFormValues(stored) })
  //#endregion

  //#region Handlers
  /** Every channel switch asks first. */
  const changeChannel = (key: ChannelSwitch, value: boolean) => { setPendingChannel({ key, value }) }

  const confirmChannel = () => {
    if (pendingChannel !== null) setPreferences((current) => ({ ...current, [pendingChannel.key]: pendingChannel.value }))
    setPendingChannel(null)
  }

  const setCategory = (category: NewsCategoryAlert, key: CategorySwitch, value: boolean) => {
    setPreferences((current) => ({ ...current, categories: current.categories.map((c) => (c.categoryId === category.categoryId ? { ...c, [key]: value } : c)) }))
  }

  const handleValid = (quiet: QuietHoursFormValues) => {
    save.mutate(toPreferencesInput(preferences, quiet), { onSuccess: (result) => { notify.result(pageTitle, result) }, onError: (e) => { notify.failure(pageTitle, e) } })
  }

  const handleInvalid = (errors: FieldErrors<QuietHoursFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Grid cols={3}>
        {CHANNELS.map((channel) => (
          <PrimaryCard key={channel.key} id={`card${channel.id}Channel`} title={channel.title}>
            <Stack gap={3}>
              <Row justify="between">
                <Row gap={3}>
                  {channel.icon}
                  <Stack gap={0}>
                    <Text weight="semibold">{preferences[channel.key] ? 'On' : 'Off'}</Text>
                    <Text size="sm" tone="muted">{preferences[channel.key] ? "You'll receive the topics ticked below" : 'Nothing will be sent on this channel'}</Text>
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
                <Badge tone="info">{`Also applied to Arc Alerts ${channel.key === 'smsOn' ? 'text' : 'email'} alerts when you save`}</Badge>
              )}
            </Stack>
          </PrimaryCard>
        ))}
      </Grid>
      <ConfirmDialog
        id="dlgChannelSwitch"
        open={pendingChannel !== null}
        title={`${pendingChannel?.value ? 'Turn On' : 'Turn Off'} ${pendingTitle}`}
        message={pendingChannel?.value
          ? `Do you want to receive ${pendingNoun} for the topics ticked below? Click Save to keep the change.`
          : `Do you want to stop all ${pendingNoun}? Nothing will be sent on this channel. Click Save to keep the change.`}
        confirmLabel={pendingChannel?.value ? 'Turn On' : 'Turn Off'}
        tone={pendingChannel?.value ? 'primary' : 'warning'}
        onConfirm={confirmChannel}
        onCancel={() => { setPendingChannel(null) }}
      />
      {profile.error && <Alert tone="danger" title={pageTitle}>{errorMessage(profile.error)}</Alert>}
      {profile.data && <ChangeMobileModal currentMobile={profile.data.mobile} open={editing === 'mobile'} pageTitle={pageTitle} onClose={() => { setEditing(null) }} />}
      {profile.data && <ChangeEmailModal currentEmail={profile.data.email} open={editing === 'email'} pageTitle={pageTitle} onClose={() => { setEditing(null) }} />}
      <PrimaryCard id="cardNewsCategories" title="News Categories" description="When news of a category is published, you are told on the channels switched on here (and on above).">
        {preferences.categories.length === 0
          ? <EmptyState compact title="No News Categories" description="Your diocese has no news categories yet." icon={<Icon as={BookOpenText} />} />
          : (
            <RowList
              id="rowNewsCategory"
              items={preferences.categories.map((category) => ({
                id: String(category.categoryId),
                primary: category.name,
                leading: <Icon as={BookOpenText} />,
                action: (
                  <Row gap={4}>
                    {CATEGORY_SWITCHES.map((item) => (
                      <CommonSwitch key={item.key} name={`chk${item.id}Category${String(category.categoryId)}`} label={item.label} checked={category[item.key]} onCheckedChange={(value) => { setCategory(category, item.key, value) }} />
                    ))}
                  </Row>
                ),
              }))}
            />
          )}
      </PrimaryCard>
      <PrimaryCard id="cardQuietHours" title="Quiet Hours">
        <Stack gap={3}>
          <FormGrid cols={3}>
            <FormTextField control={control} id="txtQuietFrom" name="quietFrom" label="Quiet Hours From" type="time" placeholder="Enter quiet hours from" />
            <FormTextField control={control} id="txtQuietUntil" name="quietUntil" label="Until" type="time" placeholder="Enter until" />
          </FormGrid>
          <Text size="sm" tone="muted">Leave both empty for no quiet hours. No SMS during quiet hours, except emergency alerts.</Text>
          <Row justify="center">
            <Button id="btnSavePreferences" startIcon={<Icon as={Save} />} loading={save.isPending} onClick={() => { void handleSubmit(handleValid, handleInvalid)() }}>Save</Button>
          </Row>
        </Stack>
      </PrimaryCard>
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
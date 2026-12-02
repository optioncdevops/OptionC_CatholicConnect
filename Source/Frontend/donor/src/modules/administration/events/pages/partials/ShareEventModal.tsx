import { useState } from 'react'
import { Mail, Share2, Users, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormRequiredNote } from '@app/components/form'
import { FormMultiSelect, FormTextarea } from '@app/components/formControls'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, ButtonNavbar, Icon, Modal, Skeleton } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { openInNewTab } from '@app/utilities/openInNewTab'
import { ShareEmailForm } from '../../components/ShareEmailForm'
import { useCreateShareLink, useShareGroups, useShareToGroups } from '../../hooks/useDonorEvents'
import type { DonorEventCard, ShareGroupFormValues, SocialChannel } from '../../types/DonorEvent.types'
import { SOCIAL_CHANNELS, emptyShareGroup, shareGroupOptions, shareLinkOf, socialShareUrl, toShareGroupsInput } from '../../utils/donorEventUtils'
import { EVENT_SHARE_LIMITS, shareGroupSchema } from '../../validators/EventShare.validator'

type ShareTab = 'social' | 'email' | 'group'

interface ShareEventModalProps {
  /** The event to share, or null while the dialog is closed. */
  event: DonorEventCard | null
  pageTitle: string
  onClose: () => void
}

/** The group share: the caller's joined groups that do not have the event yet, and an optional description. */
function ShareGroupForm({ eventId, pageTitle, onClose }: { eventId: number; pageTitle: string; onClose: () => void }) {
  //#region Hooks
  const picker = useShareGroups(eventId, true)
  const share = useShareToGroups()
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  const groups = picker.data?.groups ?? []
  //#endregion

  //#region Form
  const { control, handleSubmit, formState: { isSubmitting } } = useForm<ShareGroupFormValues>({ resolver: zodResolver(shareGroupSchema), defaultValues: emptyShareGroup() })
  //#endregion

  //#region Handlers
  const handleValid = async (values: ShareGroupFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await share.mutateAsync(toShareGroupsInput(eventId, values)))
      onClose()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<ShareGroupFormValues>) => { notify.error(pageTitle, collectFieldErrorMessages(errors)) }
  //#endregion

  //#region Render
  if (picker.isLoading) return <Skeleton height="md" />
  if (picker.error) return <Alert tone="danger" title={pageTitle}>{errorMessage(picker.error)}</Alert>

  return (
    <Form id="formShareGroups" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle}>
      <FormRequiredNote id="txtShareGroupsRequiredNote" placement="inline" />
      <FormMultiSelect id="ddlShareGroups" control={control} name="groupIds" label="Group" required placeholder="Select group" options={shareGroupOptions(groups)} />
      <Show when={groups.length === 0}>
        <Text id="txtNoShareGroups" tone="muted">Every group you have joined already has this event, or you have not joined a group of its organization.</Text>
      </Show>
      <FormTextarea id="txtaShareDescription" control={control} name="description" label="Description" placeholder="Enter description" maxLength={EVENT_SHARE_LIMITS.description} />
      <FormActions variant="inline">
        <Button id="btnShareGroups" type="submit" variant="primary" startIcon={<Icon as={Share2} />} loading={isSubmitting} disabled={groups.length === 0}>Share</Button>
        <Button id="btnCancelShareGroups" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
      </FormActions>
    </Form>
  )
  //#endregion
}

/** The share panel of one event; mounted only while the dialog is open, so every opening starts on its first tab. */
function SharePanel({ event, pageTitle, onClose }: { event: DonorEventCard; pageTitle: string; onClose: () => void }) {
  //#region Hooks
  const createLink = useCreateShareLink()
  //#endregion

  //#region States
  const tabs = [
    ...(event.isGlobalShare ? [{ key: 'social' as const, id: 'tabShareSocial', label: 'Social Media', icon: <Icon as={Share2} /> }, { key: 'email' as const, id: 'tabShareEmail', label: 'Email', icon: <Icon as={Mail} /> }] : []),
    { key: 'group' as const, id: 'tabShareGroup', label: 'Group', icon: <Icon as={Users} /> },
  ]
  const [tab, setTab] = useState<ShareTab>(event.isGlobalShare ? 'social' : 'group')
  const [pending, setPending] = useState<SocialChannel | null>(null)
  //#endregion

  //#region Handlers
  const handleSocial = async (channel: SocialChannel) => {
    setPending(channel)
    try {
      const result = await createLink.mutateAsync({ eventId: event.eventId, channel })
      openInNewTab(socialShareUrl(channel, shareLinkOf(result.data.token)))
      notify.result(pageTitle, result)
    } catch (e) {
      notify.failure(pageTitle, e)
    } finally {
      setPending(null)
    }
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={4}>
      <Text id="txtShareEventName" weight="semibold">{event.eventName}</Text>
      <ButtonNavbar id="navShareEvent" ariaLabel="Choose Share Option" items={tabs} value={tab} onChange={setTab} />
      <Show when={tab === 'social'}>
        <Stack gap={3}>
          <Text tone="muted">The share page opens in a new window with a link to this event.</Text>
          <Row gap={3} wrap>
            <Button id="btnShareFacebook" variant="primary" loading={pending === SOCIAL_CHANNELS.facebook} disabled={pending !== null} onClick={() => { void handleSocial(SOCIAL_CHANNELS.facebook) }}>Facebook</Button>
            <Button id="btnShareTwitter" variant="info" loading={pending === SOCIAL_CHANNELS.twitter} disabled={pending !== null} onClick={() => { void handleSocial(SOCIAL_CHANNELS.twitter) }}>Twitter</Button>
            <Button id="btnCancelShareSocial" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
          </Row>
        </Stack>
      </Show>
      <Show when={tab === 'email'}>
        <ShareEmailForm eventId={event.eventId} pageTitle={pageTitle} idPart="Share" onClose={onClose} />
      </Show>
      <Show when={tab === 'group'}>
        <ShareGroupForm eventId={event.eventId} pageTitle={pageTitle} onClose={onClose} />
      </Show>
    </Stack>
  )
  //#endregion
}

/**
 * Event Share (legacy share panel of the event cards): Facebook and Twitter (a link created by the API, the provider's share page opened in a
 * new window) and Email only when the event allows global sharing, Group always (the caller's joined groups of the event's organisation).
 */
export function ShareEventModal({ event, pageTitle, onClose }: ShareEventModalProps) {
  return (
    <Modal id="dlgShareEvent" open={event !== null} onClose={onClose} title="Event Share" size="md">
      {event && <SharePanel event={event} pageTitle={pageTitle} onClose={onClose} />}
    </Modal>
  )
}
